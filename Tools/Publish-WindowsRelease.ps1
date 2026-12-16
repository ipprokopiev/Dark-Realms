[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^v[0-9]+\.[0-9]+\.[0-9]+(?:-[0-9A-Za-z]+(?:[.-][0-9A-Za-z]+)*)?$')]
    [string]$Version,

    [string]$UnityPath,
    [switch]$PackageOnly
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$repo = 'ipprokopiev/Dark-Realms'
$assetName = 'Dark-Realms-Windows.zip'
$downloadUrl = "https://github.com/$repo/releases/latest/download/$assetName"

function Invoke-Checked {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Program exited with code $LASTEXITCODE."
    }
}

Push-Location $root
try {
    $changes = Invoke-Checked git @('status', '--porcelain', '--untracked-files=all', '--',
        'Assets', 'Packages', 'ProjectSettings', 'Tools', '.gitignore', ':(exclude)ProjectSettings/UIToolkitProjectSettings.asset')
    if ($changes) {
        throw 'Commit the Unity project changes before packaging a release.'
    }
    $commit = Invoke-Checked git @('rev-parse', 'HEAD')
    if (!$UnityPath) {
        $editorVersion = (Get-Content 'ProjectSettings/ProjectVersion.txt' -TotalCount 1).Split(':', 2)[1].Trim()
        $UnityPath = Join-Path $env:ProgramFiles "Unity/Hub/Editor/$editorVersion/Editor/Unity.exe"
    }
    if (!(Test-Path -LiteralPath $UnityPath -PathType Leaf)) {
        throw "Unity was not found at $UnityPath. Set -UnityPath to the installed editor."
    }

    $releaseFolder = Join-Path $root "Builds/Releases/$Version"
    $sourceMarker = Join-Path $releaseFolder 'source-commit.txt'
    $archive = Join-Path $releaseFolder $assetName
    New-Item -ItemType Directory -Force -Path $releaseFolder | Out-Null
    if ((Test-Path -LiteralPath $archive) -and (!(Test-Path -LiteralPath $sourceMarker) -or
            ((Get-Content -LiteralPath $sourceMarker -Raw).Trim() -ne $commit))) {
        throw "A package for $Version already exists for a different source revision. Choose a new version."
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    if (!(Test-Path -LiteralPath $archive)) {
        $buildFolder = Join-Path $releaseFolder ("Player-" + [Guid]::NewGuid().ToString('N'))
        $log = Join-Path $releaseFolder 'unity-build.log'
        $previousOutput = $env:DARK_REALMS_WINDOWS_OUTPUT
        $env:DARK_REALMS_WINDOWS_OUTPUT = $buildFolder
        try {
            $unity = Start-Process -FilePath $UnityPath -ArgumentList "-batchmode -nographics -quit -projectPath `"$root`" -executeMethod DarkRealms.Editor.RavenwatchSceneBuilder.BuildWindows -logFile `"$log`"" -WindowStyle Hidden -PassThru -Wait
            if ($unity.ExitCode -ne 0 -or !(Test-Path -LiteralPath (Join-Path $buildFolder 'Dark Realms.exe'))) {
                throw "Unity failed to build the Windows player. See $log"
            }
        } finally {
            $env:DARK_REALMS_WINDOWS_OUTPUT = $previousOutput
        }

        & "$PSScriptRoot/Build-WindowsUpdater.ps1" -Output $buildFolder -Version $Version
        $temporaryZip = Join-Path $releaseFolder ("package-" + [Guid]::NewGuid().ToString('N') + '.tmp')
        $zip = [IO.Compression.ZipFile]::Open($temporaryZip, [IO.Compression.ZipArchiveMode]::Create)
        try {
            Get-ChildItem -LiteralPath $buildFolder -File -Recurse | ForEach-Object {
                $relative = $_.FullName.Substring($buildFolder.Length + 1).Replace('\', '/')
                if ($relative -notlike 'Dark Realms_BackUpThisFolder*' -and
                    $relative -notlike 'Dark Realms_BurstDebugInformation*' -and
                    $relative -ne 'DarkRealms.balance.json') {
                    [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName,
                        "Dark Realms/$relative", [IO.Compression.CompressionLevel]::Optimal) | Out-Null
                }
            }
        } finally {
            $zip.Dispose()
        }
        Set-Content -LiteralPath $sourceMarker -Value $commit -Encoding ascii
        Move-Item -LiteralPath $temporaryZip -Destination $archive
    }

    $zip = [IO.Compression.ZipFile]::OpenRead($archive)
    try {
        foreach ($required in @('Dark Realms.exe', 'UnityPlayer.dll', 'Dark Realms_Data/level0', 'DarkRealms.Update.exe', 'release-version.txt')) {
            if (!$zip.GetEntry("Dark Realms/$required")) {
                throw "The Windows package is incomplete. Missing $required."
            }
        }
    } finally {
        $zip.Dispose()
    }
    if ((Invoke-Checked git @('rev-parse', 'HEAD')) -ne $commit) {
        throw 'HEAD changed while the release was building.'
    }
    if ($PackageOnly) {
        Write-Output $archive
        return
    }

    Invoke-Checked git @('push', 'origin', 'HEAD')
    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    $list = Invoke-Checked gh @('api', '--paginate', "repos/$repo/releases",
        '--jq', ".[] | select(.tag_name == `"$Version`") | {draft, target: .target_commitish, assets}")
    $release = if ($list) { $list | ConvertFrom-Json }
    if ($release -and !$release.draft) {
        if ($release.assets | Where-Object { $_.name -eq $assetName -and $_.digest -eq "sha256:$hash" }) {
            Write-Output "https://github.com/$repo/releases/tag/$Version"
            return
        }
        throw "$Version is already public with a different package. Choose a new version."
    }
    if (!$release) {
        $flags = @('release', 'create', $Version, $archive, '--repo', $repo, '--target', $commit, '--draft',
            '--title', "Dark Realms $Version", '--notes',
            'Download Dark-Realms-Windows.zip, extract the full archive and run Dark Realms.exe.')
        Invoke-Checked gh $flags | Out-Null
    } else {
        if ($release.target -ne $commit) {
            throw "$Version already has a draft for a different source revision."
        }
        $existing = $release.assets | Where-Object name -eq $assetName
        if (!$existing -or $existing.digest -ne "sha256:$hash") {
            Invoke-Checked gh @('release', 'upload', $Version, $archive, '--repo', $repo, '--clobber')
        }
    }
    $uploaded = Invoke-Checked gh @('release', 'view', $Version, '--repo', $repo, '--json', 'assets') | ConvertFrom-Json
    if (!($uploaded.assets | Where-Object { $_.name -eq $assetName -and $_.digest -eq "sha256:$hash" })) {
        throw "The uploaded package could not be verified. $Version is still a draft."
    }
    # Keep preview labels in the tag. GitHub excludes prereleases from /latest.
    Invoke-Checked gh @('release', 'edit', $Version, '--repo', $repo, '--draft=false', '--prerelease=false', '--latest')
    $latest = Invoke-Checked gh @('api', "repos/$repo/releases/latest", '--jq', '.tag_name')
    if ($latest -ne $Version) {
        throw "Published $Version, but the download link points to $latest."
    }
    Write-Output $downloadUrl
} finally {
    Pop-Location
}
