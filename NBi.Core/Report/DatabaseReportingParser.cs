namespace NBi.Core.Report;

public class DatabaseReportingParser : IReportingParser
{
    public ReportingCommand ExtractCommand(ReportDataSetRequest request)
        => ReportingParserFactory.Provider.CreateDatabaseParser(request.Source).ExtractCommand(request);

    public ReportingCommand ExtractCommand(SharedDatasetRequest request)
        => ReportingParserFactory.Provider.CreateDatabaseParser(request.Source).ExtractCommand(request);
}
