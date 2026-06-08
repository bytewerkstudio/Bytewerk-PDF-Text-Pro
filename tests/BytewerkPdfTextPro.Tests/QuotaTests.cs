using BytewerkPdfTextPro.Core.Models;
using BytewerkPdfTextPro.Core.Services;
using BytewerkPdfTextPro.Core.Storage;

namespace BytewerkPdfTextPro.Tests;

public sealed class QuotaTests
{
    [Fact]
    public void FreeUsersCanConvertFivePdfsPerDay()
    {
        var service = new QuotaService(new AppPaths(CreateTempDirectory()), () => new DateOnly(2026, 6, 8));

        for (var i = 0; i < 5; i++)
        {
            Assert.True(service.CanConvert(LicenseInfo.Free));
            service.RegisterSuccessfulConversion(LicenseInfo.Free);
        }

        var state = service.GetToday();

        Assert.Equal(0, state.Remaining);
        Assert.False(service.CanConvert(LicenseInfo.Free));
    }

    [Fact]
    public void LicensedUsersAreNotCountedAgainstFreeQuota()
    {
        var service = new QuotaService(new AppPaths(CreateTempDirectory()), () => new DateOnly(2026, 6, 8));
        var license = new LicenseInfo(LicenseStatus.Licensed, "Bytewerk Kunde", "kunde@example.com", "BW-1", DateTimeOffset.UtcNow, null);

        for (var i = 0; i < 20; i++)
        {
            Assert.True(service.CanConvert(license));
            service.RegisterSuccessfulConversion(license);
        }

        Assert.Equal(5, service.GetToday().Remaining);
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "bytewerk-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}

