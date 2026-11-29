using DubUrl;
using DubUrl.Querying.Parametrizing;
using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using Moq;
using Moq.Protected;
using NBi.Core.Report;
using NUnit.Framework;

namespace NBi.SqlServer.Reporting.Testing;

public class DatabaseReportingParserTest
{
    private const string CatalogConnection = "Server=localhost;Database=ReportServer;";
    private const string CatalogUrl = "mssql://localhost/ReportServer";
    private const string ReportPath = "/Finance/";

    [TestCase(CatalogUrl, "localhost")]
    [TestCase("mssql://localhost/SQL2017/ReportServer", @"localhost\SQL2017")]
    public void CreateCatalogConnection_WithDubUrlSource_ReturnsClosedConnectionAndPreservesUrl(string source, string server)
    {
        var (sqlConnection, url) = DatabaseReportingParser.CreateCatalogConnection(source);
        using var connection = sqlConnection;
        Assert.That(connection, Is.TypeOf<SqlConnection>());
        Assert.That(url.Url, Is.EqualTo(source));
        var settings = new SqlConnectionStringBuilder(connection.ConnectionString);

        Assert.That(settings.DataSource, Is.EqualTo(server));
        Assert.That(settings.InitialCatalog, Is.EqualTo("ReportServer"));
        Assert.That(connection.State, Is.EqualTo(ConnectionState.Closed));
    }

    [Test]
    public void CreateCatalogConnection_WithOdbcUrl_ReportsRequiredProvider()
    {
        var exception = Assert.Throws<ArgumentException>(
            () => DatabaseReportingParser.CreateCatalogConnection("odbc+mssql://localhost/ReportServer"));

        Assert.That(exception!.Message, Does.Contain("SqlClient"));
    }

    [Test]
    public void Instantiate_WithReportServerSource_SelectsDatabaseParser()
        => Assert.That(new ReportingParserFactory().Instantiate(CatalogUrl), Is.TypeOf<NBi.Core.Report.DatabaseReportingParser>());

    [TestCase(CatalogConnection)]
    [TestCase("Server=localhost;Database=ReportServer;Application Name=https://example.invalid")]
    public void ExtractCommand_PlainConnectionString_ReportsRequiredUrl(string source)
    {
        var parser = new ReportingParserFactory().Instantiate(source);
        var request = new SharedDatasetRequest(source, ReportPath, "SharedSales");

        var exception = Assert.Throws<ArgumentException>(() => parser.ExtractCommand(request));

        Assert.That(exception!.Message, Does.Contain("must be a DubUrl URL").And.Not.Contain(source));
    }

    [Test]
    public void ExtractCommand_ReportDataset_ReturnsStoredProcedure()
    {
        using var rows = BuildRows(
            [ReportPath, "Monthly", "Other", "Warehouse", "Text", "select 1"],
            [ReportPath, "Monthly", "Sales", "Warehouse", "StoredProcedure", "dbo.Sales"]);
        var catalog = BuildCatalog(rows, "DataSourceName", ["ReportPath", "ReportName"], [ReportPath, "Monthly"]);
        var parser = new DatabaseReportingParser(catalog);

        var result = parser.ExtractCommand(new ReportDataSetRequest(CatalogUrl, ReportPath, "Monthly", "Sales"));

        Assert.That(rows.IsClosed, Is.True);
        Assert.That(result.Text, Is.EqualTo("dbo.Sales"));
        Assert.That(result.CommandType, Is.EqualTo(CommandType.StoredProcedure));
    }

    [Test]
    public void ExtractCommand_ReportReferencesSharedDataset_PerformsAllThreeLookups()
    {
        using var embeddedRows = BuildRows();
        using var referenceRows = BuildRows([ReportPath, "Monthly", "Sales", "SharedSales"]);
        using var queryRows = BuildRows([ReportPath, "SharedSales", "Text", "select Sales from dbo.Monthly"]);
        var lookups = new Queue<Func<string, (DbConnection Connection, ConnectionUrl Url)>>();
        lookups.Enqueue(BuildCatalog(embeddedRows, "DataSourceName", ["ReportPath", "ReportName"], [ReportPath, "Monthly"]));
        lookups.Enqueue(BuildCatalog(referenceRows, "SharedDataSetReference", ["ReportPath", "ReportName"], [ReportPath, "Monthly"]));
        lookups.Enqueue(BuildCatalog(queryRows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"]));
        var parser = new DatabaseReportingParser(source => lookups.Dequeue()(source));

        var result = parser.ExtractCommand(new ReportDataSetRequest(CatalogUrl, ReportPath, "Monthly", "Sales"));

        Assert.That(result.Text, Is.EqualTo("select Sales from dbo.Monthly"));
        Assert.That(result.CommandType, Is.EqualTo(CommandType.Text));
        Assert.That(lookups, Is.Empty);
    }

    [Test]
    public void ExtractCommand_SharedDataset_ReturnsCommand()
    {
        using var rows = BuildRows([ReportPath, "SharedSales", "Text", "select 42"]);
        var catalog = BuildCatalog(rows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"]);
        var parser = new DatabaseReportingParser(catalog);

        var result = parser.ExtractCommand(new SharedDatasetRequest(CatalogUrl, ReportPath, "SharedSales"));

        Assert.That(result.Text, Is.EqualTo("select 42"));
        Assert.That(result.CommandType, Is.EqualTo(CommandType.Text));
    }

    [Test]
    public void ExtractCommand_InvalidCommandType_DisposesReaderCommandAndConnection()
    {
        using var rows = BuildRows([ReportPath, "SharedSales", "InvalidType", "select 42"]);
        var disposalOrder = new List<string>();
        var catalog = BuildCatalog(
            rows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"], disposalOrder);
        var parser = new DatabaseReportingParser(catalog);

        Assert.Throws<ArgumentException>(() => parser.ExtractCommand(new SharedDatasetRequest(CatalogUrl, ReportPath, "SharedSales")));

        Assert.That(disposalOrder, Is.EqualTo(new[] { "command", "connection" }));
    }

    [Test]
    public void ExtractCommand_DubUrlSource_UsesItsParametrizer()
    {
        var url = CreateTestUrl();
        using var rows = BuildRows([ReportPath, "SharedSales", "Text", "select 42"]);
        var catalogUrl = new Mock<ConnectionUrl>(CatalogUrl);
        catalogUrl.SetupGet(x => x.Dialect).Returns(url.Dialect);
        catalogUrl.SetupGet(x => x.Connectivity).Returns(url.Connectivity);
        var parametrizer = new Mock<IParametrizer>();
        parametrizer.Setup(x => x.CreateParameter(It.IsAny<IDbCommand>(), It.IsAny<DubUrlParameter>()))
            .Returns((IDbCommand command, DubUrlParameter parameter) => url.Parametrizer.CreateParameter(command, parameter));
        catalogUrl.SetupGet(x => x.Parametrizer).Returns(parametrizer.Object);
        var catalog = BuildCatalog(
            rows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"], url: catalogUrl.Object);
        var parser = new DatabaseReportingParser(catalog);

        var result = parser.ExtractCommand(new SharedDatasetRequest(CatalogUrl, ReportPath, "SharedSales"));

        Assert.That(result.Text, Is.EqualTo("select 42"));
        parametrizer.Verify(x => x.CreateParameter(It.IsAny<IDbCommand>(), It.IsAny<DubUrlParameter>()), Times.Exactly(2));
    }

    private static DbDataReader BuildRows(params string[][] rows)
    {
        var table = new DataTable();
        foreach (var index in Enumerable.Range(0, rows.FirstOrDefault()?.Length ?? 0))
            table.Columns.Add($"Column{index}", typeof(string));
        foreach (var row in rows)
            table.Rows.Add(row.Cast<object>().ToArray());
        return table.CreateDataReader();
    }

    private static ConnectionUrl CreateTestUrl()
    {
        var (connection, url) = DatabaseReportingParser.CreateCatalogConnection(CatalogUrl);
        using var unopenedConnection = connection;
        return url;
    }

    private static Func<string, (DbConnection Connection, ConnectionUrl Url)> BuildCatalog(
        DbDataReader rows, string scriptMarker, string[] parameterNames, string[] parameterValues,
        List<string>? disposalOrder = null, ConnectionUrl? url = null)
    {
        var catalogUrl = url ?? CreateTestUrl();
        return source =>
        {
            Assert.That(source, Is.EqualTo(catalogUrl.Url));
            var connection = new Mock<DbConnection>();
            var command = new Mock<DbCommand>();
            var parameters = new SqlCommand().Parameters;

            command.SetupProperty(x => x.CommandText);
            command.SetupProperty(x => x.CommandType);
            command.Protected().Setup<DbParameter>("CreateDbParameter").Returns(() => new SqlParameter());
            command.Protected().Setup<DbParameterCollection>("DbParameterCollection").Returns(parameters);
            command.Protected().Setup<DbDataReader>("ExecuteDbDataReader", ItExpr.IsAny<CommandBehavior>())
                .Returns(() =>
                {
                    connection.Verify(x => x.Open(), Times.Once);
                    Assert.That(command.Object.CommandText, Does.Contain("dbo.catalog").And.Contain(scriptMarker));
                    Assert.That(command.Object.CommandType, Is.EqualTo(CommandType.Text));
                    Assert.That(parameters.Cast<SqlParameter>().Select(x => x.ParameterName), Is.EqualTo(parameterNames));
                    Assert.That(parameters.Cast<SqlParameter>().Select(x => x.Value), Is.EqualTo(parameterValues));
                    Assert.That(parameters.Cast<SqlParameter>().All(x => x.SqlDbType == SqlDbType.NVarChar && x.Size == 425), Is.True);
                    return rows;
                });

            if (disposalOrder is not null)
            {
                command.As<IDisposable>().Setup(x => x.Dispose()).Callback(() =>
                {
                    Assert.That(rows.IsClosed, Is.True);
                    disposalOrder.Add("command");
                });
                connection.As<IDisposable>().Setup(x => x.Dispose()).Callback(() => disposalOrder.Add("connection"));
            }

            connection.Protected().Setup<DbCommand>("CreateDbCommand").Returns(command.Object);
            return (connection.Object, catalogUrl);
        };
    }
}
