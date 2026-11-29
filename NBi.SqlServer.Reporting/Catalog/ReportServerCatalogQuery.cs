using DubUrl;
using DubUrl.Querying;
using DubUrl.Querying.Parametrizing;
using DubUrl.Querying.Reading;
using System.Data;

namespace NBi.SqlServer.Reporting.Catalog;

internal abstract class ReportServerCatalogQuery : ParametrizedEmbeddedResourceCommand
{
    private static readonly EmbeddedResourceManager resources = new(typeof(ReportServerCatalogQuery).Assembly);
    private static readonly CommandProvisionerFactory provisioners = new();

    protected ReportServerCatalogQuery(string resourceName, params CatalogParameter[] parameters)
        : base(resources, $"NBi.SqlServer.Reporting.{resourceName}", parameters, NullQueryLogger.Instance)
    {
    }

    public IDbCommand CreateCommand(IDbConnection connection, ConnectionUrl url)
    {
        var command = connection.CreateCommand();
        try
        {
            foreach (var provisioner in provisioners.Instantiate(this, url))
                provisioner.Execute(command);
            return command;
        }
        catch
        {
            command.Dispose();
            throw;
        }
    }

    protected sealed class CatalogParameter(string name, string value)
        : DubUrlParameterStringUnicode(name, value), IParameterSizable
    {
        public int Size => 425;
    }
}
