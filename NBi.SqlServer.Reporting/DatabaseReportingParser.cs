using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using System.IO;
using System.Linq;
using NBi.Core.Query.Client;
using NBi.Core.Report;

namespace NBi.SqlServer.Reporting;

internal sealed class DatabaseReportingParser : IReportingParser
{
    private static readonly Lazy<DubUrlClientFactory> urlClientFactory = new();
    private readonly Func<string, DbConnection> createConnection;

    public DatabaseReportingParser()
        : this(CreateCatalogConnection)
    {
    }

    internal DatabaseReportingParser(Func<string, DbConnection> createConnection)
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
        using var conn = createConnection(source);
        using var cmd = conn.CreateCommand();
        ConfigureCommand(cmd, "ListDataSet",
            new SqlParameter("ReportPath", SqlDbType.NVarChar, 425) { Value = reportPath },
            new SqlParameter("ReportName", SqlDbType.NVarChar, 425) { Value = reportName });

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
        using var conn = createConnection(source);
        using var cmd = conn.CreateCommand();
        ConfigureCommand(cmd, "ListSharedDataSet",
            new SqlParameter("ReportPath", SqlDbType.NVarChar, 425) { Value = reportPath },
            new SqlParameter("ReportName", SqlDbType.NVarChar, 425) { Value = reportName });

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
        using var conn = createConnection(source);
        using var cmd = conn.CreateCommand();
        ConfigureCommand(cmd, "QueryFromSharedDataSet",
            new SqlParameter("SharedDataSetPath", SqlDbType.NVarChar, 425) { Value = path },
            new SqlParameter("SharedDataSetName", SqlDbType.NVarChar, 425) { Value = reference });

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

    internal static SqlConnection CreateCatalogConnection(string source)
    {
        var schemeSeparator = source.IndexOf("://", StringComparison.Ordinal);
        if (schemeSeparator <= 0 || !Uri.CheckSchemeName(source[..schemeSeparator]))
            return new SqlConnection(source);

        var connection = urlClientFactory.Value.Instantiate(source).CreateNew();
        if (connection is SqlConnection sqlConnection)
            return sqlConnection;

        (connection as IDisposable)?.Dispose();
        throw new ArgumentException(
            "A ReportServer source URL must use the SQL Server SqlClient provider, for example mssql://server/ReportServer.",
            nameof(source));
    }

    private static void ConfigureCommand(DbCommand command, string script, params SqlParameter[] parameters)
    {
        using var stream = typeof(DatabaseReportingParser).Assembly
            .GetManifestResourceStream($"NBi.SqlServer.Reporting.ReportServer{script}.sql")
            ?? throw new InvalidOperationException($"The embedded ReportServer SQL script '{script}' is missing.");
        using var reader = new StreamReader(stream);
        command.CommandText = reader.ReadToEnd();
        command.Parameters.AddRange(parameters);
    }
}
