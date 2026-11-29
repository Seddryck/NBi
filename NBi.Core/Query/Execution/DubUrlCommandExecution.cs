using System.Data;
using System.Data.Common;
using DubUrl;
using DubUrl.Mapping;
using DubUrl.Querying;
using DubUrl.Querying.Dialects;
using DubUrl.Querying.Parametrizing;
using DubUrl.Querying.Reading;

namespace NBi.Core.Query.Execution;

// Prepare an already-configured NBi command through DubUrl so execution and result reading use its error translation.
internal sealed class DubUrlCommandExecution : DatabaseUrl
{
    private DubUrlCommandExecution(IDbConnection connection, Provisioner provisioner)
        : base(new OpenConnectionUrl(connection), provisioner, NullQueryLogger.Instance)
    { }

    public static TResult Run<TResult>(IDbCommand source, Func<IDbCommand, TResult> execute)
    {
        var provisioner = new Provisioner(source);
        using var database = new DubUrlCommandExecution(source.Connection!, provisioner);
        using var command = database.PrepareCommand(provisioner);
        return execute(command);
    }

    private sealed class OpenConnectionUrl(IDbConnection connection)
        : ConnectionUrl(string.Empty, EmptyRegistry)
    {
        private static readonly ISchemeRegistry EmptyRegistry = new ProviderCatalogBuilder().Build();

        // NBi supplies the prepared SQL and parameters, so this context needs no provider-specific rewriting.
        public override IDialect Dialect => PreparedCommandDialect;
        public override IParametrizer Parametrizer { get; } = new PositionalParametrizer();
        public override IDbConnection Open() => connection;

        private static readonly IDialect PreparedCommandDialect = CreateDialect();

        private static IDialect CreateDialect()
        {
            var builder = new DialectRegistryBuilder();
            builder.AddDialect<AnsiDialect>(["ansi"]);
            return builder.Build().Get<AnsiDialect>();
        }
    }

    private sealed class Provisioner(IDbCommand source) : CommandProvisionerFactory, ICommandProvisioner, ICommandProvider
    {
        public override ICommandProvisioner[] Instantiate(ICommandProvider provider, ConnectionUrl connectionUrl) => [this];

        public string Read(IDialect dialect, IConnectivity connectivity) => source.CommandText;

        public bool Exists(IDialect dialect, IConnectivity connectivity, bool includeDefault = false) => true;

        public void Execute(IDbCommand command)
        {
            command.CommandText = source.CommandText;
            command.CommandTimeout = source.CommandTimeout;
            command.CommandType = source.CommandType;
            command.Transaction = source.Transaction;
            command.UpdatedRowSource = source.UpdatedRowSource;

            foreach (IDbDataParameter parameter in source.Parameters)
                command.Parameters.Add(CloneParameter(command, parameter));
        }

        private static IDbDataParameter CloneParameter(IDbCommand command, IDbDataParameter original)
        {
            if (original is ICloneable cloneable && cloneable.Clone() is IDbDataParameter copy)
                return copy;

            var parameter = command.CreateParameter();
            parameter.ParameterName = original.ParameterName;
            parameter.DbType = original.DbType;
            parameter.Direction = original.Direction;
            parameter.Size = original.Size;
            parameter.Precision = original.Precision;
            parameter.Scale = original.Scale;
            parameter.SourceColumn = original.SourceColumn;
            parameter.SourceVersion = original.SourceVersion;
            parameter.Value = original.Value;
            if (parameter is DbParameter destination && original is DbParameter sourceParameter)
            {
                destination.IsNullable = sourceParameter.IsNullable;
                destination.SourceColumnNullMapping = sourceParameter.SourceColumnNullMapping;
            }
            return parameter;
        }
    }
}
