namespace BytewerkPdfTextPro.Core.Models;

public enum LicenseStatus
{
    Free,
    Licensed,
    Invalid
}

public sealed record LicenseInfo(
    LicenseStatus Status,
    string DisplayName,
    string? CustomerEmail,
    string? LicenseId,
    DateTimeOffset? IssuedAt,
    DateTimeOffset? ExpiresAt)
{
    public static LicenseInfo Free { get; } = new(
        LicenseStatus.Free,
        "Kostenlos",
        null,
        null,
        null,
        null);

    public static LicenseInfo Invalid { get; } = new(
        LicenseStatus.Invalid,
        "Lizenz ungueltig",
        null,
        null,
        null,
        null);
}

