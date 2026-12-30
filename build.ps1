$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'dist'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$version = (Get-Content (Join-Path $root 'VERSION') -Raw).Trim()
New-Item -ItemType Directory -Force $out | Out-Null

$resources = Join-Path $out 'ClaudeMeter.g.resources'
$writer = New-Object System.Resources.ResourceWriter $resources
foreach ($font in Get-ChildItem (Join-Path $root 'fonts\*.ttf')) {
    $stream = New-Object System.IO.MemoryStream (, [System.IO.File]::ReadAllBytes($font.FullName))
    $writer.AddResource('fonts/' + $font.Name.ToLowerInvariant(), [System.IO.Stream]$stream)
}
$writer.Close()

$details = Join-Path $out 'Details.cs'
@"
using System.Reflection;
using System.Runtime.Versioning;
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyTitle("Claude Meter")]
[assembly: AssemblyProduct("Claude Meter")]
[assembly: AssemblyDescription("Shows how much of your Claude plan you have used")]
[assembly: AssemblyVersion("$version.0")]
[assembly: AssemblyFileVersion("$version.0")]
"@ | Set-Content $details -Encoding UTF8

$sources = (Get-ChildItem (Join-Path $root 'src\*.cs')).FullName + $details
$references = 'WPF\PresentationCore.dll', 'WPF\PresentationFramework.dll', 'WPF\WindowsBase.dll', 'WPF\UIAutomationTypes.dll', 'WPF\UIAutomationProvider.dll',
    'System.Xaml.dll', 'System.Web.Extensions.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Core.dll', 'System.dll'
$arguments = @('/nologo', '/noconfig', '/target:winexe', '/platform:anycpu', '/optimize+', '/warnaserror+', '/nowarn:1607',
    "/out:$(Join-Path $out 'ClaudeMeter.exe')", "/win32icon:$(Join-Path $root 'app.ico')", "/win32manifest:$(Join-Path $root 'app.manifest')",
    "/resource:$resources,ClaudeMeter.g.resources")
$arguments += $references | ForEach-Object { "/reference:$(Join-Path $framework $_)" }
& (Join-Path $framework 'csc.exe') $arguments $sources | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

Remove-Item $resources, $details
Get-Item (Join-Path $out 'ClaudeMeter.exe') | Select-Object Name, Length
