using DubUrl;
using DubUrl.BulkCopy;
using DubUrl.Mapping;
using DubUrl.Provider.Sqlite.Mapping;
using DubUrl.Querying.Parametrizing;
using Microsoft.Data.Sqlite;
using Microsoft.Data.SqlClient;
using Moq;
using NBi.Core.Decoration.DataEngineering;
using NBi.Core.Decoration.DataEngineering.Commands;
using NBi.Core.Decoration.DataEngineering.Commands.SqlServer;
using NBi.Core.Query.Client;
using NBi.Core.Scalar.Resolver;
using NUnit.Framework;
using System.Data;

namespace NBi.Core.Testing.Decoration.DataEngineering;

public class DubUrlBulkLoadTest
{
    [Test]
    public void Execute_UrlWithBulkCapability_ForwardsCsvToProvider()
    {
        var bulkCopy = new RecordingBulkCopy();
        var catalog = new ProviderCatalogBuilder();
        var dialect = DubUrlClientFactory.CreateUrl("sqlite:///:memory:").Dialect;
        catalog.AddProvider(new ProviderRegistration("SQLite test", ["bulktest"], "Microsoft.Data.Sqlite",
            () => SqliteFactory.Instance, dialect, () => new NamedParametrizer(),
            context => new SqliteMapper(context.ConnectionStringBuilder, context.Dialect, context.Parametrizer, context.RootPath))
            { BulkCopyProvider = bulkCopy });
        const string connectionString = "bulktest:///:memory:";
        var client = new DubUrlClient(new ConnectionUrl(connectionString, catalog.Build()), connectionString);
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "first;second\r\n");
            var args = new TableLoadCommandArgs(Guid.NewGuid(), connectionString,
                new LiteralScalarResolver<string>("sales"), new LiteralScalarResolver<string>(path));

            var command = new DataEngineeringFactory().Instantiate(args, client);
            Assert.That(command, Is.TypeOf<DubUrlBulkLoadCommand>());
            command.Execute();

            Assert.That(bulkCopy.Table, Is.EqualTo("sales"));
            Assert.That(bulkCopy.Values, Is.EqualTo(new[] { "first", "second" }));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public void CreateSqlServerBulkCopyEngine_NativeConnection_PreservesConnectionOptions()
    {
        const string connectionString = "Server=server;Database=db;Application Name=NBi;Packet Size=8192";
        var url = DubUrlClientFactory.CreateSqlServerUrl(connectionString);

        using var engine = new BulkCopyEngineFactory().Create(url);
        using var connection = url.Connect();

        Assert.That(connection, Is.TypeOf<SqlConnection>());
        Assert.That(new SqlConnectionStringBuilder(connection.ConnectionString),
            Is.EqualTo(new SqlConnectionStringBuilder(connectionString)));
    }

    [Test]
    public void CreateSqlServerBulkCopyEngine_DubUrl_UsesResolvedConnection()
    {
        var url = DubUrlClientFactory.CreateSqlServerUrl("mssql://server/db");

        using var engine = new BulkCopyEngineFactory().Create(url);
        using var connection = url.Connect();
        using var expected = DubUrlClientFactory.CreateUrl("mssql://server/db").Connect();

        Assert.That(connection, Is.TypeOf<SqlConnection>());
        Assert.That(connection.ConnectionString, Is.EqualTo(expected.ConnectionString));
    }

    [Test]
    public void Execute_SqlServerLoad_UsesTableLockAndOneInternalTransaction()
    {
        var bulkCopy = new RecordingBulkCopy();
        var source = new Mock<ConnectionUrl>(string.Empty, new ProviderCatalogBuilder().Build());
        source.SetupGet(url => url.BulkCopyProvider).Returns(bulkCopy);
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, "first;second\r\n");
            var args = new TableLoadCommandArgs(Guid.NewGuid(), "mssql://server/db",
                new LiteralScalarResolver<string>("sales"), new LiteralScalarResolver<string>(path));

            new BulkLoadCommand(args, source.Object).Execute();

            Assert.That(bulkCopy.Options, Is.EqualTo(new BulkCopyOptions
            {
                TableLock = true,
                TransactionMode = BulkCopyTransactionMode.PerBatch,
                BatchSize = int.MaxValue,
            }));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private sealed class RecordingBulkCopy : IBulkCopyProvider, IBulkCopyEngine
    {
        public string? Table { get; private set; }
        public object[]? Values { get; private set; }
        public BulkCopyOptions Options { get; private set; }

        public IBulkCopyEngine Create(ConnectionUrl url, IBulkCopyDependencyResolver dependencies) => this;

        public void Write(string tableName, IDataReader reader)
        {
            Table = tableName;
            Assert.That(reader.Read(), Is.True);
            Values = new object[reader.FieldCount];
            reader.GetValues(Values);
            Assert.That(reader.Read(), Is.False);
        }

        public void Write(string tableName, IDataReader reader, BulkCopyOptions options)
        {
            Options = options;
            Write(tableName, reader);
        }

        public void Dispose() { }
    }
}
