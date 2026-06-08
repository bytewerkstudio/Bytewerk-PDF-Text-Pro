namespace BytewerkPdfTextPro.Core.Models;

public sealed record ConversionResult(
    string FilePath,
    bool Success,
    string Text,
    string? OutputPath,
    string Message,
    int PageCount,
    bool UsedOcr)
{
    public static ConversionResult Failed(string filePath, string message)
        => new(filePath, false, string.Empty, null, message, 0, false);
}

