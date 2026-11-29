using DubUrl;
using DubUrl.BulkCopy;
using NBi.Core.Query.Client;

namespace NBi.Core.Decoration.DataEngineering.Commands.SqlServer;

class BulkLoadCommand : IDecorationCommand
{
    private static readonly BulkCopyOptions Options = new()
    {
        TableLock = true,
        TransactionMode = BulkCopyTransactionMode.PerBatch,
        // The previous SqlBulkCopy call used a single internal transaction for the entire DataTable.
        BatchSize = int.MaxValue,
    };

    private readonly DubUrlBulkLoadCommand command;

    public BulkLoadCommand(TableLoadCommandArgs args)
        : this(args, DubUrlClientFactory.CreateSqlServerUrl(args.ConnectionString)) { }

    internal BulkLoadCommand(TableLoadCommandArgs args, ConnectionUrl url)
        => command = new DubUrlBulkLoadCommand(args, url, Options);

    public void Execute() => command.Execute();
}
