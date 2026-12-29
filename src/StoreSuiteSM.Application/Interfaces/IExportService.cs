namespace StoreSuiteSM.Application.Interfaces;

public enum ExportFormat
{
    Excel,
    Csv
}

public interface IExportService
{
    ExportFormat Format { get; }
    string ContentType { get; }
    string FileExtension { get; }

    byte[] Export<T>(IReadOnlyList<T> rows, string sheetName);
}
