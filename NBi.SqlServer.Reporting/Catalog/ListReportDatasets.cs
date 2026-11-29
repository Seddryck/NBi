namespace NBi.SqlServer.Reporting.Catalog;

internal sealed class ListReportDatasets(string reportPath, string reportName)
    : ReportServerCatalogQuery(
        "ReportServerListDataSet",
        new CatalogParameter("ReportPath", reportPath),
        new CatalogParameter("ReportName", reportName))
{
}
