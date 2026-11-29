using DubUrl.Mapping;
using DubUrl.Rewriting;
using NBi.Extensibility.Query;
using System.Data.Common;

namespace NBi.Core.Query.Client;

class SqlClientFactory : DbClientFactory
{
    protected override DbProviderFactory? ParseConnectionString(string connectionString)
    {
        DbProviderFactory factory;
        try
        {
            factory = DubUrlClientFactory.GetSqlServerProviderFactory();
        }
        catch (Exception ex) when (ex is ProviderNotFoundException or SchemeNotFoundException)
        {
            return null;
        }

        var builder = factory.CreateConnectionStringBuilder();
        if (builder is null)
            return null;

        try
        {
            builder.ConnectionString = connectionString;
        }
        catch (ArgumentException)
        {
            return null;
        }
        catch (FormatException)
        {
            return null;
        }

        return builder.TryGetValue("Data Source", out var server) && server is string { Length: > 0 }
            && builder.TryGetValue("Initial Catalog", out var database) && database is string { Length: > 0 }
            ? factory
            : null;
    }

    protected override IClient Instantiate(DbProviderFactory factory, string connectionString)
        => new DbClient(factory, DubUrlClientFactory.SqlServerConnectionType, connectionString);
}
