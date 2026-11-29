using DubUrl.Querying.Parametrizing;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Core.Query.Client;
using NBi.Extensibility.Query;
using System.Data;
using System.Data.Common;

namespace NBi.Core.Query.Command;

internal class DubUrlCommandFactory : DbCommandFactory
{
    public override bool CanHandle(IClient client) => client is DubUrlClient;

    protected override IDbDataParameter CreateParameter(IClient? client, IDbCommand command, string name, object value)
    {
        // ADOMD infers XMLA parameter types from their values.
        if (command is AdomdCommand)
        {
            var adomdParameter = command.CreateParameter();
            adomdParameter.ParameterName = name.StartsWith('@') ? name[1..] : name;
            adomdParameter.Value = value;
            return adomdParameter;
        }

        var url = ((DubUrlClient)client!).Url;

        // Preserve the parameter names expected by existing SQL Server queries.
        name = command switch
        {
            _ when name.Length > 0 && char.IsLetter(name[0]) && command.GetType().FullName == DubUrlClientFactory.SqlServerCommandTypeName => "@" + name,
            _ => name,
        };

        var parameter = url.Parametrizer.CreateParameter(command, new DubUrlParameterObject(name, value));
        if (parameter is DbParameter inferred)
            inferred.ResetDbType();

        return parameter;
    }
}
