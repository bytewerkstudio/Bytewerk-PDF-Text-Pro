namespace BytewerkPdfTextPro.Core.Models;

public sealed record ConversionJob(
    string FilePath,
    string OutputDirectory,
    bool UseOcrFallback = true,
    string OcrLanguages = "deu+eng");

