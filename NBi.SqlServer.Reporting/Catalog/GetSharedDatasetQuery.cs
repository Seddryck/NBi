namespace NBi.SqlServer.Reporting.Catalog;

internal sealed class GetSharedDatasetQuery(string datasetPath, string datasetName)
    : ReportServerCatalogQuery(
        "ReportServerQueryFromSharedDataSet",
        new CatalogParameter("SharedDataSetPath", datasetPath),
        new CatalogParameter("SharedDataSetName", datasetName))
{
}
