using BytewerkPdfTextPro.Core.Models;

namespace BytewerkPdfTextPro.Core.Services;

public interface ILicenseService
{
    LicenseInfo GetCurrentLicense();
    LicenseInfo Activate(string licenseKey);
    void ClearLicense();
}

