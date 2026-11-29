using System.Data;
using DubUrl;
using DubUrl.Mapping;
using DubUrl.Querying;
using DubUrl.Querying.Reading;
using DubUrl.Querying.Dialects;
using NBi.Core.Decoration.DataEngineering.Commands.SqlServer;
using NBi.Core.Query.Client;
using Moq;
using NUnit.Framework;

namespace NBi.Core.Testing.Decoration;

public class TruncateCommandTest
{
    [TestCase("Orders", "[Orders]")]
    [TestCase("dbo.Orders", "[dbo].[Orders]")]
    [TestCase("[Warehouse].[sales data].[Orders.With.Dot]", "[Warehouse].[sales data].[Orders.With.Dot]")]
    [TestCase("[dbo].[A]]B]", "[dbo].[A]]B]")]
    [TestCase("\"my.schema\".\"Orders\"\"Today\"", "[my.schema].[Orders\"Today]")]
    public void CreateTableTarget_SqlServerName_RendersQualifiedTruncate(string tableName, string expected)
    {
        var url = DubUrlClientFactory.CreateSqlServerUrl("mssql://server/db");
        using var database = new DatabaseUrl(url, new CommandProvisionerFactory(), NullQueryLogger.Instance);

        var table = TruncateCommand.CreateTableTarget(database, tableName);
        var sqlName = database.Dialect.RenderTableName(new SchemaSqlObjectName(table.Name, table.Schema, table.Database, table.Catalog));

        Assert.That(database.Dialect.TableSqlRenderer.RenderTruncate(sqlName), Is.EqualTo($"TRUNCATE TABLE {expected}"));
    }

    [TestCase("Data Source=server;Initial Catalog=db;Integrated Security=True")]
    [TestCase("mssql://server/db")]
    public void CreateSqlServerUrl_ConnectionStringOrUrl_UsesSqlServerTruncate(string connectionString)
    {
        var url = DubUrlClientFactory.CreateSqlServerUrl(connectionString);
        using var connection = (System.Data.Common.DbConnection)url.Connect();

        Assert.Multiple(() =>
        {
            Assert.That(connection.DataSource, Is.EqualTo("server"));
            Assert.That(connection.Database, Is.EqualTo("db"));
            Assert.That(url.Dialect.TableSqlRenderer.RenderTruncate("[Orders]"), Is.EqualTo("TRUNCATE TABLE [Orders]"));
        });
    }

    [Test]
    public void Truncate_QualifiedTable_SendsNonQueryThroughDubUrl()
    {
        var sqlServer = DubUrlClientFactory.CreateSqlServerUrl("Data Source=server;Initial Catalog=db");
        var command = new Mock<IDbCommand>();
        var connection = new Mock<IDbConnection>();
        connection.Setup(x => x.CreateCommand()).Returns(command.Object);
        var url = new Mock<ConnectionUrl>(string.Empty, new ProviderCatalogBuilder().Build());
        url.SetupGet(x => x.Dialect).Returns(sqlServer.Dialect);
        url.SetupGet(x => x.Parametrizer).Returns(sqlServer.Parametrizer);
        url.SetupGet(x => x.Connectivity).Returns(sqlServer.Connectivity);
        url.Setup(x => x.Open()).Returns(connection.Object);
        using var database = new DatabaseUrl(url.Object, new CommandProvisionerFactory(), NullQueryLogger.Instance);

        TruncateCommand.CreateTableTarget(database, "[db].[dbo].[Orders.With.Dot]").Truncate();

        command.VerifySet(x => x.CommandText = "TRUNCATE TABLE [db].[dbo].[Orders.With.Dot]", Times.Once);
        command.Verify(x => x.ExecuteNonQuery(), Times.Once);
    }

    [TestCase("db..Orders")]
    [TestCase("[unclosed")]
    public void CreateTableTarget_InvalidQualifiedName_Throws(string tableName)
    {
        var url = DubUrlClientFactory.CreateSqlServerUrl("mssql://server/db");
        using var database = new DatabaseUrl(url, new CommandProvisionerFactory(), NullQueryLogger.Instance);

        Assert.That(() => TruncateCommand.CreateTableTarget(database, tableName), Throws.ArgumentException);
    }
}
