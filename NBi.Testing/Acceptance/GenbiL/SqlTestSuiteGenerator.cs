using System.Collections.Generic;
using NBi.GenbiL;
using NBi.GenbiL.Action;
using NBi.GenbiL.Action.Case;

namespace NBi.Testing.Acceptance.GenbiL;

internal sealed class SqlTestSuiteGenerator : TestSuiteGenerator
{
    protected override IEnumerable<IAction> Interpret(string input)
    {
        foreach (var action in base.Interpret(input))
        {
            if (action is LoadCaseFromQueryAction { ConnectionString: "SqlClient" } query)
                query.ConnectionString = ConnectionStringReader.GetSqlClient();

            yield return action;
        }
    }
}
