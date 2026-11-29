using DubUrl;
using DubUrl.Extensions;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Extensibility.Query;
using System.Data;

namespace NBi.Core.Query.Client;

internal class DubUrlClient(ConnectionUrl url, string connectionString) : IClient
{
    public string ConnectionString { get; } = connectionString;
    internal ConnectionUrl Url { get; } = url;

    public Type UnderlyingSessionType
    {
        get
        {
            using var connection = CreateConnection();
            return connection.GetType();
        }
    }

    public object CreateNew() => CreateConnection();

    public IDbConnection CreateConnection()
    {
        var connection = Url.Connect();
        // Keep the provider-created connection so native commands can return MDX cellsets.
        return connection is IDubUrlConnectionWrapper { Connection: AdomdConnection native }
            ? native
            : connection;
    }
}
