# Bytewerk PDF Text Pro

Bytewerk PDF Text Pro is a premium Windows desktop application by Bytewerk Studio for converting PDF files into clean, readable text.

The app is designed for customers who need a simple, polished and reliable PDF-to-text workflow: drag in a PDF, let the app extract the text, and export the result as a `.txt` file.

## Product

- Product name: Bytewerk PDF Text Pro
- Version: 1.1.2
- Platform: Windows
- License model: 5 free PDF conversions per day or a 59.00 EUR lifetime license
- Brand: Bytewerk Studio

## Features

- Convert PDFs to text using drag and drop or file selection.
- Extract embedded text from normal PDF documents.
- Use OCR fallback for scanned or image-based PDF pages.
- Support German and English OCR language data.
- Save results as structured `.txt` files.
- Show conversion progress with clear steps such as text detection, page rendering, OCR and saving.
- Display readable error messages for damaged, locked, empty or unsupported PDFs.
- Track a local daily free quota of 5 successful conversions.
- Unlock unlimited conversions with an offline lifetime license key.
- Include only the public license verification key inside the app.
- Provide a white, minimal and premium Bytewerk Studio interface.
- Build a Windows installer with Inno Setup.

## License And Privacy

The app uses offline license verification. It does not need a server connection to check customer license keys.

Free users can convert 5 PDF files per local calendar day. Licensed users can convert an unlimited number of PDF files after activating a valid lifetime key.

The private seller key and the local license generator are intentionally excluded from this repository. They must stay private and must not be uploaded to a public repository.

## Build The App

Requirements:

- Windows
- .NET SDK 10.0 or newer
- Inno Setup, only required for creating the installer

Publish the self-contained Windows app:

```powershell
.\scripts\Publish-Windows.ps1
```

The published app is created in:

```text
publish\win-x64
```

Build the installer:

```powershell
.\scripts\Publish-Windows.ps1 -BuildInstaller
```

The installer is created in:

```text
installer\output
```

## Test

Run the test suite:

```powershell
dotnet test BytewerkPdfTextPro.slnx
```

## Repository Safety

The repository is configured to exclude private or generated files, including:

- published app builds
- installer output
- private seller keys
- the local license generator tool
- private license generation scripts

This keeps the public application source separate from the private seller tooling.
