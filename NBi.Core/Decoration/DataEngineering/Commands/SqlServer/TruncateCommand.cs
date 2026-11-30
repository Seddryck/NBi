using System.Text.RegularExpressions;
using DubUrl;
using DubUrl.Querying;
using DubUrl.Querying.Reading;
using NBi.Core.Query.Client;

namespace NBi.Core.Decoration.DataEngineering.Commands.SqlServer;

class TruncateCommand : IDecorationCommand
{
    private const string Identifier = """(?:\[(?:[^\]]|\]\])+\]|"(?:[^"]|"")+"|[\p{L}\p{Nl}_@#][\p{L}\p{Nl}\p{Nd}\p{M}\p{Cf}_@$#]*)""";
    private static readonly Regex TableNamePattern = new(
        $$"""\A\s*(?<part>{{Identifier}})(?:\s*\.\s*(?<part>{{Identifier}})){0,2}\s*\z""",
        RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    private readonly TableTruncateCommandArgs args;

    public TruncateCommand(TableTruncateCommandArgs args) => this.args = args;

    public void Execute() => Execute(args.ConnectionString, args.TableName.Execute() ?? throw new NullReferenceException());

    internal void Execute(string connectionString, string tableName)
    {
        var url = DubUrlClientFactory.CreateSqlServerUrl(connectionString);
        using var database = new DatabaseUrl(url, new CommandProvisionerFactory(), NullQueryLogger.Instance);
        CreateTableTarget(database, tableName).Truncate();
    }

    internal static TableTarget CreateTableTarget(DatabaseUrl database, string tableName)
    {
        var match = TableNamePattern.Match(tableName);
        if (!match.Success)
            throw new ArgumentException("Expected a SQL Server table name with an optional schema and database.", nameof(tableName));

        var parts = match.Groups["part"].Captures.Select(part => Unquote(part.Value)).ToArray();
        return database.Table(parts[^1], parts.Length >= 2 ? parts[^2] : null, parts.Length == 3 ? parts[0] : null);
    }

    private static string Unquote(string part)
        => part[0] switch
        {
            '[' => part[1..^1].Replace("]]", "]", StringComparison.Ordinal),
            '"' => part[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal),
            _ => part,
        };
}
