using NBi.Core.Injection;
using NBi.Core.Query;
using NBi.Core.Query.Resolver;
using NBi.Core.Report;
using NBi.Core.Scalar.Resolver;
using NUnit.Framework;
using System.Data;

namespace NBi.SqlServer.Reporting.Testing;

[TestFixture]
public class FileReportingParserTest
{
    private DirectoryInfo reportFiles = null!;

    private string ReportFileDirectory => reportFiles.FullName + Path.DirectorySeparatorChar;

    [OneTimeSetUp]
    public void ExtractReportFixtures()
    {
        reportFiles = Directory.CreateTempSubdirectory("nbi-reporting-");
        var assembly = typeof(FileReportingParserTest).Assembly;
        const string prefix = "NBi.SqlServer.Reporting.Testing.Resources.";
        foreach (var resource in assembly.GetManifestResourceNames().Where(x => x.StartsWith(prefix, StringComparison.Ordinal)))
        {
            using var source = assembly.GetManifestResourceStream(resource)!;
            using var destination = File.Create(Path.Combine(reportFiles.FullName, resource[prefix.Length..]));
            source.CopyTo(destination);
        }
    }

    [OneTimeTearDown]
    public void DeleteReportFixtures() => reportFiles?.Delete(recursive: true);

    [Test]
    public void ExtractQuery_ExistingReportAndDataSet_CorrectQueryReturned()
    {
        var request = new ReportDataSetRequest(
                string.Empty
                , ReportFileDirectory
                , "Currency_List"
                , "Currency"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var query = parser.ExtractCommand(request);

        Assert.That(query.Text,
            Does.Contain("SELECT").And
            .Contain("[CurrencyAlternateKey]").And
            .Contain("[DimCurrency]"));
        Assert.That(query.CommandType, Is.EqualTo(CommandType.Text));
    }

    [Test]
    public void ExtractQuery_NonExistingDataSetOneExisting_CorrectExceptionReturned()
    {
        var request = new ReportDataSetRequest(
                string.Empty
                , ReportFileDirectory
                , "Currency_List"
                , "Non Existing"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var ex = Assert.Throws<ArgumentException>(() => parser.ExtractCommand(request));
        Assert.That(ex?.Message, Does.Contain("'Currency'"));
    }

    [Test]
    public void ExtractQuery_NonExistingDataSetMoreThanOneExisting_CorrectExceptionReturned()
    {
        var request = new NBi.Core.Report.ReportDataSetRequest(
                string.Empty
                , ReportFileDirectory
                , "Currency_Rates"
                , "Non Existing"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var ex = Assert.Throws<ArgumentException>(() => parser.ExtractCommand(request));
        Assert.That(ex?.Message, Does.Contain("DataSet1").And.Contain("DataSet2"));
    }

    [Test]
    public void ExtractQuery_NonExistingReport_CorrectExceptionReturned()
    {
        var request = new NBi.Core.Report.ReportDataSetRequest(
                string.Empty
                , ReportFileDirectory
                , "Not Existing"
                , "DataSet1"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var ex = Assert.Throws<ArgumentException>(() => parser.ExtractCommand(request));
        Assert.That(ex?.Message, Does.Contain("No report found"));
    }

    [Test]
    public void ExtractQuery_ExistingReportAndSharedDataSet_CorrectQueryReturned()
    {
        var request = new NBi.Core.Report.ReportDataSetRequest(
                string.Empty
                , ReportFileDirectory
                , "Employee_Sales_Summary"
                , "SalesEmployees2008R2"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var query = parser.ExtractCommand(request);

        Assert.That(query.Text,
            Does.Contain("SELECT").And
            .Contain("[Sales].[SalesPerson]").And
            .Contain("[HumanResources].[Employee]"));
        Assert.That(query.CommandType, Is.EqualTo(CommandType.Text));
    }

    [Test]
    public void ExtractQuery_ExistingSharedDataSet_CorrectQueryReturned()
    {
        var request = new SharedDatasetRequest(
                string.Empty
                , ReportFileDirectory
                , "SalesEmployees"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var query = parser.ExtractCommand(request);

        Assert.That(query.Text,
            Does.Contain("SELECT").And
            .Contain("[Sales].[SalesPerson]").And
            .Contain("[HumanResources].[Employee]"));
        Assert.That(query.CommandType, Is.EqualTo(CommandType.Text));
    }

    [Test]
    public void ExtractSProc_ExistingReport_CorrectSProcReturned()
    {
        var request = new NBi.Core.Report.ReportDataSetRequest(
                string.Empty
                , ReportFileDirectory
                , "Currency_List - SProc"
                , "Currency"
            );

        var parser = new ReportingParserFactory().Instantiate(request.Source);
        var query = parser.ExtractCommand(request);

        Assert.That(query.Text,
            Is.EqualTo("usp_CurrencyGetAll"));
        Assert.That(query.CommandType, Is.EqualTo(CommandType.StoredProcedure));
    }

    [Test]
    public void Resolve_LocalReport_PreservesQueryExecutionSettings()
    {
        var currency = new LiteralScalarResolver<string>(new LiteralScalarResolverArgs("EUR"));
        var parameter = new QueryParameter("currency", "nvarchar", currency);
        var timeout = TimeSpan.FromSeconds(30);
        var args = new ReportDataSetQueryResolverArgs(
            string.Empty, ReportFileDirectory, "Currency_List - SProc", "Currency",
            "Server=localhost;Database=Warehouse;", [parameter], [], timeout);

        var query = new QueryResolverFactory(new ServiceLocator()).Instantiate(args).Execute();

        Assert.That(query.Statement, Is.EqualTo("usp_CurrencyGetAll"));
        Assert.That(query.CommandType, Is.EqualTo(CommandType.StoredProcedure));
        Assert.That(query.ConnectionString, Is.EqualTo(args.ConnectionString));
        Assert.That(query.Parameters, Is.EqualTo(new[] { parameter }));
        Assert.That(query.Timeout, Is.EqualTo(timeout));
    }
}
