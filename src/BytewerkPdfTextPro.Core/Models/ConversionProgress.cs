namespace BytewerkPdfTextPro.Core.Models;

public sealed record ConversionProgress(
    string FilePath,
    int Percent,
    string Stage,
    int CurrentPage = 0,
    int TotalPages = 0);

