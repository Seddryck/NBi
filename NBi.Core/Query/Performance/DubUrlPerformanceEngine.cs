using System.Data;
using NBi.Core.Query.Execution;

namespace NBi.Core.Query.Performance;

internal sealed class DubUrlPerformanceEngine(IDbConnection connection, IDbCommand command)
    : DbCommandPerformanceEngine(new DubUrlExecutionEngine(connection, command));
