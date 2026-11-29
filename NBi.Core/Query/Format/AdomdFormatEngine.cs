using System.Data;
using DubUrl.Adomd;
using DubUrl.Adomd.Wrappers;
using DubUrl.Extensions;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Core.Query.Execution;

namespace NBi.Core.Query.Format;

internal class AdomdFormatEngine : AdomdExecutionEngine, IFormatEngine
{
    protected internal AdomdFormatEngine(AdomdConnection connection, AdomdCommand command)
        : base(connection, command)
    { }

    public IEnumerable<string> Parse(CellSet? cellSet)
    {
        var formattedResults = new List<string>();
        if (cellSet is null)
            return formattedResults;

        foreach (var cell in cellSet.Cells)
            formattedResults.Add(cell.FormattedValue);

        return formattedResults;
    }

    public IEnumerable<string> ExecuteFormat()
    {
        using var connection = AdomdFactory.Instance.CreateConnection();
        // DubUrl 0.75.0 does not forward disposal to the wrapped ADOMD session.
        using var session = (connection as IDubUrlConnectionWrapper)?.Connection;
        OpenConnection(connection);
        using var command = CreateCellSetCommand(connection);
        StartWatch();

        CellSet? cellSet = null;
        try
        {
            cellSet = command.ExecuteCellSet();
        }
        catch (Exception ex)
        {
            HandleException(ex, Command);
        }
        finally
        {
            StopWatch();
        }

        return Parse(cellSet);
    }

    internal IDbCommand CreateCellSetCommand(IDbConnection connection)
    {
        var command = connection.CreateCommand();
        try
        {
            command.CommandText = Command.CommandText;
            command.CommandTimeout = Command.CommandTimeout;
            command.CommandType = Command.CommandType;

            foreach (IDbDataParameter parameter in Command.Parameters)
            {
                var copy = command.CreateParameter();
                copy.ParameterName = parameter.ParameterName;
                copy.Value = parameter.Value;
                copy.Direction = parameter.Direction;
                command.Parameters.Add(copy);
            }

            return command;
        }
        catch
        {
            command.Dispose();
            throw;
        }
    }
}
