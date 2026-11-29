using DubUrl;
using DubUrl.Adomd.Mapping;
using DubUrl.Mapping;
using DubUrl.OleDb.Mapping;
using DubUrl.Registering;
using DubUrl.Rewriting.Implementation;
using NBi.Extensibility.Query;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NBi.Core.Query.Client;

internal class DubUrlClientFactory : IClientFactory
{
    private static readonly Lazy<ISchemeRegistry> registry = new(CreateRegistry);

    private static ISchemeRegistry CreateRegistry()
    {
        //Automatically load the 3 assemblies (DubUrl, DubUrl.OleDb and DubUrl.Adomd)
        var assemblies = new[]
        {
            typeof(OdbcRewriter).Assembly,
            typeof(OleDbRewriter).Assembly,
            typeof(PowerBiDesktopDatabase).Assembly
        };

        new ProviderFactoriesRegistrator(new BinFolderDiscoverer(assemblies)).Register();

        return new SchemeRegistryBuilder()
            .WithAssemblies(assemblies)
            .WithAutoDiscoveredMappings()
            .Build();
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
