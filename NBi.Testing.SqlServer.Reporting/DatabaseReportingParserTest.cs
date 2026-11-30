using DubUrl;
using DubUrl.Querying.Parametrizing;
using System.Data;
using System.Data.Common;
using System.Data.Odbc;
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
    public void CreateCatalogUrl_WithSqlClientUrl_ReturnsClosedConnectionAndPreservesUrl(string source, string server)
    {
        var url = ReportingParserProvider.CreateCatalogUrl(source);
        using var connection = url.Connect();
        Assert.That(connection, Is.TypeOf<SqlConnection>());
        Assert.That(url.Url, Is.EqualTo(source));
        var settings = new SqlConnectionStringBuilder(connection.ConnectionString);

        Assert.That(settings.DataSource, Is.EqualTo(server));
        Assert.That(settings.InitialCatalog, Is.EqualTo("ReportServer"));
        Assert.That(connection.State, Is.EqualTo(ConnectionState.Closed));
    }

    [Test]
    public void CreateCatalogUrl_WithOdbcUrl_LetsDubUrlSelectTheProvider()
    {
        var url = ReportingParserProvider.CreateCatalogUrl("odbc+mssql://localhost/ReportServer");
        using var connection = url.Connect();

        Assert.That(connection, Is.TypeOf<OdbcConnection>());
        Assert.That(connection.State, Is.EqualTo(ConnectionState.Closed));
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
        var parser = new DatabaseReportingParser(MockCatalogUrl(catalog).Object);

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
        var url = MockCatalogUrl(
            BuildCatalog(embeddedRows, "DataSourceName", ["ReportPath", "ReportName"], [ReportPath, "Monthly"]),
            BuildCatalog(referenceRows, "SharedDataSetReference", ["ReportPath", "ReportName"], [ReportPath, "Monthly"]),
            BuildCatalog(queryRows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"]));
        var parser = new DatabaseReportingParser(url.Object);

        var result = parser.ExtractCommand(new ReportDataSetRequest(CatalogUrl, ReportPath, "Monthly", "Sales"));

        Assert.That(result.Text, Is.EqualTo("select Sales from dbo.Monthly"));
        Assert.That(result.CommandType, Is.EqualTo(CommandType.Text));
        url.Verify(x => x.Open(), Times.Exactly(3));
    }

    [Test]
    public void ExtractCommand_SharedDataset_ReturnsCommand()
    {
        using var rows = BuildRows([ReportPath, "SharedSales", "Text", "select 42"]);
        var catalog = BuildCatalog(rows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"]);
        var parser = new DatabaseReportingParser(MockCatalogUrl(catalog).Object);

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
        var parser = new DatabaseReportingParser(MockCatalogUrl(catalog).Object);

        Assert.Throws<ArgumentException>(() => parser.ExtractCommand(new SharedDatasetRequest(CatalogUrl, ReportPath, "SharedSales")));

        Assert.That(disposalOrder, Is.EqualTo(new[] { "command", "connection" }));
    }

    [Test]
    public void ExtractCommand_ProvisioningFails_DisposesCommandAndConnection()
    {
        var failure = new InvalidOperationException("Provisioning failed.");
        var connection = new Mock<IDbConnection>();
        var command = new Mock<IDbCommand>();
        connection.Setup(x => x.CreateCommand()).Returns(command.Object);
        command.SetupSet(x => x.CommandText = It.IsAny<string>()).Throws(failure);
        var parser = new DatabaseReportingParser(MockCatalogUrl(connection.Object).Object);

        var exception = Assert.Throws<InvalidOperationException>(
            () => parser.ExtractCommand(new SharedDatasetRequest(CatalogUrl, ReportPath, "SharedSales")));

        Assert.That(exception, Is.SameAs(failure));
        command.Verify(x => x.Dispose(), Times.Once);
        connection.Verify(x => x.Dispose(), Times.Once);
        connection.Verify(x => x.Open(), Times.Once);
        command.Verify(x => x.ExecuteReader(), Times.Never);
    }

    [Test]
    public void ExtractCommand_DubUrlSource_UsesItsParametrizer()
    {
        using var rows = BuildRows([ReportPath, "SharedSales", "Text", "select 42"]);
        var catalog = BuildCatalog(rows, "type=8", ["SharedDataSetPath", "SharedDataSetName"], [ReportPath, "SharedSales"]);
        var catalogUrl = MockCatalogUrl(catalog);
        var actualParametrizer = catalogUrl.Object.Parametrizer;
        var parametrizer = new Mock<IParametrizer>();
        parametrizer.Setup(x => x.CreateParameter(It.IsAny<IDbCommand>(), It.IsAny<DubUrlParameter>()))
            .Returns((IDbCommand command, DubUrlParameter parameter) => actualParametrizer.CreateParameter(command, parameter));
        catalogUrl.SetupGet(x => x.Parametrizer).Returns(parametrizer.Object);
        var parser = new DatabaseReportingParser(catalogUrl.Object);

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

    private static Mock<ConnectionUrl> MockCatalogUrl(params IDbConnection[] connections)
    {
        var url = ReportingParserProvider.CreateCatalogUrl(CatalogUrl);
        var mock = new Mock<ConnectionUrl>(CatalogUrl);
        mock.SetupGet(x => x.Dialect).Returns(url.Dialect);
        mock.SetupGet(x => x.Connectivity).Returns(url.Connectivity);
        mock.SetupGet(x => x.Parametrizer).Returns(url.Parametrizer);
        var sequence = mock.SetupSequence(x => x.Open());
        foreach (var connection in connections)
        {
            sequence.Returns(() =>
            {
                connection.Open();
                return connection;
            });
        }

        return mock;
    }

    private static IDbConnection BuildCatalog(
        DbDataReader rows, string scriptMarker, string[] parameterNames, string[] parameterValues,
        List<string>? disposalOrder = null)
    {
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
        return connection.Object;
    }
}
