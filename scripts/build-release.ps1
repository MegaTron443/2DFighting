param(
    [string]$Version = "1.0.0",
    [string[]]$Runtimes = @("win-x64"),
    [string]$OutputDir = "dist",
    [switch]$EnableSteamworks
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$enableSteamFlag = if ($EnableSteamworks) { "true" } else { "false" }

$repoRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$outRoot = if ([System.IO.Path]::IsPathRooted($OutputDir)) { $OutputDir } else { [System.IO.Path]::Combine($repoRoot, $OutputDir) }
$stageBase = [System.IO.Path]::Combine($repoRoot, "obj", "release-stage")

$gameProj = [System.IO.Path]::Combine($repoRoot, "2DFighting", "2DFighting.csproj")
$studioProj = [System.IO.Path]::Combine($repoRoot, "2DFighting.Avalonia", "2DFighting.Avalonia.csproj")

New-Item -ItemType Directory -Force -Path $outRoot | Out-Null

foreach ($rid in $Runtimes) {
    $packageName = "2DFighting-v$Version-$rid"
    $stageRoot = [System.IO.Path]::Combine($stageBase, $packageName)
    $gameOut = [System.IO.Path]::Combine($stageRoot, "Game")
    $studioOut = [System.IO.Path]::Combine($stageRoot, "Studio")
    $zipPath = [System.IO.Path]::Combine($outRoot, "$packageName.zip")
    $shaPath = "$zipPath.sha256"

    if (Test-Path $stageRoot) { Remove-Item -Recurse -Force $stageRoot }
    if (Test-Path $zipPath) { Remove-Item -Force $zipPath }
    if (Test-Path $shaPath) { Remove-Item -Force $shaPath }

    Write-Host "=== Publishing $packageName (EnableSteamworks=$enableSteamFlag) ==="

    & dotnet publish $gameProj -c Release -r $rid --self-contained true -o $gameOut `
        -p:PublishSingleFile=false -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false `
        -p:Version=$Version -p:EnableSourceControlManagerQueries=false `
        -p:EnableSteamworks=$enableSteamFlag -p:IncludeTestRunner=false
    if ($LASTEXITCODE -ne 0) { throw "Failed publishing Game for $rid" }

    & dotnet publish $studioProj -c Release -r $rid --self-contained true -o $studioOut `
        -p:PublishSingleFile=false -p:PublishTrimmed=false -p:DebugType=none -p:DebugSymbols=false `
        -p:Version=$Version -p:EnableSourceControlManagerQueries=false `
        -p:EnableSteamworks=$enableSteamFlag
    if ($LASTEXITCODE -ne 0) { throw "Failed publishing Studio for $rid" }

    # Remove stray Studio executables and steam_appid.txt from Game/ if present
    foreach ($stray in @("2DFighting.Studio.exe", "2DFighting.Studio", "steam_appid.txt")) {
        $strayPath = [System.IO.Path]::Combine($gameOut, $stray)
        if (Test-Path $strayPath) { Remove-Item -Force $strayPath }
    }

    $modsDir = [System.IO.Path]::Combine($gameOut, "Mods")
    New-Item -ItemType Directory -Force -Path $modsDir | Out-Null
    $modsReadme = @"
Place unpacked mod folders or exported .zip mod archives in this directory.
2DFighting Character Studio (../Studio) also auto-saves custom fighters directly into Mods/<ModName>.
"@
    [System.IO.File]::WriteAllText([System.IO.Path]::Combine($modsDir, "README.txt"), $modsReadme, [System.Text.UTF8Encoding]::new($false))

    foreach ($doc in @("README.md", "LUA_API.md", "ForAgents.md", "THIRD-PARTY-NOTICES.txt")) {
        $docSrc = [System.IO.Path]::Combine($repoRoot, $doc)
        if (Test-Path $docSrc) {
            Copy-Item -Force $docSrc ([System.IO.Path]::Combine($stageRoot, $doc))
        }
    }

    [System.IO.Compression.ZipFile]::CreateFromDirectory(
        $stageRoot,
        $zipPath,
        [System.IO.Compression.CompressionLevel]::Optimal,
        $true
    )

    $isWindowsRid = $rid.StartsWith("win-", [System.StringComparison]::OrdinalIgnoreCase)
    $expectedGameExe = if ($isWindowsRid) { "$packageName/Game/2DFighting.exe" } else { "$packageName/Game/2DFighting" }
    $expectedStudioExe = if ($isWindowsRid) { "$packageName/Studio/2DFighting.Studio.exe" } else { "$packageName/Studio/2DFighting.Studio" }

    $zip = [System.IO.Compression.ZipFile]::OpenRead($zipPath)
    try {
        $entries = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::Ordinal)
        foreach ($entry in $zip.Entries) {
            $normalized = $entry.FullName.Replace('\', '/')
            [void]$entries.Add($normalized)

            $fileName = [System.IO.Path]::GetFileName($normalized)
            if ([string]::Equals($fileName, "steam_appid.txt", [System.StringComparison]::OrdinalIgnoreCase)) {
                throw "Release archive '$zipPath' contains forbidden file '$normalized'."
            }

            if ($normalized.StartsWith("$packageName/Game/", [System.StringComparison]::OrdinalIgnoreCase) -and
                $fileName.StartsWith("Avalonia", [System.StringComparison]::OrdinalIgnoreCase)) {
                throw "Release archive '$zipPath' contains unexpected Avalonia binary in Game/: '$normalized'."
            }

            if (-not $EnableSteamworks) {
                foreach ($steamBin in @("steam_api64.dll", "steam_api.dll", "libsteam_api.so", "libsteam_api.dylib", "Steamworks.NET.dll")) {
                    if ([string]::Equals($fileName, $steamBin, [System.StringComparison]::OrdinalIgnoreCase)) {
                        throw "Non-Steamworks release archive '$zipPath' must not contain '$normalized'."
                    }
                }
            }
        }

        foreach ($req in @($expectedGameExe, $expectedStudioExe, "$packageName/Game/config.json", "$packageName/Game/Mods/README.txt", "$packageName/THIRD-PARTY-NOTICES.txt")) {
            if (-not $entries.Contains($req)) {
                throw "Release archive '$zipPath' is missing required entry '$req'."
            }
        }
    }
    finally {
        $zip.Dispose()
    }

    $hash = (Get-FileHash -Path $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
    $zipFileName = [System.IO.Path]::GetFileName($zipPath)
    [System.IO.File]::WriteAllText($shaPath, "$hash  $zipFileName`n", [System.Text.UTF8Encoding]::new($false))

    $sizeMb = [Math]::Round((Get-Item $zipPath).Length / 1MB, 2)
    Write-Host "Created $zipPath ($sizeMb MB, SHA256=$hash)"
}
