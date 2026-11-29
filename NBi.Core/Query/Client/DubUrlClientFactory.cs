using DubUrl;
using DubUrl.Adomd.Mapping;
using DubUrl.Adomd.Wrappers;
using DubUrl.Mapping;
using DubUrl.OleDb.Mapping;
using NBi.Extensibility.Query;
using System;
using System.Data.Common;

namespace NBi.Core.Query.Client;

internal class DubUrlClientFactory : IClientFactory
{
    private static readonly Lazy<ISchemeRegistry> registry = new(CreateRegistry);

    private static ISchemeRegistry CreateRegistry()
    {
        DbProviderFactories.RegisterFactory("Microsoft.AnalysisServices.AdomdClient", AdomdFactory.Instance);
        DbProviderFactories.RegisterFactory("Microsoft.Data.SqlClient", Microsoft.Data.SqlClient.SqlClientFactory.Instance);
        DbProviderFactories.RegisterFactory("System.Data.Odbc", System.Data.Odbc.OdbcFactory.Instance);

        var catalog = new ProviderCatalogBuilder()
            .AddModule(new AttributeProviderModule(typeof(PowerBiDesktopDatabase).Assembly));

        if (OperatingSystem.IsWindows())
        {
            DbProviderFactories.RegisterFactory("System.Data.OleDb", System.Data.OleDb.OleDbFactory.Instance);
            catalog.AddModule(new AttributeProviderModule(
                typeof(OleDbMapper).Assembly,
                typeof(DubUrl.Provider.Excel.Metadata.MsExcelDatabase).Assembly,
                System.Reflection.Assembly.Load("DubUrl.Provider.Access"),
                System.Reflection.Assembly.Load("DubUrl.Provider.SqlServer"),
                System.Reflection.Assembly.Load("DubUrl.Provider.MySql"),
                System.Reflection.Assembly.Load("DubUrl.Provider.Oracle")));
        }

        return catalog.AddApplicationProviders().Build();
    }

    public bool CanHandle(string connectionString)
    {
        if (connectionString.IndexOf("://") < 0)
            return false;

        var scheme = connectionString.Split("://")[0];
        return registry.Value.CanHandle(scheme);
    }

    internal ConnectionUrl CreateConnectionUrl(string source) => new(source, registry.Value);

    public IClient Instantiate(string connectionString)
        => new DubUrlClient(connectionString, registry.Value);
}
