param(
    [switch]$BuildInstaller
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root "publish\win-x64"
$project = Join-Path $root "src\BytewerkPdfTextPro\BytewerkPdfTextPro.csproj"
$rootFullPath = [System.IO.Path]::GetFullPath($root)
$publishFullPath = [System.IO.Path]::GetFullPath($publishDir)

if ($publishFullPath.StartsWith($rootFullPath, [System.StringComparison]::OrdinalIgnoreCase) -and (Test-Path $publishFullPath)) {
    Remove-Item -LiteralPath $publishFullPath -Recurse -Force
}

dotnet publish $project `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:IncludeNativeLibrariesForSelfExtract=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -p:SatelliteResourceLanguages=de `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish ist fehlgeschlagen."
}

Get-ChildItem -Path $publishFullPath -Recurse -Filter *.pdb | Remove-Item -Force

$x86Path = [System.IO.Path]::GetFullPath((Join-Path $publishFullPath "x86"))
if ($x86Path.StartsWith($publishFullPath, [System.StringComparison]::OrdinalIgnoreCase) -and (Test-Path $x86Path)) {
    Remove-Item -LiteralPath $x86Path -Recurse -Force
}

Write-Host "Publish fertig: $publishDir"

if ($BuildInstaller) {
    $iscc = Get-Command iscc -ErrorAction SilentlyContinue
    $localIscc = Join-Path $root ".tools\Tools.InnoSetup.6.7.3\tools\ISCC.exe"
    $isccPath = if ($iscc) { $iscc.Source } elseif (Test-Path $localIscc) { $localIscc } else { $null }

    if (-not $isccPath) {
        Write-Warning "Inno Setup wurde nicht gefunden. Installiere Inno Setup und starte dieses Skript erneut mit -BuildInstaller."
        return
    }

    Push-Location (Join-Path $root "installer")
    try {
        & $isccPath "BytewerkPdfTextPro.iss"
        if ($LASTEXITCODE -ne 0) {
            throw "Inno Setup Compiler ist fehlgeschlagen."
        }
    }
    finally {
        Pop-Location
    }
}
