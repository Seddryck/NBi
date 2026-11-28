namespace NBi.Core.Report;

internal interface IReportingParserProvider
{
    IReportingParser Instantiate(string source);
    IReportingParser CreateDatabaseParser();
}
