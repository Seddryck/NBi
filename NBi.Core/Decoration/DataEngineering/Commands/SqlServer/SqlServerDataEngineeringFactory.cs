using NBi.Core.Decoration.DataEngineering;
using System;
using System.Data;
using NBi.Core.Query.Client;
using System.Linq;

namespace NBi.Core.Decoration.DataEngineering.Commands.SqlServer;

class SqlServerDataEngineeringFactory : IDataEngineeringFactory
{
    public IDecorationCommand Instantiate(IDataEngineeringCommandArgs args, IDbConnection connection)
    {
        if (!DubUrlClientFactory.IsSqlServerConnection(connection?.GetType()))
            throw new ArgumentException(nameof(connection));

        return args switch
        {
            TableLoadCommandArgs loadArgs => new BulkLoadCommand(loadArgs),
            TableTruncateCommandArgs resetArgs => new TruncateCommand(resetArgs),
            SqlBatchRunCommandArgs batchRunArgs => new BatchRunCommand(batchRunArgs),
            _ => throw new ArgumentException(),
        };
    }
}
