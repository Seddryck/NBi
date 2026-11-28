using NBi.Core.Report;

namespace NBi.SqlServer.Reporting;

internal sealed class ReportingParserProvider : IReportingParserProvider
{
    public IReportingParser Instantiate(string source)
        => string.IsNullOrWhiteSpace(source)
            ? new FileReportingParser()
            : new NBi.Core.Report.DatabaseReportingParser(CreateDatabaseParser());

    public IReportingParser CreateDatabaseParser() => new DatabaseReportingParser();
}
