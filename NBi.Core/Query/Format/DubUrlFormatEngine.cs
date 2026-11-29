using System.Data;
using NBi.Core.Query.Execution;

namespace NBi.Core.Query.Format;

internal sealed class DubUrlFormatEngine(IDbConnection connection, IDbCommand command)
    : DubUrlExecutionEngine(connection, command), IFormatEngine
{
    public IEnumerable<string> ExecuteFormat() => ExecuteList<string>();
}
