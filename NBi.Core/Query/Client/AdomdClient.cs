using DubUrl.Adomd;
using DubUrl.Adomd.Wrappers;
using DubUrl.Extensions;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Extensibility.Query;

namespace NBi.Core.Query.Client;

class AdomdClient : IClient
{
    private static readonly AnalysisServicesMetadataCapability Metadata = new();

    public string ConnectionString { get; }

    public Type UnderlyingSessionType => typeof(AdomdConnection);

    public AdomdClient(string connectionString)
        => ConnectionString = connectionString;

    public object CreateNew() => CreateConnection();

    public AdomdConnection CreateConnection()
    {
        var connection = CreateProviderConnection();
        try
        {
            connection.ConnectionString = ConnectionString;
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    internal static bool IsTabularServer(string connectionString)
    {
        try
        {
            using var connection = new AdomdClient(connectionString).CreateConnection();
            connection.Open();
            return Metadata.GetServerMode(connection) == AnalysisServicesServerMode.Tabular;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLineIf(Extensibility.NBiTraceSwitch.TraceWarning,
                $"Can't detect server mode for SSAS, using Olap. Initial message: {ex.Message}");
            return false;
        }
    }

    internal static AdomdConnection CreateProviderConnection()
    {
        var connection = AdomdFactory.Instance.CreateConnection();
        if (connection is IDubUrlConnectionWrapper { Connection: AdomdConnection native })
            return native;

        connection.Dispose();
        throw new InvalidOperationException("The DubUrl ADOMD provider did not expose an ADOMD connection.");
    }
}
