using System.Text.Json;
using BytewerkPdfTextPro.Core.Licensing;
using BytewerkPdfTextPro.Core.Models;
using BytewerkPdfTextPro.Core.Storage;

namespace BytewerkPdfTextPro.Core.Services;

public sealed class LicenseService : ILicenseService
{
    private readonly AppPaths _paths;

    public LicenseService(AppPaths? paths = null)
    {
        _paths = paths ?? new AppPaths();
    }

    public LicenseInfo GetCurrentLicense()
    {
        if (!File.Exists(_paths.LicenseFile))
        {
            return LicenseInfo.Free;
        }

        try
        {
            var stored = JsonSerializer.Deserialize<StoredLicense>(File.ReadAllText(_paths.LicenseFile));
            if (stored?.Key is null)
            {
                return LicenseInfo.Free;
            }

            var payload = LicenseCryptography.VerifyLicenseKey(stored.Key);
            return payload is null ? LicenseInfo.Invalid : ToLicenseInfo(payload);
        }
        catch
        {
            return LicenseInfo.Invalid;
        }
    }

    public LicenseInfo Activate(string licenseKey)
    {
        var payload = LicenseCryptography.VerifyLicenseKey(licenseKey);
        if (payload is null)
        {
            return LicenseInfo.Invalid;
        }

        Directory.CreateDirectory(_paths.BaseDirectory);
        var stored = new StoredLicense(LicenseCryptography.Normalize(licenseKey), DateTimeOffset.UtcNow);
        File.WriteAllText(_paths.LicenseFile, JsonSerializer.Serialize(stored, new JsonSerializerOptions { WriteIndented = true }));

        return ToLicenseInfo(payload);
    }

    public void ClearLicense()
    {
        if (File.Exists(_paths.LicenseFile))
        {
            File.Delete(_paths.LicenseFile);
        }
    }

    private static LicenseInfo ToLicenseInfo(LicensePayload payload)
        => new(
            LicenseStatus.Licensed,
            string.IsNullOrWhiteSpace(payload.CustomerName) ? "Lifetime-Lizenz" : payload.CustomerName,
            payload.CustomerEmail,
            payload.LicenseId,
            payload.IssuedAt,
            payload.ExpiresAt);

    private sealed record StoredLicense(string Key, DateTimeOffset ActivatedAt);
}

