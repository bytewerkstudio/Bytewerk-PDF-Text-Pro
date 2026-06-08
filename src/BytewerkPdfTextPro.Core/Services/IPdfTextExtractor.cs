using BytewerkPdfTextPro.Core.Models;

namespace BytewerkPdfTextPro.Core.Services;

public interface IPdfTextExtractor
{
    Task<ConversionResult> ConvertAsync(
        ConversionJob job,
        IProgress<ConversionProgress>? progress = null,
        CancellationToken cancellationToken = default);
}

