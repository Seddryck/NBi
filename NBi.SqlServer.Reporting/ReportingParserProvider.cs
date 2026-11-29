using DubUrl;
using NBi.Core.Query.Client;
using NBi.Core.Report;

namespace NBi.SqlServer.Reporting;

internal sealed class ReportingParserProvider : IReportingParserProvider
{
    public IReportingParser Instantiate(string source)
        => string.IsNullOrWhiteSpace(source)
            ? new FileReportingParser()
            : new NBi.Core.Report.DatabaseReportingParser();

    public IReportingParser CreateDatabaseParser(string source)
        => new DatabaseReportingParser(CreateCatalogUrl(source));

    internal static ConnectionUrl CreateCatalogUrl(string source)
    {
        var schemeSeparator = source.IndexOf("://", StringComparison.Ordinal);
        if (schemeSeparator <= 0 || !Uri.CheckSchemeName(source[..schemeSeparator]))
        {
            throw new ArgumentException(
                "A ReportServer source must be a DubUrl URL, for example mssql://server/ReportServer.",
                nameof(source));
        }

        return new DubUrlClientFactory().CreateConnectionUrl(source);
    }
}
