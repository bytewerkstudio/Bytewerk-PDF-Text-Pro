using BytewerkPdfTextPro.Core.Licensing;
using BytewerkPdfTextPro.Core.Models;
using BytewerkPdfTextPro.Core.Services;
using BytewerkPdfTextPro.Core.Storage;

namespace BytewerkPdfTextPro.Tests;

public sealed class LicenseTests
{
    private const string PrivateKey =
        "MIGHAgEAMBMGByqGSM49AgEGCCqGSM49AwEHBG0wawIBAQQghxFdG2kQuh/b02NXms1hB4yzNRFoWesZTAAJ52qvMe2hRANCAAQqlwbD2OQiTEq5O5yqkhij0DuC9Jg0ojtr6qqwfZuyoEJ1B7aUtLrtZpK9gZHS+sNTESyuo5PuHcAgXnt421+C";

    [Fact]
    public void ValidLifetimeKeyActivatesLicense()
    {
        var tempDirectory = CreateTempDirectory();
        var service = new LicenseService(new AppPaths(tempDirectory));
        var key = CreateLicenseKey();

        var license = service.Activate(key);
        var stored = service.GetCurrentLicense();

        Assert.Equal(LicenseStatus.Licensed, license.Status);
        Assert.Equal(LicenseStatus.Licensed, stored.Status);
        Assert.Equal("max@example.com", stored.CustomerEmail);
    }

    [Fact]
    public void TamperedLicenseKeyIsRejected()
    {
        var key = CreateLicenseKey();
        var tampered = key.Replace('A', 'B');

        var payload = LicenseCryptography.VerifyLicenseKey(tampered);

        Assert.Null(payload);
    }

    private static string CreateLicenseKey()
    {
        var payload = new LicensePayload(
            LicenseCryptography.ProductCode,
            LicenseCryptography.LifetimePlan,
            "Max Mustermann",
            "max@example.com",
            "BW-TEST-0001",
            DateTimeOffset.UtcNow,
            null,
            "1");

        return LicenseCryptography.CreateLicenseKey(payload, PrivateKey);
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "bytewerk-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}

