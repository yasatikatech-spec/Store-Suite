using System.Globalization;
using System.Reflection;
using System.Text;
using StoreSuiteSM.Application.Interfaces;

namespace StoreSuiteSM.Infrastructure.Export;

public class CsvExportService : IExportService
{
    public ExportFormat Format => ExportFormat.Csv;
    public string ContentType => "text/csv";
    public string FileExtension => "csv";

    public byte[] Export<T>(IReadOnlyList<T> rows, string sheetName)
    {
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var builder = new StringBuilder();

        builder.AppendLine(string.Join(',', properties.Select(p => EscapeCsvField(p.Name))));

        foreach (var row in rows)
        {
            var values = properties.Select(p =>
                EscapeCsvField(Convert.ToString(p.GetValue(row), CultureInfo.InvariantCulture) ?? string.Empty));
            builder.AppendLine(string.Join(',', values));
        }

        return Encoding.UTF8.GetBytes(builder.ToString());
    }

    private static string EscapeCsvField(string field)
    {
        if (field.Contains(',') || field.Contains('"') || field.Contains('\n'))
        {
            return $"\"{field.Replace("\"", "\"\"")}\"";
        }

        return field;
    }
}
