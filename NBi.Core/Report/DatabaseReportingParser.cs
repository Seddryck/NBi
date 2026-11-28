namespace NBi.Core.Report;

public class DatabaseReportingParser : IReportingParser
{
    private readonly Lazy<IReportingParser> parser;

    public DatabaseReportingParser()
        => parser = new(() => ReportingParserFactory.Provider.CreateDatabaseParser());

    internal DatabaseReportingParser(IReportingParser implementation)
        => parser = new(() => implementation);

    public ReportingCommand ExtractCommand(ReportDataSetRequest request) => parser.Value.ExtractCommand(request);

    public ReportingCommand ExtractCommand(SharedDatasetRequest request) => parser.Value.ExtractCommand(request);
}
