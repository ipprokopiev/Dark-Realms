# Exercise the compiled updater against a disposable installation.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$testRoot = Join-Path $env:TEMP ("DarkRealms-Test-" + [guid]::NewGuid().ToString('N'))
$game = Join-Path $testRoot 'Game'
$package = Join-Path $testRoot 'Package'
$files = Join-Path $package 'Dark Realms'
$archive = Join-Path $testRoot 'update.zip'
$version = 'v9.1.0-preview'
New-Item -ItemType Directory -Path $game, "$files\Dark Realms_Data" | Out-Null
try {
    & "$PSScriptRoot\Build-WindowsUpdater.ps1" -Output $testRoot -Version $version
    $binary = [IO.File]::ReadAllBytes("$testRoot\DarkRealms.Update.exe")
    $installer = [Reflection.Assembly]::Load($binary).GetType('WindowsUpdater').GetMethod('Install', [Reflection.BindingFlags]'Static,NonPublic')
    foreach ($file in @('Dark Realms.exe','UnityPlayer.dll','DarkRealms.Update.exe','release-version.txt','DarkRealms.balance.json','ravenwatch.json')) {
        [IO.File]::WriteAllText("$game\$file", 'original')
        [IO.File]::WriteAllText("$files\$file", $version)
    }
    [IO.File]::WriteAllText("$files\Dark Realms_Data\level0", 'new')
    [IO.Compression.ZipFile]::CreateFromDirectory($package, $archive)
    $hash = (Get-FileHash $archive).Hash.ToLowerInvariant()
    function Assert-InstallRejected([string]$checksum, [string]$tag) {
        try { $installer.Invoke($null, [string[]]@($game, $archive, $tag, $checksum)) }
        catch [System.Management.Automation.MethodInvocationException] { return }
        throw 'Invalid installation succeeded'
    }
    Assert-InstallRejected 'bad' $version
    Assert-InstallRejected $hash 'v9.2.0'
    $lock = [IO.File]::Open("$game\UnityPlayer.dll", 'Open','Read','None')
    try { Assert-InstallRejected $hash $version } finally { $lock.Dispose() }
    foreach ($file in Get-ChildItem $game -File) {
        if ([IO.File]::ReadAllText($file.FullName) -ne 'original') { throw 'Rollback failed' }
    }
    $installer.Invoke($null, [string[]]@($game, $archive, $version, $hash))
    foreach ($file in @('Dark Realms.exe','UnityPlayer.dll','DarkRealms.Update.exe','release-version.txt')) {
        if ([IO.File]::ReadAllText("$game\$file") -ne $version) { throw "Failed to update $file" }
    }
    foreach ($file in @('DarkRealms.balance.json','ravenwatch.json')) {
        if ([IO.File]::ReadAllText("$game\$file") -ne 'original') { throw "Changed $file" }
    }
    # Also run the real Windows process with a tiny stand-in for the restarted player.
    $stub = Join-Path $testRoot 'Player.cs'
    Set-Content $stub 'class Player { static void Main() { System.IO.File.WriteAllText("started.txt", "OK"); } }'
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe "/out:$files\Dark Realms.exe" $stub
    if ($LASTEXITCODE -ne 0) { throw 'Test player compilation failed' }
    $download = Join-Path $testRoot 'Dark-Realms-Windows.zip'
    [IO.Compression.ZipFile]::CreateFromDirectory($package, $download)
    $digest = (Get-FileHash $download).Hash.ToLowerInvariant()
    $process = Start-Process "$testRoot\DarkRealms.Update.exe" -WorkingDirectory $game -ArgumentList "2147483647 $version $digest" -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(15000) -or $process.ExitCode -ne 0) { throw 'Update process failed' }
    for ($i = 0; $i -lt 50 -and !(Test-Path "$game\started.txt"); $i++) { Start-Sleep -Milliseconds 100 }
    if (!(Test-Path "$game\started.txt")) { throw 'Game did not restart' }
    'PASS: checksum, version, rollback, install, settings, progress and restart'
} finally {
    if ((Resolve-Path $testRoot).Path -eq $testRoot -and (Split-Path $testRoot) -eq $env:TEMP) {
        Remove-Item -LiteralPath $testRoot -Recurse -Force
    }
}
