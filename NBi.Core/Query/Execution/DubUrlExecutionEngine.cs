using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Runtime.ExceptionServices;
using DubUrl;
using NBi.Core.Query.Client;

namespace NBi.Core.Query.Execution;

internal class DubUrlExecutionEngine : DbCommandExecutionEngine
{
    private readonly Func<IDbConnection> createConnection;
    private readonly bool connectionIsConfigured;

    public DubUrlExecutionEngine(IDbConnection connection, IDbCommand command)
        : base(connection, command)
        => createConnection = () => DbProviderFactories.GetFactory((DbConnection)connection)?.CreateConnection()
            ?? throw new InvalidOperationException("The database provider did not create a connection.");

    public DubUrlExecutionEngine(DubUrlClient client, DbCommand command)
        : base(command.Connection!, command)
    {
        createConnection = client.CreateConnection;
        connectionIsConfigured = true;
        var connection = command.Connection;
        command.Connection = null;
        connection?.Dispose();
    }

    internal override void OpenConnection(IDbConnection connection)
    {
        if (connectionIsConfigured)
        {
            connection.Open();
            return;
        }

        try
        {
            connection.ConnectionString = ConnectionString;
            connection.Open();
        }
        catch (Exception ex) when (ex is ArgumentException or DbException)
        {
            throw new ConnectionException(ex, ConnectionString);
        }
    }

    protected override TResult ExecuteCommand<TResult>(IDbCommand command, Func<IDbCommand, TResult> execute)
        => DubUrlCommandExecution.Run(command, execute);

    protected override T ConvertListValue<T>(object value)
        => connectionIsConfigured
            ? value is T result ? result : (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture)
            : base.ConvertListValue<T>(value);

    protected override void HandleException(Exception ex, IDbCommand command)
    {
        if (ex is DubUrlCommandTimeoutException)
            OnTimeout(ex, command);
        else
            ExceptionDispatchInfo.Throw(ex);
    }

    protected internal override IDbConnection NewConnection() => createConnection();

    protected override IDataAdapter NewDataAdapter(IDbCommand command) => new DubUrlDataAdapter(command);

    private sealed class DubUrlDataAdapter(IDbCommand command) : DbDataAdapter
    {
        public override int Fill(DataSet dataSet)
        {
            using var reader = command.ExecuteReader(CommandBehavior.SequentialAccess);
            return Fill(dataSet, "Table", reader, 0, 0);
        }
    }
}
