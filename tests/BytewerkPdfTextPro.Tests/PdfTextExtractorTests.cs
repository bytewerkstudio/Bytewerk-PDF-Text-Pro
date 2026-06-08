using System.Text;
using BytewerkPdfTextPro.Core.Models;
using BytewerkPdfTextPro.Core.Services;

namespace BytewerkPdfTextPro.Tests;

public sealed class PdfTextExtractorTests
{
    [Fact]
    public async Task TextPdfIsExtractedAndSaved()
    {
        var directory = CreateTempDirectory();
        var pdfPath = Path.Combine(directory, "sample.pdf");
        var outputDirectory = Path.Combine(directory, "out");
        WriteSimplePdf(pdfPath, "Hallo Bytewerk Studio PDF Text Pro Testdokument");

        var extractor = new PdfTextExtractor();
        var result = await extractor.ConvertAsync(new ConversionJob(pdfPath, outputDirectory, UseOcrFallback: false));

        Assert.True(result.Success, result.Message);
        Assert.Contains("Hallo Bytewerk Studio", result.Text);
        Assert.NotNull(result.OutputPath);
        Assert.True(File.Exists(result.OutputPath));
    }

    [Fact]
    public async Task MissingPdfReturnsFriendlyFailure()
    {
        var extractor = new PdfTextExtractor();
        var result = await extractor.ConvertAsync(new ConversionJob("missing.pdf", CreateTempDirectory()));

        Assert.False(result.Success);
        Assert.Contains("nicht gefunden", result.Message);
    }

    private static void WriteSimplePdf(string path, string text)
    {
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            $"<< /Length {Encoding.ASCII.GetByteCount($"BT /F1 20 Tf 72 720 Td ({text}) Tj ET")} >>\nstream\nBT /F1 20 Tf 72 720 Td ({text}) Tj ET\nendstream"
        };

        var builder = new StringBuilder();
        var offsets = new List<int>();
        builder.Append("%PDF-1.4\n");
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(builder.ToString()));
            builder.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
        }

        var xrefOffset = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append("xref\n0 6\n");
        builder.Append("0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            builder.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }

        builder.Append("trailer\n<< /Root 1 0 R /Size 6 >>\n");
        builder.Append("startxref\n").Append(xrefOffset).Append("\n%%EOF");

        File.WriteAllBytes(path, Encoding.ASCII.GetBytes(builder.ToString()));
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "bytewerk-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
