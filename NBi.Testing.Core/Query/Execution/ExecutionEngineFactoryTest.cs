using DubUrl.Adomd;
using DubUrl.Adomd.Wrappers;
using NBi.Core.Query.Format;
using NBi.Core.Query.Performance;
using NBi.Core.Query.Validation;
using Moq;
using NBi.Core.Injection;
using NBi.Core.Query;
using NBi.Core.Query.Command;
using NBi.Core.Query.Execution;
using NBi.Core.Query.Client;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NBi.Extensibility.Query;
using NBi.Extensibility;
using NBi.Testing;

namespace NBi.Core.Testing.Query.Execution;

public class ExecutionEngineFactoryTest
{
    private readonly ServiceLocator serviceLocator = new ServiceLocator();

    [TestCase("Data Source=server;Initial Catalog=db")]
    [TestCase("mssql://server/db")]
    public void Instantiate_SqlServerConnection_SelectsSqlServerEngines(string connectionString)
    {
        var query = Mock.Of<IQuery>(x => x.ConnectionString == connectionString && x.Statement == "select 1");

        var engine = (DubUrlExecutionEngine)serviceLocator.GetExecutionEngineFactory().Instantiate(query);
        using var connection = engine.NewConnection();
        Assert.That(connection.GetType().FullName, Is.EqualTo("Microsoft.Data.SqlClient.SqlConnection"));
        Assert.That(new ValidationEngineFactory().Instantiate(query), Is.TypeOf<SqlValidationEngine>());
        Assert.That(new PerformanceEngineFactory().Instantiate(query), Is.TypeOf<DubUrlPerformanceEngine>());
        Assert.That(new FormatEngineFactory().Instantiate(query), Is.TypeOf<DubUrlFormatEngine>());
    }

    [TestCase("Provider=MSOLAP;Data Source=server;Initial Catalog=db")]
    [TestCase("ssasmdx://server/db")]
    [TestCase("pbipremium://api.powerbi.com/v1.0/myOrganization/myWorkspace")]
    public void Instantiate_AdomdConnection_PreparesDubUrlCellsetCommand(string connectionString)
    {
        const string statement = "select @measure on 0";
        var query = new NBi.Core.Query.Query(statement, connectionString, TimeSpan.FromSeconds(15), [new QueryParameter("@measure", "Revenue")]);

        var engine = (AdomdExecutionEngine)serviceLocator.GetExecutionEngineFactory().Instantiate(query);
        using var connection = engine.NewConnection();
        using var command = connection.CreateCommand();
        Assert.That(connection, Is.TypeOf<Microsoft.AnalysisServices.AdomdClient.AdomdConnection>());
        Assert.That(command, Is.TypeOf<Microsoft.AnalysisServices.AdomdClient.AdomdCommand>());
        Assert.That(new PerformanceEngineFactory().Instantiate(query), Is.TypeOf<AdomdPerformanceEngine>());

        var format = (AdomdFormatEngine)new FormatEngineFactory().Instantiate(query);
        using var cellSetConnection = AdomdFactory.Instance.CreateConnection();
        using var cellSetCommand = format.CreateCellSetCommand(cellSetConnection);
        Assert.Multiple(() =>
        {
            Assert.That(cellSetCommand.CommandText, Is.EqualTo(statement));
            Assert.That(cellSetCommand.CommandTimeout, Is.EqualTo(15));
            Assert.That(cellSetCommand.Parameters.Count, Is.EqualTo(1));
            Assert.That(cellSetCommand.Parameters.Contains("measure"), Is.True);
            // A provider-created command reaches ADOMD, which requires an open connection.
            Assert.That(() => cellSetCommand.ExecuteCellSet(), Throws.InvalidOperationException);
        });
    }

    [TestCase("odbc+mssql://server/db", typeof(System.Data.Odbc.OdbcConnection))]
    [TestCase("oledb+xlsx:///customer.xlsx", typeof(System.Data.OleDb.OleDbConnection))]
    public void Instantiate_RelationalUrl_RecreatesProviderConnection(string connectionString, Type connectionType)
    {
        var query = Mock.Of<IQuery>(x => x.ConnectionString == connectionString && x.Statement == "select 1");

        var engine = (DubUrlExecutionEngine)serviceLocator.GetExecutionEngineFactory().Instantiate(query);
        using var connection = engine.NewConnection();
        Assert.That(connection, Is.TypeOf(connectionType));
        Assert.That(new PerformanceEngineFactory().Instantiate(query), Is.TypeOf<DubUrlPerformanceEngine>());
        Assert.That(new FormatEngineFactory().Instantiate(query), Is.TypeOf<DubUrlFormatEngine>());
    }

    [Test]
    public void Instantiate_NativeOdbcAndOleDb_UseDubUrlExecutionEngine()
    {
        foreach (var connectionString in new[] { ConnectionStringReader.GetOdbcSql(), ConnectionStringReader.GetOleDbSql() })
        {
            var query = Mock.Of<IQuery>(x => x.ConnectionString == connectionString && x.Statement == "select 1");
            Assert.That(serviceLocator.GetExecutionEngineFactory().Instantiate(query), Is.TypeOf<DubUrlExecutionEngine>());
        }
    }

    #region Fake
    public class FakeSession : IClient
    {
        public string ConnectionString => "fake://MyConnectionString";

        public Type UnderlyingSessionType => typeof(object);

        public object CreateNew() => throw new NotImplementedException();
    }

    public class FakeSessionFactory : IClientFactory
    {
        public bool CanHandle(string connectionString) => connectionString.StartsWith("fake://");

        public IClient Instantiate(string connectionString) => new FakeSession();
    }

    public class FakeCommand : ICommand
    {
        public object Implementation => new FakeImplementationCommand();

        public object Client => new FakeSession();

        public object CreateNew() => throw new NotImplementedException();
    }

    public class FakeImplementationCommand
    { }

    public class FakeCommandFactory : ICommandFactory
    {
        public bool CanHandle(IClient session) => session is FakeSession;

        public ICommand Instantiate(IClient session, IQuery query, ITemplateEngine engine) => new FakeCommand();
    }

    [SupportedCommandType(typeof(FakeImplementationCommand))]
    private class FakeExecutionEngine : IExecutionEngine
    {
        public FakeExecutionEngine(FakeSession session, object command)
        { }

        public DataSet Execute() => throw new NotImplementedException();
        public IEnumerable<T> ExecuteList<T>() => throw new NotImplementedException();
        public object ExecuteScalar() => throw new NotImplementedException();
    }

    #endregion

    [Test]
    public void Instantiate_FakeConnectionString_FakeExecutionEngine()
    {
        var localServiceLocator = new ServiceLocator();

        var query = Mock.Of<IQuery>(x => x.ConnectionString == "fake://MyConnectionString");

        var sessionFactory = localServiceLocator.GetSessionFactory();
        sessionFactory.RegisterFactories([typeof(FakeSessionFactory)]);

        var commandFactory = localServiceLocator.GetCommandFactory();
        commandFactory.RegisterFactories([typeof(FakeCommandFactory)]);

        var factory = new ExecutionEngineFactory(sessionFactory, commandFactory);
        factory.RegisterEngines([typeof(FakeExecutionEngine)]);

        var engine = factory.Instantiate(query);
        Assert.That(engine, Is.InstanceOf<FakeExecutionEngine>());
    }

    [Test]
    public void Instantiate_FakeConnectionStringExtensions_FakeExecutionEngine()
    {
        var localServiceLocator = new ServiceLocator();
        var setupConfig = localServiceLocator.GetConfiguration();
        var extensions = new Dictionary<Type, IDictionary<string, string>>
        {
            { typeof(FakeSessionFactory), new Dictionary<string, string>() },
            { typeof(FakeCommandFactory), new Dictionary<string, string>() },
            { typeof(FakeExecutionEngine), new Dictionary<string, string>() },
        };
        setupConfig.LoadExtensions(extensions);

        var query = Mock.Of<IQuery>(x => x.ConnectionString == "fake://MyConnectionString");

        var factory = localServiceLocator.GetExecutionEngineFactory();
        var engine = factory.Instantiate(query);
        Assert.That(engine, Is.InstanceOf<FakeExecutionEngine>());
    }
}
