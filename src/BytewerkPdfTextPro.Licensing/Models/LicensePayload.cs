namespace BytewerkPdfTextPro.Core.Models;

public sealed record LicensePayload(
    string Product,
    string Plan,
    string CustomerName,
    string CustomerEmail,
    string LicenseId,
    DateTimeOffset IssuedAt,
    DateTimeOffset? ExpiresAt,
    string Version);

