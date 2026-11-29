using NBi.Core.Configuration;

namespace NBi.Core.Report;

public class ReportingParserFactory
{
    private static readonly Lazy<IReportingParserProvider> provider = OptionalComponent.Create<IReportingParserProvider>(
        "NBi.SqlServer.Reporting",
        "NBi.SqlServer.Reporting.ReportingParserProvider");

    internal static IReportingParserProvider Provider => provider.Value;

    public virtual IReportingParser Instantiate(string source) => Provider.Instantiate(source);
}
