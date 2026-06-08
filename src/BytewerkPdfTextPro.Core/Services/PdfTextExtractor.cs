using System.Text;
using BytewerkPdfTextPro.Core.Models;
using Docnet.Core;
using Docnet.Core.Models;
using Tesseract;
using UglyToad.PdfPig;

namespace BytewerkPdfTextPro.Core.Services;

public sealed class PdfTextExtractor : IPdfTextExtractor
{
    private const int RenderDpi = 220;
    private const int MinimumUsefulPageTextLength = 20;

    private readonly string _tessDataPath;

    public PdfTextExtractor(string? tessDataPath = null)
    {
        _tessDataPath = tessDataPath ?? Path.Combine(AppContext.BaseDirectory, "tessdata");
    }

    public Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Convert(job, progress, cancellationToken), cancellationToken);
    }

    private ConversionResult Convert(
        ConversionJob job,
        IProgress<ConversionProgress>? progress,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(job.FilePath))
        {
            return ConversionResult.Failed(job.FilePath, "Die PDF-Datei wurde nicht gefunden.");
        }

        if (!string.Equals(Path.GetExtension(job.FilePath), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return ConversionResult.Failed(job.FilePath, "Bitte waehle eine PDF-Datei aus.");
        }

        try
        {
            progress?.Report(new ConversionProgress(job.FilePath, 5, "Text wird geprueft"));

            var pages = TryExtractEmbeddedText(job.FilePath);
            if (pages.Count == 0)
            {
                pages = CreateEmptyPagesFromRenderer(job.FilePath);
            }

            var usedOcr = false;
            var pagesNeedingOcr = pages.Where(p => p.NeedsOcr).Select(p => p.Number).ToHashSet();
            if (job.UseOcrFallback && pagesNeedingOcr.Count > 0)
            {
                if (!Directory.Exists(_tessDataPath))
                {
                    return ConversionResult.Failed(
                        job.FilePath,
                        "OCR-Sprachdaten fehlen. Bitte stelle sicher, dass der Ordner 'tessdata' im Programmverzeichnis vorhanden ist.");
                }

                progress?.Report(new ConversionProgress(job.FilePath, 30, "OCR wird vorbereitet", 0, pages.Count));
                var ocrTexts = RunOcr(job.FilePath, pagesNeedingOcr, job.OcrLanguages, progress, cancellationToken);

                for (var i = 0; i < pages.Count; i++)
                {
                    if (ocrTexts.TryGetValue(pages[i].Number, out var ocrText) && !string.IsNullOrWhiteSpace(ocrText))
                    {
                        pages[i] = pages[i] with { Text = NormalizeText(ocrText), Source = PageTextSource.Ocr };
                        usedOcr = true;
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(new ConversionProgress(job.FilePath, 92, "Ergebnis wird gespeichert", pages.Count, pages.Count));

            var outputPath = BuildOutputPath(job);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            var text = BuildTextOutput(job.FilePath, pages);
            File.WriteAllText(outputPath, text, Encoding.UTF8);

            progress?.Report(new ConversionProgress(job.FilePath, 100, "Fertig", pages.Count, pages.Count));

            return new ConversionResult(
                job.FilePath,
                true,
                text,
                outputPath,
                usedOcr ? "PDF erfolgreich mit OCR ausgelesen." : "PDF erfolgreich ausgelesen.",
                pages.Count,
                usedOcr);
        }
        catch (OperationCanceledException)
        {
            return ConversionResult.Failed(job.FilePath, "Die Umwandlung wurde abgebrochen.");
        }
        catch (Exception ex)
        {
            return ConversionResult.Failed(job.FilePath, CreateFriendlyError(ex));
        }
    }

    private static List<PageText> TryExtractEmbeddedText(string filePath)
    {
        var pages = new List<PageText>();

        try
        {
            using var document = PdfDocument.Open(filePath);
            foreach (var page in document.GetPages())
            {
                var text = NormalizeText(page.Text ?? string.Empty);
                pages.Add(new PageText(
                    page.Number,
                    text,
                    HasUsefulText(text) ? PageTextSource.Embedded : PageTextSource.NeedsOcr));
            }
        }
        catch
        {
            pages.Clear();
        }

        return pages;
    }

    private static List<PageText> CreateEmptyPagesFromRenderer(string filePath)
    {
        using var docReader = DocLib.Instance.GetDocReader(filePath, new PageDimensions(RenderDpi));
        return Enumerable.Range(1, docReader.GetPageCount())
            .Select(page => new PageText(page, string.Empty, PageTextSource.NeedsOcr))
            .ToList();
    }

    private Dictionary<int, string> RunOcr(
        string filePath,
        ISet<int> oneBasedPages,
        string languages,
        IProgress<ConversionProgress>? progress,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, string>();
        using var engine = new TesseractEngine(_tessDataPath, languages, EngineMode.Default);
        using var docReader = DocLib.Instance.GetDocReader(filePath, new PageDimensions(RenderDpi));

        var totalPages = docReader.GetPageCount();
        for (var zeroBasedPage = 0; zeroBasedPage < totalPages; zeroBasedPage++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var oneBasedPage = zeroBasedPage + 1;
            if (!oneBasedPages.Contains(oneBasedPage))
            {
                continue;
            }

            var percent = 30 + (int)Math.Round((oneBasedPage / (double)Math.Max(1, totalPages)) * 60);
            progress?.Report(new ConversionProgress(filePath, percent, "OCR liest Seite", oneBasedPage, totalPages));

            using var pageReader = docReader.GetPageReader(zeroBasedPage);
            var bmpBytes = RenderPageToBmp(pageReader.GetImage(), pageReader.GetPageWidth(), pageReader.GetPageHeight());
            using var pix = Pix.LoadFromMemory(bmpBytes);
            using var page = engine.Process(pix);
            result[oneBasedPage] = page.GetText();
        }

        return result;
    }

    private static byte[] RenderPageToBmp(byte[] bgraBytes, int width, int height)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, Encoding.ASCII);

        const int fileHeaderSize = 14;
        const int dibHeaderSize = 40;
        const short planes = 1;
        const short bitsPerPixel = 32;
        var pixelDataOffset = fileHeaderSize + dibHeaderSize;
        var fileSize = pixelDataOffset + bgraBytes.Length;

        writer.Write((byte)'B');
        writer.Write((byte)'M');
        writer.Write(fileSize);
        writer.Write((short)0);
        writer.Write((short)0);
        writer.Write(pixelDataOffset);

        writer.Write(dibHeaderSize);
        writer.Write(width);
        writer.Write(-height);
        writer.Write(planes);
        writer.Write(bitsPerPixel);
        writer.Write(0);
        writer.Write(bgraBytes.Length);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(0);
        writer.Write(bgraBytes);

        return stream.ToArray();
    }

    private static string BuildOutputPath(ConversionJob job)
    {
        var safeName = Path.GetFileNameWithoutExtension(job.FilePath);
        return Path.Combine(job.OutputDirectory, $"{safeName}.txt");
    }

    private static string BuildTextOutput(string filePath, IReadOnlyList<PageText> pages)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Bytewerk PDF Text Pro 1.1.2");
        builder.AppendLine($"Quelle: {Path.GetFileName(filePath)}");
        builder.AppendLine($"Erstellt: {DateTime.Now:dd.MM.yyyy HH:mm}");
        builder.AppendLine();

        foreach (var page in pages)
        {
            builder.AppendLine($"--- Seite {page.Number} ({(page.Source == PageTextSource.Ocr ? "OCR" : "Text")}) ---");
            builder.AppendLine(string.IsNullOrWhiteSpace(page.Text) ? "[Kein Text erkannt]" : page.Text.Trim());
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string NormalizeText(string text)
    {
        return text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Trim();
    }

    private static bool HasUsefulText(string text)
        => text.Count(char.IsLetterOrDigit) >= MinimumUsefulPageTextLength;

    private static string CreateFriendlyError(Exception ex)
    {
        var message = ex.ToString();
        if (message.Contains("password", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("encrypt", StringComparison.OrdinalIgnoreCase))
        {
            return "Die PDF ist passwortgeschuetzt oder verschluesselt.";
        }

        if (message.Contains("access", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("denied", StringComparison.OrdinalIgnoreCase) ||
            message.Contains("Zugriff", StringComparison.OrdinalIgnoreCase))
        {
            return "Der Ausgabeordner ist nicht beschreibbar.";
        }

        return "Die PDF konnte nicht ausgelesen werden. Bitte pruefe, ob die Datei beschaedigt ist.";
    }

    private sealed record PageText(int Number, string Text, PageTextSource Source)
    {
        public bool NeedsOcr => Source == PageTextSource.NeedsOcr;
    }

    private enum PageTextSource
    {
        Embedded,
        NeedsOcr,
        Ocr
    }
}
