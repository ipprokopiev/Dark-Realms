param(
    [Parameter(Mandatory)][string]$Output,
    [Parameter(Mandatory)][string]$Version
)
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe = Join-Path $Output 'DarkRealms.Update.exe'
& $compiler /nologo /target:winexe /optimize+ /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:System.Windows.Forms.dll "/out:$exe" "$PSScriptRoot\WindowsUpdater.cs"
if ($LASTEXITCODE -ne 0) { throw 'Windows updater compilation failed.' }
Set-Content -LiteralPath (Join-Path $Output 'release-version.txt') -Value $Version -Encoding ascii
