using System.Data.Common;
using NBi.Core.Configuration;
using NBi.Core.Query.Client;
using NBi.Core.Query.Command;
using NBi.Extensibility.Query;

namespace NBi.Core.Query.Execution;

public class ExecutionEngineFactory : EngineFactory<IExecutionEngine>
{
    private readonly int builtInEngineCount;

    public ExecutionEngineFactory()
        : this(new ClientProvider(), new CommandProvider())
    { }

    public ExecutionEngineFactory(ClientProvider clientProvider, CommandProvider commandProvider)
        : this(clientProvider, commandProvider, null)
    { }

    public ExecutionEngineFactory(ClientProvider clientProvider, CommandProvider commandProvider, IExtensionsConfiguration? config)
        : base(clientProvider, commandProvider)
    {
        RegisterEngines([typeof(AdomdExecutionEngine)]);
        RegisterRelationalEngine(typeof(DubUrlExecutionEngine));
        builtInEngineCount = engines.Count;

        var extensions = config?.Extensions?.Keys.Where(type => typeof(IExecutionEngine).IsAssignableFrom(type)) ?? [];
        RegisterEngines(extensions.Except([typeof(AdomdExecutionEngine), typeof(DubUrlExecutionEngine)]).ToArray());
    }

    protected override IExecutionEngine InstantiateUnregistered(IClient client, ICommand command)
        => client is DubUrlClient dubUrl && command.Implementation is DbCommand dbCommand
            ? new DubUrlExecutionEngine(dubUrl, dbCommand)
            : base.InstantiateUnregistered(client, command);

    internal int ExtensionCount => engines.Count - builtInEngineCount;
}
