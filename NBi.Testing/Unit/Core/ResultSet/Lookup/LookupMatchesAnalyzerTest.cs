using System.Data;
using System.Linq;
using NBi.Core.ResultSet;
using NBi.Core.ResultSet.Lookup;
using NBi.Core.ResultSet.Lookup.Violation;
using NUnit.Framework;

namespace NBi.Testing.Unit.Lookup;

public class LookupMatchesAnalyzerTest
{
    [Test]
    public void Execute_MissingKeyInReference_ReportsOnlyTheUnmatchedCandidate()
    {
        using var candidate = BuildResultSet(("Key0", 0), ("Key1", 1));
        using var reference = BuildResultSet(("Key0", 0), ("Key2", 1), ("Key2", 1), ("Key0", 1), ("Key2", 1));
        var key = new ColumnOrdinalIdentifier(0);
        var value = new ColumnOrdinalIdentifier(1);
        var keys = new ColumnMappingCollection { new ColumnMapping(key, key, ColumnType.Text) };
        var values = new ColumnMappingCollection { new ColumnMapping(value, value, ColumnType.Text) };
        var analyzer = new LookupMatchesAnalyzer(keys, values);

        var violations = analyzer.Execute(candidate, reference);

        Assert.That(violations, Has.Count.EqualTo(1));
        var violation = violations.Values.Single();
        Assert.That(violation.State, Is.EqualTo(RowViolationState.Unexpected));
        Assert.That(violation.Rows.Single()[0], Is.EqualTo("Key1"));
    }

    private static DataTableResultSet BuildResultSet(params (string Key, int Value)[] rows)
    {
        var table = new DataTable();
        table.Columns.Add("Key", typeof(string));
        table.Columns.Add("Value", typeof(string));
        foreach (var (key, value) in rows)
            table.Rows.Add(key, value);

        return new DataTableResultSet(table);
    }
}
