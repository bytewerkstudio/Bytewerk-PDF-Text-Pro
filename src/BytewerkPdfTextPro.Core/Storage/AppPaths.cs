namespace BytewerkPdfTextPro.Core.Storage;

public sealed class AppPaths
{
    public AppPaths(string? baseDirectory = null)
    {
        BaseDirectory = baseDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Bytewerk Studio",
            "PDF Text Pro");

        Directory.CreateDirectory(BaseDirectory);
    }

    public string BaseDirectory { get; }
    public string LicenseFile => Path.Combine(BaseDirectory, "license.json");
    public string QuotaFile => Path.Combine(BaseDirectory, "quota.json");
}

