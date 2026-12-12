param(
    [Parameter(Mandatory)]
    [string] $ProvisioningDirectory
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

function Invoke-Installer($Path, $Arguments, [switch] $AllowRestartCode) {
    $process = Start-Process -FilePath $Path -ArgumentList $Arguments -Wait -PassThru -WindowStyle Hidden
    if ($process.ExitCode -ne 0 -and !($AllowRestartCode -and $process.ExitCode -eq 3010)) {
        throw "$(Split-Path -Leaf $Path) exited with code $($process.ExitCode)."
    }
}

New-Item -ItemType Directory -Force -Path $ProvisioningDirectory | Out-Null
$iso = Join-Path $ProvisioningDirectory 'SQLServer2022-x64-ENU-Dev.iso'
Write-Host 'Downloading SQL Server 2022 Developer media.'
curl.exe --fail --location --retry 3 --connect-timeout 30 --max-time 600 --silent --show-error --output $iso 'https://download.microsoft.com/download/3/8/d/38de7036-2433-4207-8eae-06e247e17b25/SQLServer2022-x64-ENU-Dev.iso'
if ($LASTEXITCODE -ne 0) { throw "SQL Server media download exited with code $LASTEXITCODE." }

$image = Mount-DiskImage -ImagePath $iso -PassThru
try {
    $volume = $image | Get-Volume
    $setup = "$($volume.DriveLetter):\setup.exe"
    $account = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    $common = "/Q /ACTION=Install /IACCEPTSQLSERVERLICENSETERMS /UpdateEnabled=False /ASSYSADMINACCOUNTS=`"$account`""
    Write-Host 'Installing the SQL Server engine and multidimensional SSAS.'
    Invoke-Installer $setup "$common /FEATURES=SQLEngine,AS /INSTANCENAME=SQL2017 /ASSERVERMODE=MULTIDIMENSIONAL /SQLSYSADMINACCOUNTS=`"$account`" /TCPENABLED=1" -AllowRestartCode
    Write-Host 'Installing the tabular SSAS instance.'
    Invoke-Installer $setup "$common /FEATURES=AS /INSTANCENAME=SQL2017TABULAR /ASSERVERMODE=TABULAR" -AllowRestartCode
} catch {
    $summary = Join-Path $env:ProgramFiles 'Microsoft SQL Server\160\Setup Bootstrap\Log\Summary.txt'
    if (Test-Path -LiteralPath $summary) { Get-Content -LiteralPath $summary -TotalCount 28 }
    throw
} finally {
    Dismount-DiskImage -ImagePath $iso | Out-Null
}

Set-Service -Name 'SQLBrowser' -StartupType Manual
Start-Service -Name 'SQLBrowser', 'MSSQL$SQL2017', 'MSOLAP$SQL2017', 'MSOLAP$SQL2017TABULAR'

$msolap = Join-Path $ProvisioningDirectory 'msolap-amd64.msi'
Invoke-WebRequest -Uri 'https://go.microsoft.com/fwlink/?linkid=829576' -OutFile $msolap
Invoke-Installer 'msiexec.exe' "/i `"$msolap`" /qn /norestart" -AllowRestartCode

Install-Module -Name SqlServer -RequiredVersion '22.4.5.1' -Scope CurrentUser -Force
Import-Module -Name SqlServer -RequiredVersion '22.4.5.1'

$assetRoot = 'https://github.com/microsoft/sql-server-samples/releases/download/adventureworks-analysis-services'
$models = @(
    @{
        Instance = 'localhost\SQL2017'
        Catalog = 'Adventure Works DW 2012'
        SmokeQuery = 'SELECT { [Measures].[Internet Sales Amount] } ON 0 FROM [Adventure Works]'
        Asset = 'adventure-works-multidimensional-model-full-database-backup'
    },
    @{
        Instance = 'localhost\SQL2017TABULAR'
        Catalog = 'AdventureWorks Tabular Model SQL 2012'
        SmokeQuery = 'EVALUATE ROW("NBi smoke test", 1)'
        Asset = 'adventure-works-tabular-model-1200-full-database-backup'
    }
)

# The SQL Server service accounts can read the runner's shared temporary files.
$backupRoot = Join-Path $env:PUBLIC 'NBiTestBackups'
New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null

foreach ($model in $models) {
    $zip = Join-Path $ProvisioningDirectory "$($model.Asset).zip"
    $destination = Join-Path $backupRoot $model.Asset
    Invoke-WebRequest -Uri "$assetRoot/$($model.Asset).zip" -OutFile $zip
    Expand-Archive -LiteralPath $zip -DestinationPath $destination -Force
    $backups = @(Get-ChildItem -LiteralPath $destination -Filter '*.abf' -File -Recurse)
    $backup = $backups | Where-Object FullName -Match 'enterprise' | Select-Object -First 1
    if (!$backup -and $backups.Count -eq 1) { $backup = $backups[0] }
    if (!$backup) { throw "No unambiguous backup in $($model.Asset)." }
    Restore-ASDatabase -Server $model.Instance -Name $model.Catalog -RestoreFile $backup.FullName -Confirm:$false
    $response = [xml](Invoke-ASCmd -Server $model.Instance -Database $model.Catalog -Query $model.SmokeQuery -QueryTimeout 30)
    if ($response.SelectSingleNode("//*[local-name()='Error']")) {
        throw "The smoke query failed for $($model.Catalog)."
    }
    Write-Host "Restored and queried $($model.Catalog) on $($model.Instance)."
}

$relationalBackup = Join-Path $backupRoot 'AdventureWorks2017.bak'
Invoke-WebRequest -Uri 'https://github.com/microsoft/sql-server-samples/releases/download/adventureworks/AdventureWorks2017.bak' -OutFile $relationalBackup
$sqlInstance = 'localhost\SQL2017'
$sqlDatabase = 'AdventureWorks2017'
Restore-SqlDatabase -ServerInstance $sqlInstance -Database $sqlDatabase -BackupFile $relationalBackup -AutoRelocateFile -TrustServerCertificate

# The multidimensional backup still queries its relational warehouse for some attributes.
$warehouse = 'AdventureWorksDW2019'
$warehouseBackup = Join-Path $backupRoot "$warehouse.bak"
Invoke-WebRequest -Uri "https://github.com/microsoft/sql-server-samples/releases/download/adventureworks/$warehouse.bak" -OutFile $warehouseBackup
Restore-SqlDatabase -ServerInstance $sqlInstance -Database $warehouse -BackupFile $warehouseBackup -AutoRelocateFile -TrustServerCertificate
Invoke-Sqlcmd -ServerInstance $sqlInstance -Database $warehouse -TrustServerCertificate -AbortOnError -Query @'
CREATE LOGIN [NT SERVICE\MSOLAP$SQL2017] FROM WINDOWS;
CREATE USER [NT SERVICE\MSOLAP$SQL2017] FOR LOGIN [NT SERVICE\MSOLAP$SQL2017];
ALTER ROLE db_datareader ADD MEMBER [NT SERVICE\MSOLAP$SQL2017];
'@

$analysisServer = [Microsoft.AnalysisServices.Server]::new()
try {
    $analysisServer.Connect($models[0].Instance)
    $analysisDatabase = $analysisServer.Databases.FindByName($models[0].Catalog)
    $warehouseSource = $analysisDatabase.DataSources.Find('Adventure Works DW')
    if (!$warehouseSource) { throw 'The restored multidimensional model has no Adventure Works DW data source.' }
    $warehouseSource.ConnectionString = "Provider=MSOLEDBSQL;Data Source=$sqlInstance;Initial Catalog=$warehouse;Integrated Security=SSPI;Trust Server Certificate=True"
    $warehouseSource.ImpersonationInfo = [Microsoft.AnalysisServices.ImpersonationInfo]::new(
        [Microsoft.AnalysisServices.ImpersonationMode]::ImpersonateServiceAccount)
    $warehouseSource.Update()
    Write-Host "Pointed the multidimensional model at the local $warehouse warehouse using MSOLEDBSQL."
} finally {
    if ($analysisServer.Connected) { $analysisServer.Disconnect() }
}

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$reportResources = Join-Path $repositoryRoot 'NBi.Testing.SqlServer.Reporting/Resources'
$acceptanceReports = Join-Path $repositoryRoot 'NBi.Testing/Acceptance/Resources/Reports'
$sampleReportFolder = '/AdventureWorks Sample Reports'
$reportItems = @(
    @{ Name = 'Currency_List'; File = Join-Path $reportResources 'Currency_List.rdl'; Folder = $sampleReportFolder; Type = 2 }
    @{ Name = 'Currency Rates'; File = Join-Path $reportResources 'Currency_Rates.rdl'; Folder = $sampleReportFolder; Type = 2 }
    @{ Name = 'Employee_Sales_Summary'; File = Join-Path $reportResources 'Employee_Sales_Summary.rdl'; Folder = $sampleReportFolder; Type = 2 }
    @{ Name = 'EmpSalesMonth'; File = Join-Path $reportResources 'EmpSalesMonth.rsd'; Folder = $sampleReportFolder; Type = 8 }
    @{ Name = 'SalesEmployees'; File = Join-Path $acceptanceReports 'SalesEmployees.rsd'; Folder = $sampleReportFolder; Type = 8 }
    @{ Name = 'Store_Contacts'; File = Join-Path $acceptanceReports 'Store_Contacts.rdl'; Folder = '/AdventureWorks 2012'; Type = 2 }
)
$catalogRows = foreach ($item in $reportItems) {
    $bytes = [IO.File]::ReadAllBytes($item.File)
    $content = [Convert]::ToHexString($bytes)
    "(N'$($item.Folder)/$($item.Name)', N'$($item.Name)', $($item.Type), 0x$content)"
}
$catalogValues = $catalogRows -join ",`n    "

Write-Host 'Seeding the ReportServer test catalog.'
Invoke-Sqlcmd -ServerInstance $sqlInstance -Database master -TrustServerCertificate -AbortOnError -Query @'
IF DB_ID(N'ReportServer') IS NULL
    CREATE DATABASE [ReportServer];
'@
Invoke-Sqlcmd -ServerInstance $sqlInstance -Database ReportServer -TrustServerCertificate -AbortOnError -Query @"
SET XACT_ABORT ON;
BEGIN TRANSACTION;
CREATE TABLE dbo.Catalog (
    [Path] nvarchar(425) NOT NULL PRIMARY KEY,
    [Name] nvarchar(128) NOT NULL,
    [Type] int NOT NULL,
    [Content] varbinary(max) NOT NULL
);
INSERT INTO dbo.Catalog ([Path], [Name], [Type], [Content]) VALUES
    $catalogValues;
COMMIT TRANSACTION;
"@
$catalog = Invoke-Sqlcmd -ServerInstance $sqlInstance -Database ReportServer -TrustServerCertificate -AbortOnError -Query @'
SELECT COUNT(*) AS ValidDefinitions FROM dbo.Catalog WHERE TRY_CONVERT(xml, [Content]) IS NOT NULL;
'@
if ($catalog.ValidDefinitions -ne $reportItems.Count) {
    throw "ReportServer has $($catalog.ValidDefinitions) readable definitions. Expected $($reportItems.Count)."
}

$relational = "Server=$sqlInstance;Database=$sqlDatabase;Integrated Security=True;TrustServerCertificate=True"
$oleDb = "Provider=MSOLEDBSQL;Data Source=$sqlInstance;Initial Catalog=$sqlDatabase;Integrated Security=SSPI;Trust Server Certificate=True"
$multidimensional = 'Provider=MSOLAP;Data Source=localhost\SQL2017;Initial Catalog=Adventure Works DW 2012'
$tabular = 'Provider=MSOLAP;Data Source=localhost\SQL2017TABULAR;Initial Catalog=AdventureWorks Tabular Model SQL 2012'
$odbc = 'Driver={ODBC Driver 17 for SQL Server};Server=localhost\SQL2017;Database=AdventureWorks2017;Trusted_Connection=Yes;TrustServerCertificate=Yes'
$connectionStrings = [ordered]@{
    Adomd = $multidimensional
    AdomdTabular = $tabular
    OleDbCube = $multidimensional
    SqlClient = $relational
    LocalSqlClient = $relational
    OdbcSql = $odbc
    LocalOdbcSql = $odbc
    OleDbSql = $oleDb
    LocalOleDbSql = $oleDb
    ReportServerDatabase = 'mssql://localhost/SQL2017/ReportServer?TrustServerCertificate=True'
    IntegrationServer = ''
    IntegrationServerTargetDatabase = ''
}

foreach ($name in $connectionStrings.Keys) {
    "NBI_TEST_CONNECTION_$name=$($connectionStrings[$name])" >> $env:GITHUB_ENV
}
