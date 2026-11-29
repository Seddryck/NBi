namespace NBi.SqlServer.Reporting.Catalog;

internal sealed class ListReportSharedDatasetReferencesQuery(string reportPath, string reportName)
    : ReportServerCatalogQuery(
        "ReportServerListSharedDataSet",
        new CatalogParameter("ReportPath", reportPath),
        new CatalogParameter("ReportName", reportName))
{
}
