[CmdletBinding()]
param([switch] $BuildOnly,[switch] $Film)

$ErrorActionPreference = 'Stop'
$source = Split-Path -Parent $PSScriptRoot
$tests = [IO.Directory]::CreateDirectory((Join-Path $source 'bin\WindowTests')).FullName
$exe = Join-Path $tests 'Verify.exe'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (!(Test-Path -LiteralPath (Join-Path $framework 'csc.exe'))) {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$compiler = Join-Path $framework 'csc.exe'
# Use the product's own XAML and sources, but start Verify.Main instead of Program.Main.
# The child verifies its private desktop before WPF starts. No real credentials or API calls.
$options = @('/nologo', '/target:exe', '/main:Verify', '/platform:anycpu', '/langversion:5',
    '/codepage:65001', '/optimize+', '/warnaserror+', "/out:$exe",
    "/win32manifest:$source\QuickAI.manifest",
    "/resource:$source\MainView.xaml,QuickAI.MainView.xaml")
$libraries = @('System.dll', 'System.Core.dll', 'System.Xaml.dll', 'System.Drawing.dll',
    'System.Net.Http.dll', 'System.Security.dll', 'System.Web.Extensions.dll', 'System.Windows.Forms.dll',
    'WPF\WindowsBase.dll', 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll')
foreach ($library in $libraries) {
    $options += '/reference:' + (Join-Path $framework $library)
}
$files = @(Get-ChildItem -LiteralPath $source -File -Filter '*.cs' | Sort-Object -Property Name)
if (!$files.Count) { throw "No Knoki sources found under $source" }
foreach ($file in $files) { $options += $file.FullName }
$options += Join-Path $PSScriptRoot 'Verify.cs'
if ($Film) {
    $options += '/define:FILM'
    $options += Join-Path $PSScriptRoot 'Film.cs'
}
& $compiler @options
if ($LASTEXITCODE -ne 0) { throw "Window regression build failed ($LASTEXITCODE)" }
if ($BuildOnly) { Write-Output $exe; return }
& $exe
if ($LASTEXITCODE -ne 0) { throw "Knoki window regression failed ($LASTEXITCODE). See $tests\verify.log" }
