using DubUrl;
using DubUrl.Mapping.Implementation;
using DubUrl.Querying;
using DubUrl.Querying.Dialects;
using DubUrl.Querying.Parametrizing;
using DubUrl.Querying.Reading;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using System.Linq;
using NBi.Core.Query.Client;
using NBi.Core.Report;

namespace NBi.SqlServer.Reporting;

internal sealed class DatabaseReportingParser : IReportingParser
{
    private static readonly EmbeddedResourceManager catalogResources = new(typeof(DatabaseReportingParser).Assembly);
    private static readonly CommandProvisionerFactory commandProvisioners = new();
    private static readonly Lazy<MsSqlServerMapper> nativeMapper = new(CreateNativeMapper);

    private readonly Func<string, (DbConnection Connection, ConnectionUrl? Url)> createConnection;

    public DatabaseReportingParser()
        : this(CreateCatalogConnection)
    {
    }

    internal DatabaseReportingParser(Func<string, (DbConnection Connection, ConnectionUrl? Url)> createConnection)
        => this.createConnection = createConnection;

    public ReportingCommand ExtractCommand(ReportDataSetRequest request)
    {
        var otherDataSets = new List<string>();
        var query = SearchDataSet(
            request.Source
            , request.Path
            , request.ReportName
            , request.DataSetName
            , otherDataSets);
        if (query == null)
        {
            var reference = SearchSharedDataSet(
                request.Source
                , request.Path
                , request.ReportName
                , request.DataSetName
                , otherDataSets);
            if (!string.IsNullOrEmpty(reference))
                query = ReadQueryFromSharedDataSet(request.Source, request.Path, reference);
        }

        if (query != null)
            return query;

        if (otherDataSets.Count == 0)
            throw new ArgumentException(string.Format("No report found on path '{0}' with name '{1}'", request.Path, request.ReportName));
        else if (otherDataSets.Count == 1)
            throw new ArgumentException(string.Format("The requested dataset ('{2}') wasn't found for the report on path '{0}' with name '{1}'. The dataset for this report is {3}", request.Path, request.ReportName, request.DataSetName, otherDataSets[0]));
        else
            throw new ArgumentException(string.Format("The requested dataset ('{2}') wasn't found for the report on path '{0}' with name '{1}'. The datasets for this report are {3}", request.Path, request.ReportName, request.DataSetName, String.Join(", ", (string[])[.. otherDataSets])));
    }

    public ReportingCommand ExtractCommand(SharedDatasetRequest request)
    {
        var query = ReadQueryFromSharedDataSet(request.Source, request.Path, request.SharedDatasetName);
        if (query != null)
            return query;

        throw new ArgumentException(string.Format("The requested shared dataset ('{1}') wasn't found on path '{0}'.", request.Path, request.SharedDatasetName));
    }

    private ReportingCommand? SearchDataSet(string source, string reportPath, string reportName, string dataSetName, List<string> otherDataSets)
    {
        var (connection, url) = createConnection(source);
        using var conn = connection;
        using var cmd = conn.CreateCommand();
        ProvisionCatalogCommand(cmd, url, "ListDataSet",
            new CatalogParameter("ReportPath", reportPath),
            new CatalogParameter("ReportName", reportName));

        conn.Open();
        using var dr = cmd.ExecuteReader();

        while (dr.Read())
        {
            if (dr.GetString(2) == dataSetName)
            {
                var command = new ReportingCommand
                {
                    CommandType = (CommandType)Enum.Parse(typeof(CommandType), dr.GetString(4)), //CommandType
                    Text = dr.GetString(5) //CommandText
                };
                return command;
            }
            else
            {
                otherDataSets.Add(dr.GetString(2));
            }
        }

        return null;
    }

    private string? SearchSharedDataSet(string source, string reportPath, string reportName, string dataSetName, List<string> otherDataSets)
    {
        var (connection, url) = createConnection(source);
        using var conn = connection;
        using var cmd = conn.CreateCommand();
        ProvisionCatalogCommand(cmd, url, "ListSharedDataSet",
            new CatalogParameter("ReportPath", reportPath),
            new CatalogParameter("ReportName", reportName));

        conn.Open();
        using var dr = cmd.ExecuteReader();

        while (dr.Read())
        {
            if (dr.GetString(2) == dataSetName)
                return dr.GetString(3);
            else
                otherDataSets.Add(dr.GetString(2));
        }

        return null;
    }

    private ReportingCommand? ReadQueryFromSharedDataSet(string source, string path, string reference)
    {
        var (connection, url) = createConnection(source);
        using var conn = connection;
        using var cmd = conn.CreateCommand();
        ProvisionCatalogCommand(cmd, url, "QueryFromSharedDataSet",
            new CatalogParameter("SharedDataSetPath", path),
            new CatalogParameter("SharedDataSetName", reference));

        conn.Open();
        using var dr = cmd.ExecuteReader();

        if (dr.Read())
        {
            var command = new ReportingCommand
            {
                CommandType = (CommandType)Enum.Parse(typeof(CommandType), dr.GetString(2)), //CommandType
                Text = dr.GetString(3) //CommandText
            };
            return command;
        }
        return null;
    }

    internal static (DbConnection Connection, ConnectionUrl? Url) CreateCatalogConnection(string source)
    {
        var schemeSeparator = source.IndexOf("://", StringComparison.Ordinal);
        if (schemeSeparator <= 0 || !Uri.CheckSchemeName(source[..schemeSeparator]))
            return (new SqlConnection(source), null);

        var url = new DubUrlClientFactory().CreateConnectionUrl(source);
        var connection = url.Connect();
        if (connection is SqlConnection sqlConnection)
            return (sqlConnection, url);

        connection.Dispose();
        throw new ArgumentException(
            "A ReportServer source URL must use the SQL Server SqlClient provider, for example mssql://server/ReportServer.",
            nameof(source));
    }

    private static void ProvisionCatalogCommand(
        DbCommand command, ConnectionUrl? url, string script, params DubUrlParameter[] parameters)
    {
        var resource = new ParametrizedEmbeddedResourceCommand(
            catalogResources, $"NBi.SqlServer.Reporting.ReportServer{script}", parameters, NullQueryLogger.Instance);
        if (url is not null)
        {
            foreach (var provisioner in commandProvisioners.Instantiate(resource, url))
                provisioner.Execute(command);
            return;
        }

        var mapper = nativeMapper.Value;
        command.CommandType = CommandType.Text;
        command.CommandText = resource.Read(mapper.GetDialect(), mapper.GetConnectivity());
        var parametrizer = mapper.GetParametrizer();
        foreach (var parameter in resource.Parameters)
            command.Parameters.Add(parametrizer.CreateParameter(command, parameter));
    }

    private static MsSqlServerMapper CreateNativeMapper()
    {
        var builder = new DialectBuilder();
        builder.AddAliases<TSqlDialect>(["mssql"]);
        builder.Build();
        return new MsSqlServerMapper(new SqlConnectionStringBuilder(), builder.Get<TSqlDialect>(), new NamedParametrizer());
    }

    private sealed class CatalogParameter(string name, string value) : DubUrlParameterStringUnicode(name, value), IParameterSizable
    {
        public int Size => 425;
    }
}
