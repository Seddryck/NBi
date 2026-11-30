namespace NBi.SqlServer.Reporting.Catalog;

internal sealed class ListReportDatasetsQuery(string reportPath, string reportName)
    : ReportServerCatalogQuery(
        "ReportServerListDataSet",
        new CatalogParameter("ReportPath", reportPath),
        new CatalogParameter("ReportName", reportName))
{
}
