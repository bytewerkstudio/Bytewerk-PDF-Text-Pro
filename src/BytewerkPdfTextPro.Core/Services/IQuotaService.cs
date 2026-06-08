using BytewerkPdfTextPro.Core.Models;

namespace BytewerkPdfTextPro.Core.Services;

public interface IQuotaService
{
    QuotaState GetToday();
    bool CanConvert(LicenseInfo license);
    QuotaState RegisterSuccessfulConversion(LicenseInfo license);
}

