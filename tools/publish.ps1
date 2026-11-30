# Release build of Caffeine.
#   publish.ps1            -> .\dist (needs .NET 10) + Start Menu shortcut
#   publish.ps1 -Portable  -> .\artifacts\Caffeine-<version>-portable-win-x64.zip
#                             (self-contained, no .NET install needed)
param([switch]$Portable)
$ErrorActionPreference = 'Stop'
$root    = Split-Path $PSScriptRoot -Parent
$project = Join-Path $root 'src\Caffeine\Caffeine.csproj'
$version = ([xml](Get-Content $project)).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1

$extra = @()
if ($Portable) {
    $out = Join-Path $root 'artifacts\Caffeine'
    $selfContained = 'true'
    $extra = @('-p:PublishTrimmed=true') # bundles .NET; trimming roughly halves the size
} else {
    $out = Join-Path $root 'dist'
    $selfContained = 'false'
    # The running app locks its files.
    Get-Process Caffeine -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 500
}

if (Test-Path $out) { Remove-Item $out -Recurse -Force }
dotnet publish $project -c Release -r win-x64 -p:Platform=x64 --self-contained $selfContained -o $out -nologo @extra
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

# Unpackaged WinUI publish omits the app's own compiled XAML/resources; copy them.
$buildOut = Join-Path $root 'src\Caffeine\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64'
Get-ChildItem $buildOut -Recurse -Include 'Caffeine.pri', '*.xbf' | ForEach-Object {
    $dest = Join-Path $out $_.FullName.Substring($buildOut.Length + 1)
    New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
    Copy-Item $_.FullName $dest -Force
}

if ($Portable) {
    $zip = Join-Path $root "artifacts\Caffeine-$version-portable-win-x64.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path $out -DestinationPath $zip -CompressionLevel Optimal
    Write-Host "Portable: $zip"
    return
}

# Start Menu shortcut (per-user, no admin needed) -> indexed by Windows Search.
$exe = Join-Path $out 'Caffeine.exe'
$lnk = Join-Path ([Environment]::GetFolderPath('Programs')) 'Caffeine.lnk'
$shell = New-Object -ComObject WScript.Shell
$s = $shell.CreateShortcut($lnk)
$s.TargetPath       = $exe
$s.WorkingDirectory = $out
$s.IconLocation     = "$exe,0"
$s.Description      = 'Keep your PC awake'
$s.Save()

Write-Host "Published: $exe"
Write-Host "Shortcut:  $lnk"
