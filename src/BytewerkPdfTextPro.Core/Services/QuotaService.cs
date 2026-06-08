using System.Text.Json;
using BytewerkPdfTextPro.Core.Models;
using BytewerkPdfTextPro.Core.Storage;

namespace BytewerkPdfTextPro.Core.Services;

public sealed class QuotaService : IQuotaService
{
    public const int FreeDailyLimit = 5;

    private readonly AppPaths _paths;
    private readonly Func<DateOnly> _todayProvider;

    public QuotaService(AppPaths? paths = null, Func<DateOnly>? todayProvider = null)
    {
        _paths = paths ?? new AppPaths();
        _todayProvider = todayProvider ?? (() => DateOnly.FromDateTime(DateTime.Now));
    }

    public QuotaState GetToday()
    {
        var today = _todayProvider();
        var stored = ReadStoredQuota();

        if (stored is null || stored.Date != today)
        {
            return new QuotaState(today, 0, FreeDailyLimit);
        }

        return new QuotaState(today, Math.Clamp(stored.Used, 0, FreeDailyLimit), FreeDailyLimit);
    }

    public bool CanConvert(LicenseInfo license)
        => license.Status == LicenseStatus.Licensed || GetToday().CanConvert;

    public QuotaState RegisterSuccessfulConversion(LicenseInfo license)
    {
        if (license.Status == LicenseStatus.Licensed)
        {
            return GetToday();
        }

        var current = GetToday();
        var updated = current with { Used = Math.Min(current.Limit, current.Used + 1) };
        Directory.CreateDirectory(_paths.BaseDirectory);
        File.WriteAllText(_paths.QuotaFile, JsonSerializer.Serialize(updated, new JsonSerializerOptions { WriteIndented = true }));
        return updated;
    }

    private QuotaState? ReadStoredQuota()
    {
        if (!File.Exists(_paths.QuotaFile))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<QuotaState>(File.ReadAllText(_paths.QuotaFile));
        }
        catch
        {
            return null;
        }
    }
}

