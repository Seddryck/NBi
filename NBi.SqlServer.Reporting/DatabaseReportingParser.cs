using DubUrl;
using DubUrl.Querying;
using DubUrl.Querying.Reading;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using NBi.Core.Report;
using NBi.SqlServer.Reporting.Catalog;

namespace NBi.SqlServer.Reporting;

internal sealed class DatabaseReportingParser : IReportingParser
{
    private readonly DatabaseUrl database;

    public DatabaseReportingParser(ConnectionUrl url)
        => database = new DatabaseUrl(url, new CommandProvisionerFactory(), NullQueryLogger.Instance);

    public ReportingCommand ExtractCommand(ReportDataSetRequest request)
    {
        var otherDataSets = new List<string>();
        var query = SearchDataSet(
            request.Path
            , request.ReportName
            , request.DataSetName
            , otherDataSets);
        if (query == null)
        {
            var reference = SearchSharedDataSet(
                request.Path
                , request.ReportName
                , request.DataSetName
                , otherDataSets);
            if (!string.IsNullOrEmpty(reference))
                query = ReadQueryFromSharedDataSet(request.Path, reference);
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
        var query = ReadQueryFromSharedDataSet(request.Path, request.SharedDatasetName);
        if (query != null)
            return query;

        throw new ArgumentException(string.Format("The requested shared dataset ('{1}') wasn't found on path '{0}'.", request.Path, request.SharedDatasetName));
    }

    private ReportingCommand? SearchDataSet(string reportPath, string reportName, string dataSetName, List<string> otherDataSets)
    {
        using var dr = database.ExecuteReader(new ListReportDatasetsQuery(reportPath, reportName));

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

    private string? SearchSharedDataSet(string reportPath, string reportName, string dataSetName, List<string> otherDataSets)
    {
        using var dr = database.ExecuteReader(new ListReportSharedDatasetReferencesQuery(reportPath, reportName));

        while (dr.Read())
        {
            if (dr.GetString(2) == dataSetName)
                return dr.GetString(3);
            else
                otherDataSets.Add(dr.GetString(2));
        }

        return null;
    }

    private ReportingCommand? ReadQueryFromSharedDataSet(string path, string reference)
    {
        using var dr = database.ExecuteReader(new GetSharedDatasetQuery(path, reference));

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
}
