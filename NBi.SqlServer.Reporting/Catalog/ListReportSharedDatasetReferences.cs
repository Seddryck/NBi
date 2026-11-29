namespace NBi.SqlServer.Reporting.Catalog;

internal sealed class ListReportSharedDatasetReferences(string reportPath, string reportName)
    : ReportServerCatalogQuery(
        "ReportServerListSharedDataSet",
        new CatalogParameter("ReportPath", reportPath),
        new CatalogParameter("ReportName", reportName))
{
}
