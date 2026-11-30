using DubUrl.Querying;
using DubUrl.Querying.Parametrizing;
using DubUrl.Querying.Reading;

namespace NBi.SqlServer.Reporting.Catalog;

internal abstract class ReportServerCatalogQuery : ParametrizedEmbeddedResourceCommand
{
    private static readonly EmbeddedResourceManager resources = new(typeof(ReportServerCatalogQuery).Assembly);

    protected ReportServerCatalogQuery(string resourceName, params CatalogParameter[] parameters)
        : base(resources, $"NBi.SqlServer.Reporting.{resourceName}", parameters, NullQueryLogger.Instance)
    {
    }

    protected sealed class CatalogParameter(string name, string value)
        : DubUrlParameterStringUnicode(name, value), IParameterSizable
    {
        public int Size => 425;
    }
}
