using NBi.Extensibility;
using NBi.Extensibility.FlatFile;
using CsvReader = PocketCsvReader.CsvReader;
using PocketCsvReader.Configuration;
using System;
using System.Data;

namespace NBi.Framework.Testing;

public class TsvReader : IFlatFileReader
{
    private readonly CsvReader reader;

    public TsvReader()
    {
        reader = new CsvReaderBuilder()
            .WithDialect(dialect => dialect
                .WithDelimiter('\t')
                .WithQuoteChar('"')
                .WithHeader(true)
                .WithMissingCell("(empty)")
                .WithNullSequence("(null)"))
            .WithFilter("areacode", static value => value.Contains("10YBE", StringComparison.Ordinal))
            .Build();

        reader.ProgressStatusChanged += (_, e) =>
            ProgressStatusChanged?.Invoke(this, new ProgressStatusEventArgs(e.Status, e.Progress.Current, e.Progress.Total));
    }

    public event ProgressStatusHandler? ProgressStatusChanged;

    public DataTable ToDataTable(string filename) => reader.ToDataTable(filename);
}
