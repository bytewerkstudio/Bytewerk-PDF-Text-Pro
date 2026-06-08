using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BytewerkPdfTextPro.Core.Models;

namespace BytewerkPdfTextPro.Core.Licensing;

public static class LicenseCryptography
{
    public const string ProductCode = "BYTEWERK-PDF-TEXT-PRO";
    public const string LifetimePlan = "LIFETIME";
    public const string KeyPrefix = "BWPTP";

    private const string PublicKeyBase64 =
        "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEKpcGw9jkIkxKuTucqpIYo9A7gvSYNKI7a+qqsH2bsqBCdQe2lLS67WaSvYGR0vrDUxEsrqOT7h3AIF57eNtfgg==";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public static string CreateLicenseKey(LicensePayload payload, string privateKeyBase64)
    {
        var payloadJson = JsonSerializer.Serialize(payload, JsonOptions);
        var payloadBytes = Encoding.UTF8.GetBytes(payloadJson);

        using var ecdsa = ECDsa.Create();
        ecdsa.ImportPkcs8PrivateKey(Convert.FromBase64String(privateKeyBase64), out _);
        var signature = ecdsa.SignData(payloadBytes, HashAlgorithmName.SHA256);

        return $"{KeyPrefix}-{Base64Url.Encode(payloadBytes)}.{Base64Url.Encode(signature)}";
    }

    public static LicensePayload? VerifyLicenseKey(string rawKey)
        => VerifyLicenseKey(rawKey, PublicKeyBase64);

    public static LicensePayload? VerifyLicenseKey(string rawKey, string publicKeyBase64)
    {
        var normalized = Normalize(rawKey);
        if (!normalized.StartsWith($"{KeyPrefix}-", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var keyBody = normalized[(KeyPrefix.Length + 1)..];
        var parts = keyBody.Split('.');
        if (parts.Length != 2)
        {
            return null;
        }

        try
        {
            var payloadBytes = Base64Url.DecodeBytes(parts[0]);
            var signature = Base64Url.DecodeBytes(parts[1]);

            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(Convert.FromBase64String(publicKeyBase64), out _);

            if (!ecdsa.VerifyData(payloadBytes, signature, HashAlgorithmName.SHA256))
            {
                return null;
            }

            var payload = JsonSerializer.Deserialize<LicensePayload>(payloadBytes, JsonOptions);
            if (payload is null ||
                payload.Product != ProductCode ||
                payload.Plan != LifetimePlan ||
                (payload.ExpiresAt is not null && payload.ExpiresAt <= DateTimeOffset.UtcNow))
            {
                return null;
            }

            return payload;
        }
        catch
        {
            return null;
        }
    }

    public static string Normalize(string key)
        => new(key.Where(c => !char.IsWhiteSpace(c)).ToArray());
}

