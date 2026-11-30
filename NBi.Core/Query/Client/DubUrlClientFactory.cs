using DubUrl;
using DubUrl.Adomd.Mapping;
using DubUrl.Mapping;
using DubUrl.Core.ProviderPacks;
using DubUrl.Adomd.Wrappers;
using DubUrl.OleDb.Mapping;
using DubUrl.Parsing;
using DubUrl.Provider.SqlServer.Metadata;
using System.Data.Common;
using NBi.Extensibility.Query;

namespace NBi.Core.Query.Client;

internal class DubUrlClientFactory : IClientFactory
{
    internal const string SqlServerCommandTypeName = "Microsoft.Data.SqlClient.SqlCommand";
    private const string SqlServerConnectionTypeName = "Microsoft.Data.SqlClient.SqlConnection";
    private const string SqlClientInvariantName = "Microsoft.Data.SqlClient";
    private const string SqlClientFactoryTypeName = "Microsoft.Data.SqlClient.SqlClientFactory, Microsoft.Data.SqlClient";

    private static readonly SchemeKey SqlServerScheme = SchemeKey.Parse("mssql");
    private static readonly Lazy<ISchemeRegistry> Registry = new(BuildRegistry);
    private static readonly Lazy<Type> SqlServerConnectionTypeCache = new(() =>
    {
        using var connection = CreateSqlServerConnection();
        return connection.GetType();
    });

    private static ISchemeRegistry BuildRegistry()
    {
        DbProviderFactories.RegisterFactory("Microsoft.AnalysisServices.AdomdClient", AdomdFactory.Instance);
        if (!DbProviderFactories.GetProviderInvariantNames().Contains(SqlClientInvariantName, StringComparer.OrdinalIgnoreCase)
            && Type.GetType(SqlClientFactoryTypeName, throwOnError: false) is { } factoryType)
            DbProviderFactories.RegisterFactory(SqlClientInvariantName, factoryType.AssemblyQualifiedName!);
        DbProviderFactories.RegisterFactory("System.Data.Odbc", System.Data.Odbc.OdbcFactory.Instance);
        if (OperatingSystem.IsWindows())
            DbProviderFactories.RegisterFactory("System.Data.OleDb", System.Data.OleDb.OleDbFactory.Instance);

        var catalog = new ProviderCatalogBuilder()
            .AddModule(new AttributeProviderModule(typeof(PowerBiDesktopDatabase).Assembly, typeof(MsSqlServerDatabase).Assembly));
        if (OperatingSystem.IsWindows())
        {
            catalog.AddModule(new AttributeProviderModule(
                typeof(OleDbMapper).Assembly,
                typeof(DubUrl.Provider.Excel.Metadata.MsExcelDatabase).Assembly,
                System.Reflection.Assembly.Load("DubUrl.Provider.Access"),
                System.Reflection.Assembly.Load("DubUrl.Provider.MySql"),
                System.Reflection.Assembly.Load("DubUrl.Provider.Oracle")));
        }

        var application = catalog.AddApplicationProviders().Build();
        var store = new ProviderPackStore(GetProviderStorePath());
        var diagnostics = new List<ProviderPackDiagnostic>();
        var installed = new ProviderCatalogBuilder().AddInstalledPacks(store, diagnostics).Build();
        if (diagnostics.Count > 0)
            throw new ProviderPackException("module-load-failed", string.Join(Environment.NewLine, diagnostics.Select(x => x.Message)));

        return new ProviderPackSchemeRegistry(installed, application);
    }

    private static string GetProviderStorePath()
    {
        var configuredPath = Environment.GetEnvironmentVariable("DUBURL_PROVIDER_STORE");
        if (!string.IsNullOrWhiteSpace(configuredPath))
            return configuredPath;

        var assemblyDirectory = Path.GetDirectoryName(typeof(DubUrlClientFactory).Assembly.Location);
        return Path.Combine(assemblyDirectory ?? AppContext.BaseDirectory, "DubUrl", "Providers");
    }

    public bool CanHandle(string connectionString)
    {
        var separator = connectionString.IndexOf("://", StringComparison.Ordinal);
        return separator > 0 && Registry.Value.CanHandle(connectionString[..separator]);
    }

    public IClient Instantiate(string connectionString)
        => new DubUrlClient(CreateUrl(connectionString), connectionString);

    internal static DbProviderFactory GetSqlServerProviderFactory()
        => Registry.Value.GetProviderFactory(SqlServerScheme);

    internal static Type SqlServerConnectionType => SqlServerConnectionTypeCache.Value;

    internal static bool IsSqlServerConnection(Type? type) => type?.FullName == SqlServerConnectionTypeName;

    internal static DbConnection CreateSqlServerConnection(string? connectionString = null)
    {
        var connection = GetSqlServerProviderFactory().CreateConnection()
            ?? throw new InvalidOperationException("The SQL Server provider did not create a connection.");
        if (connectionString is null)
            return connection;

        try
        {
            connection.ConnectionString = connectionString;
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    internal static ConnectionUrl CreateUrl(string connectionUrl) => new(connectionUrl, Registry.Value);

    internal static ConnectionUrl CreateSqlServerUrl(string connectionString)
        => new DubUrlClientFactory().CanHandle(connectionString)
            ? CreateUrl(connectionString)
            : new NativeSqlServerUrl(connectionString, Registry.Value);

    private sealed class NativeSqlServerUrl(string connectionString, ISchemeRegistry registry)
        : ConnectionUrl("mssql://localhost/master", registry)
    {
        // Resolve the SQL Server provider and its capabilities while keeping the caller's connection string.
        protected override ResolvedConnection ResolveConnection(ConnectionUri connectionUri)
            => base.ResolveConnection(connectionUri) with { ConnectionString = connectionString };
    }
}
