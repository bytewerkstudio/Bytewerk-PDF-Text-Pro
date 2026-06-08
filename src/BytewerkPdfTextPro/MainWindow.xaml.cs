using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using BytewerkPdfTextPro.Core.Models;
using BytewerkPdfTextPro.Core.Services;

namespace BytewerkPdfTextPro;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<ConversionItem> _jobs = [];
    private readonly IPdfTextExtractor _extractor = new PdfTextExtractor();
    private readonly ILicenseService _licenseService = new LicenseService();
    private readonly IQuotaService _quotaService = new QuotaService();

    private LicenseInfo _license = LicenseInfo.Free;
    private string _outputDirectory;
    private bool _isConverting;

    public MainWindow()
    {
        InitializeComponent();

        _outputDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Bytewerk PDF Text Pro");

        JobsList.ItemsSource = _jobs;
        OutputDirectoryText.Text = _outputDirectory;
        _license = _licenseService.GetCurrentLicense();
        UpdateStatusTexts();
    }

    private void SelectPdfButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "PDF-Dateien (*.pdf)|*.pdf",
            Multiselect = true,
            Title = "PDFs auswaehlen"
        };

        if (dialog.ShowDialog(this) == true)
        {
            AddFiles(dialog.FileNames);
        }
    }

    private void Window_DragEnter(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(System.Windows.DataFormats.FileDrop)
            ? System.Windows.DragDropEffects.Copy
            : System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_Drop(object sender, System.Windows.DragEventArgs e)
    {
        if (e.Data.GetData(System.Windows.DataFormats.FileDrop) is string[] files)
        {
            AddFiles(files);
        }
    }

    private async void ConvertButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isConverting || _jobs.Count == 0)
        {
            return;
        }

        _isConverting = true;
        ConvertButton.IsEnabled = false;

        try
        {
            foreach (var item in _jobs.Where(j => !j.IsSuccess).ToList())
            {
                _license = _licenseService.GetCurrentLicense();
                if (!_quotaService.CanConvert(_license))
                {
                    ShowActivation("Dein heutiges Gratislimit ist erreicht. Mit der Lifetime-Lizenz kannst du unbegrenzt weiterarbeiten.");
                    break;
                }

                item.Progress = 0;
                item.Status = "Wartet auf Verarbeitung";
                item.ResultLabel = "Bereit";

                var progress = new Progress<ConversionProgress>(update =>
                {
                    item.Progress = update.Percent;
                    item.Status = update.TotalPages > 0
                        ? $"{update.Stage} {update.CurrentPage}/{update.TotalPages}"
                        : update.Stage;
                });

                var result = await _extractor.ConvertAsync(
                    new ConversionJob(item.FilePath, _outputDirectory),
                    progress);

                item.Progress = result.Success ? 100 : 0;
                item.Status = result.Message;
                item.ResultText = result.Text;
                item.OutputPath = result.OutputPath;
                item.IsSuccess = result.Success;
                item.ResultLabel = result.Success
                    ? (result.UsedOcr ? "Mit OCR" : "Text-PDF")
                    : "Fehler";

                if (result.Success)
                {
                    _quotaService.RegisterSuccessfulConversion(_license);
                    JobsList.SelectedItem = item;
                }
                else if (JobsList.SelectedItem is null)
                {
                    JobsList.SelectedItem = item;
                }

                UpdateStatusTexts();
                UpdateResultPane();
            }
        }
        finally
        {
            _isConverting = false;
            ConvertButton.IsEnabled = true;
            UpdateStatusTexts();
        }
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isConverting)
        {
            return;
        }

        _jobs.Clear();
        ResultTextBox.Text = string.Empty;
        ResultTitleText.Text = "Ergebnis";
        UpdateStatusTexts();
    }

    private void SelectOutputButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Ausgabeordner fuer Textdateien waehlen",
            SelectedPath = _outputDirectory,
            UseDescriptionForTitle = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            _outputDirectory = dialog.SelectedPath;
            OutputDirectoryText.Text = _outputDirectory;
        }
    }

    private void ActivateButton_Click(object sender, RoutedEventArgs e)
        => ShowActivation("Lifetime-Lizenz fuer 59,00 Euro aktivieren.");

    private void CloseActivationButton_Click(object sender, RoutedEventArgs e)
    {
        ActivationOverlay.Visibility = Visibility.Collapsed;
        ActivationMessageText.Text = string.Empty;
    }

    private void SaveLicenseButton_Click(object sender, RoutedEventArgs e)
    {
        var license = _licenseService.Activate(LicenseKeyTextBox.Text);
        if (license.Status != LicenseStatus.Licensed)
        {
            ActivationMessageText.Text = "Dieser Lizenzschluessel ist ungueltig. Bitte pruefe, ob er vollstaendig eingefuegt wurde.";
            return;
        }

        _license = license;
        LicenseKeyTextBox.Text = string.Empty;
        ActivationMessageText.Text = "Lizenz erfolgreich aktiviert.";
        ActivationOverlay.Visibility = Visibility.Collapsed;
        UpdateStatusTexts();
    }

    private void JobsList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        => UpdateResultPane();

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(ResultTextBox.Text))
        {
            System.Windows.Clipboard.SetText(ResultTextBox.Text);
        }
    }

    private void OpenOutputButton_Click(object sender, RoutedEventArgs e)
    {
        if (JobsList.SelectedItem is not ConversionItem item || string.IsNullOrWhiteSpace(item.OutputPath) || !File.Exists(item.OutputPath))
        {
            return;
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{item.OutputPath}\"",
            UseShellExecute = true
        });
    }

    private void AddFiles(IEnumerable<string> files)
    {
        var added = false;
        foreach (var file in files.Where(f => string.Equals(Path.GetExtension(f), ".pdf", StringComparison.OrdinalIgnoreCase)))
        {
            if (_jobs.Any(j => string.Equals(j.FilePath, file, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            _jobs.Add(new ConversionItem(file));
            added = true;
        }

        if (added && JobsList.SelectedItem is null)
        {
            JobsList.SelectedIndex = 0;
        }

        UpdateStatusTexts();
    }

    private void ShowActivation(string message)
    {
        ActivationMessageText.Text = message;
        ActivationOverlay.Visibility = Visibility.Visible;
        LicenseKeyTextBox.Focus();
    }

    private void UpdateStatusTexts()
    {
        _license = _licenseService.GetCurrentLicense();
        var quota = _quotaService.GetToday();

        LicenseStatusText.Text = _license.Status switch
        {
            LicenseStatus.Licensed => $"Lifetime aktiv: {_license.DisplayName}",
            LicenseStatus.Invalid => "Lizenz pruefen",
            _ => "Kostenlos"
        };

        QuotaText.Text = _license.Status == LicenseStatus.Licensed
            ? "Unbegrenzte PDF-Konvertierung"
            : $"{quota.Remaining} von {quota.Limit} Gratis-PDFs heute frei";

        JobSummaryText.Text = _jobs.Count switch
        {
            0 => "Noch keine PDF in der Liste",
            1 => "1 PDF bereit",
            _ => $"{_jobs.Count} PDFs bereit"
        };
    }

    private void UpdateResultPane()
    {
        if (JobsList.SelectedItem is not ConversionItem item)
        {
            ResultTitleText.Text = "Ergebnis";
            ResultTextBox.Text = string.Empty;
            return;
        }

        ResultTitleText.Text = item.FileName;
        ResultTextBox.Text = string.IsNullOrWhiteSpace(item.ResultText)
            ? "Nach der Umwandlung erscheint hier der erkannte Text."
            : item.ResultText;
    }
}

public sealed class ConversionItem : INotifyPropertyChanged
{
    private int _progress;
    private string _status = "Bereit";
    private string _resultLabel = "Noch offen";
    private string _resultText = string.Empty;
    private string? _outputPath;
    private bool _isSuccess;

    public ConversionItem(string filePath)
    {
        FilePath = filePath;
        FileName = Path.GetFileName(filePath);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string FilePath { get; }
    public string FileName { get; }

    public int Progress
    {
        get => _progress;
        set
        {
            _progress = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ProgressLabel));
        }
    }

    public string ProgressLabel => $"{Progress}%";

    public string Status
    {
        get => _status;
        set
        {
            _status = value;
            OnPropertyChanged();
        }
    }

    public string ResultLabel
    {
        get => _resultLabel;
        set
        {
            _resultLabel = value;
            OnPropertyChanged();
        }
    }

    public string ResultText
    {
        get => _resultText;
        set
        {
            _resultText = value;
            OnPropertyChanged();
        }
    }

    public string? OutputPath
    {
        get => _outputPath;
        set
        {
            _outputPath = value;
            OnPropertyChanged();
        }
    }

    public bool IsSuccess
    {
        get => _isSuccess;
        set
        {
            _isSuccess = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
