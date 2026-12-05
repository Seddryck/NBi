using NBi.Extensibility;
using NBi.Extensibility.FlatFile;
using PocketCsvReader;
using System.Data;
using System.IO;
using System.Linq;

namespace NBi.Testing.Acceptance.Resources;

public class TsvReader : IFlatFileReader
{
    public event NBi.Extensibility.ProgressStatusHandler ProgressStatusChanged;

    public DataTable ToDataTable(string filename)
    {
        var profile = new CsvProfile('\t', '"', '"', "\r\n", true, false, 4096, "(empty)", "(null)");
        var reader = new CsvReader(profile);
        reader.ProgressStatusChanged += (_, e) => ProgressStatusChanged?.Invoke(
            this, new NBi.Extensibility.ProgressStatusEventArgs(e.Status, e.Progress.Current, e.Progress.Total));

        var lines = File.ReadLines(filename).Where((line, i) => i == 0 || line.Contains("10YBE"));
        using var input = new StringReader(string.Join("\r\n", lines));
        return reader.ToDataTable(input, false);
    }
}
