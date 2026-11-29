# sync-assets.ps1 - Hybrid Google Drive Asset Sync (Heavy Sources / 3D / Video / Packages)
# In-game 2D runtime assets (.png, .jpg, .wav, .ogg, .ttf, etc.) are managed by Git LFS (10 GiB free tier).
# Heavy source/bundle files (.psd, .aseprite, .fbx, .blend, .mp4, .unitypackage, ExternalAssets/, etc.) are excluded from Git and synced here.

param (
    [switch]$Export,
    [switch]$Import,
    [switch]$Status,
    [string]$ArchivePath = "",
    [string]$SetDefaultArchive = "",
    [switch]$CleanBeforeImport = $false,
    [switch]$AllowMissingMeta = $false
)

$ErrorActionPreference = "Stop"

$LfsAssetExtensions = @(
    ".png", ".jpg", ".jpeg", ".tga", ".webp", ".gif", ".svg",
    ".wav", ".ogg", ".mp3", ".flac", ".m4a", ".aif", ".aiff",
    ".ttf", ".otf", ".fon", ".fnt"
)

$HeavyAssetExtensions = @(
    ".psd", ".psb", ".aseprite", ".ase", ".clip", ".ai", ".tif", ".tiff", ".bmp", ".exr", ".hdr",
    ".fbx", ".obj", ".blend", ".dae", ".3ds", ".max", ".glb", ".gltf",
    ".mp4", ".mov", ".webm", ".avi", ".mkv",
    ".zip", ".7z", ".tar", ".gz", ".rar", ".bytes", ".bin", ".unitypackage"
)

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$assetsDir = Join-Path $projectRoot "Assets"
$configPath = Join-Path $projectRoot ".asset-sync.local.json"

if (-not (Test-Path -LiteralPath $assetsDir)) {
    Write-Error "Assets directory not found: $assetsDir"
    exit 1
}

function Test-IgnoredSegment {
    param ([string]$Segment)
    return ($Segment.StartsWith('.') -or $Segment.EndsWith('~') -or $Segment -ieq 'desktop.ini' -or $Segment -ieq 'Thumbs.db')
}

function Get-FilteredAssetFiles {
    param (
        [string]$BaseAssetsDir,
        [ValidateSet("DriveOnly", "GitLfs")]
        [string]$Category
    )

    $results = @()
    $allFiles = Get-ChildItem -LiteralPath $BaseAssetsDir -Recurse -File -Force -ErrorAction SilentlyContinue
    foreach ($f in $allFiles) {
        if ($f.Extension -ieq ".meta") { continue }
        $rel = $f.FullName.Substring($BaseAssetsDir.Length).TrimStart('\', '/')
        $segments = $rel -split '[\\/]'
        $skip = $false
        foreach ($seg in $segments) {
            if (Test-IgnoredSegment -Segment $seg) {
                $skip = $true
                break
            }
        }
        if ($skip) { continue }

        $isInExternalAssets = ($segments.Count -gt 0 -and $segments[0] -ieq "ExternalAssets")
        $ext = $f.Extension.ToLowerInvariant()

        if ($Category -eq "DriveOnly") {
            if ($isInExternalAssets -or ($HeavyAssetExtensions -contains $ext)) {
                $results += $f
            }
        } else {
            if (-not $isInExternalAssets -and ($LfsAssetExtensions -contains $ext)) {
                $results += $f
            }
        }
    }
    return $results
}

function Get-LocalDefaultArchivePath {
    param ([string]$CfgPath)
    if (Test-Path -LiteralPath $CfgPath) {
        try {
            $cfg = Get-Content -LiteralPath $CfgPath -Raw | ConvertFrom-Json
            if ($null -ne $cfg -and -not [string]::IsNullOrWhiteSpace($cfg.defaultArchivePath)) {
                return [string]$cfg.defaultArchivePath
            }
        } catch {
            Write-Host "[WARN] Failed to parse ${CfgPath}: $($_.Exception.Message)" -ForegroundColor Yellow
        }
    }
    return ""
}

function Save-LocalDefaultArchivePath {
    param (
        [string]$CfgPath,
        [string]$PathValue
    )
    $obj = [PSCustomObject]@{
        defaultArchivePath = $PathValue
    }
    $json = $obj | ConvertTo-Json -Depth 2
    [System.IO.File]::WriteAllText($CfgPath, $json + "`n", [System.Text.UTF8Encoding]::new($false))
    Write-Host "[SAVED] Default archive path saved to .asset-sync.local.json -> $PathValue" -ForegroundColor Green
}

$actionCount = 0
if ($Export) { $actionCount++ }
if ($Import) { $actionCount++ }
if ($Status) { $actionCount++ }

if ($actionCount -gt 1) {
    Write-Error "Specify only one action among -Export, -Import, or -Status."
    exit 1
}

if (-not [string]::IsNullOrWhiteSpace($SetDefaultArchive)) {
    Save-LocalDefaultArchivePath -CfgPath $configPath -PathValue $SetDefaultArchive
    if ($actionCount -eq 0) {
        exit 0
    }
}

if ($actionCount -eq 0) {
    $Status = $true
}

$resolvedArchivePath = $ArchivePath
if ([string]::IsNullOrWhiteSpace($resolvedArchivePath)) {
    $resolvedArchivePath = Get-LocalDefaultArchivePath -CfgPath $configPath
}

if ($Status) {
    Write-Host "=== ArcherCraftor Hybrid Asset Sync Status ===" -ForegroundColor Cyan
    Write-Host "Project Root    : $projectRoot" -ForegroundColor DarkGray
    if ([string]::IsNullOrWhiteSpace($resolvedArchivePath)) {
        Write-Host "Default Archive : (not set - use -SetDefaultArchive <path>)" -ForegroundColor DarkGray
    } else {
        Write-Host "Default Archive : $resolvedArchivePath" -ForegroundColor DarkGray
    }

    $lfsFiles = Get-FilteredAssetFiles -BaseAssetsDir $assetsDir -Category "GitLfs"
    $lfsBytes = 0L
    $lfsMissingMeta = 0
    foreach ($lf in $lfsFiles) {
        $lfsBytes += $lf.Length
        if (-not (Test-Path -LiteralPath ($lf.FullName + ".meta"))) {
            $lfsMissingMeta++
        }
    }
    $lfsKB = [math]::Round($lfsBytes / 1KB, 2)
    $lfsMB = [math]::Round($lfsBytes / 1MB, 2)
    Write-Host "Git LFS Assets  : $($lfsFiles.Count) files ($lfsKB KB / $lfsMB MB) [In-game 2D runtime]" -ForegroundColor Cyan
    if ($lfsMissingMeta -gt 0) {
        Write-Host "[WARN] Missing .meta files for $lfsMissingMeta Git LFS assets. Open Unity Editor to generate them." -ForegroundColor Yellow
    }

    $driveFiles = Get-FilteredAssetFiles -BaseAssetsDir $assetsDir -Category "DriveOnly"
    $driveBytes = 0L
    $driveMissingMeta = 0
    foreach ($df in $driveFiles) {
        $driveBytes += $df.Length
        if (-not (Test-Path -LiteralPath ($df.FullName + ".meta"))) {
            $driveMissingMeta++
        }
    }

    $driveKB = [math]::Round($driveBytes / 1KB, 2)
    $driveMB = [math]::Round($driveBytes / 1MB, 2)
    Write-Host "Drive Assets    : $($driveFiles.Count) files ($driveKB KB / $driveMB MB) [Heavy sources/3D/video/packages]" -ForegroundColor Green
    if ($driveMissingMeta -gt 0) {
        Write-Host "[WARN] Missing .meta files for $driveMissingMeta Drive-only assets. Open Unity Editor to generate them." -ForegroundColor Yellow
    }

    foreach ($df in $driveFiles) {
        $relPath = $df.FullName.Substring($projectRoot.Length + 1)
        $hasMeta = Test-Path -LiteralPath ($df.FullName + ".meta")
        $metaTag = if ($hasMeta) { "meta:OK" } else { "meta:MISSING" }
        Write-Host "  - [Drive] $relPath ($($df.Length) B, $metaTag)" -ForegroundColor Gray
    }
    exit 0
}

if ([string]::IsNullOrWhiteSpace($resolvedArchivePath)) {
    Write-Error "ArchivePath is required. Pass -ArchivePath <zip_path> or configure one with -SetDefaultArchive <zip_path>."
    exit 1
}

if ($Export) {
    Write-Host "=== ArcherCraftor Heavy Asset Export (Google Drive) ===" -ForegroundColor Cyan
    Write-Host "Target Zip : $resolvedArchivePath" -ForegroundColor DarkGray

    $files = Get-FilteredAssetFiles -BaseAssetsDir $assetsDir -Category "DriveOnly"
    if ($files.Count -eq 0) {
        Write-Host "[INFO] No heavy Drive-only assets found under 'Assets/' (in-game 2D assets are managed by Git LFS)." -ForegroundColor Yellow
        exit 0
    }

    $missingMetaList = @()
    $totalBytes = 0L
    $manifestRelPaths = @()
    foreach ($f in $files) {
        $totalBytes += $f.Length
        $relPath = $f.FullName.Substring($projectRoot.Length + 1).Replace('\', '/')
        $manifestRelPaths += $relPath
        if (-not (Test-Path -LiteralPath ($f.FullName + ".meta"))) {
            $missingMetaList += $relPath
        }
    }

    if ($missingMetaList.Count -gt 0) {
        Write-Host "[MISSING META] $($missingMetaList.Count) Drive-only assets are missing .meta files:" -ForegroundColor Red
        foreach ($m in ($missingMetaList | Select-Object -First 10)) {
            Write-Host "  - $m" -ForegroundColor Yellow
        }
        if (-not $AllowMissingMeta) {
            Write-Error "Export aborted to protect Unity GUID integrity. Open Unity Editor to generate .meta files first (or pass -AllowMissingMeta to override)."
            exit 1
        }
        Write-Host "[WARN] Continuing export with -AllowMissingMeta; GUID references may break." -ForegroundColor Yellow
    }

    $exportParent = Split-Path -Path $resolvedArchivePath -Parent
    if (-not [string]::IsNullOrWhiteSpace($exportParent) -and -not (Test-Path -LiteralPath $exportParent)) {
        New-Item -ItemType Directory -Path $exportParent -Force | Out-Null
    }

    $stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("ArcherCraftor_AssetExport_" + [System.Guid]::NewGuid().ToString("N"))
    try {
        New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null

        foreach ($f in $files) {
            $relFromRoot = $f.FullName.Substring($projectRoot.Length + 1)
            $destFile = Join-Path $stagingDir $relFromRoot
            $destDir = Split-Path -Path $destFile -Parent
            if (-not (Test-Path -LiteralPath $destDir)) {
                New-Item -ItemType Directory -Path $destDir -Force | Out-Null
            }
            Copy-Item -LiteralPath $f.FullName -Destination $destFile -Force

            $metaSrc = $f.FullName + ".meta"
            if (Test-Path -LiteralPath $metaSrc) {
                Copy-Item -LiteralPath $metaSrc -Destination ($destFile + ".meta") -Force
            }
        }

        $manifestObj = [PSCustomObject]@{
            exportedAtUtc = (Get-Date).ToUniversalTime().ToString("o")
            fileCount     = $files.Count
            totalBytes    = $totalBytes
            files         = $manifestRelPaths
        }
        $manifestJson = $manifestObj | ConvertTo-Json -Depth 4
        $manifestPath = Join-Path $stagingDir "asset-sync-manifest.json"
        [System.IO.File]::WriteAllText($manifestPath, $manifestJson + "`n", [System.Text.UTF8Encoding]::new($false))

        if (Test-Path -LiteralPath $resolvedArchivePath) {
            Remove-Item -LiteralPath $resolvedArchivePath -Force
        }

        $stagingPattern = Join-Path $stagingDir "*"
        Compress-Archive -Path $stagingPattern -DestinationPath $resolvedArchivePath -CompressionLevel Optimal -Force

        $zipSizeKB = [math]::Round((Get-Item -LiteralPath $resolvedArchivePath).Length / 1KB, 2)
        Write-Host "[EXPORTED] $($files.Count) heavy Drive-only assets (+ matching .meta) -> $resolvedArchivePath ($zipSizeKB KB)" -ForegroundColor Green
    } finally {
        if (Test-Path -LiteralPath $stagingDir) {
            Remove-Item -LiteralPath $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
    exit 0
}

if ($Import) {
    Write-Host "=== ArcherCraftor Heavy Asset Import (Google Drive) ===" -ForegroundColor Cyan
    Write-Host "Source Zip : $resolvedArchivePath (CleanBeforeImport: $CleanBeforeImport)" -ForegroundColor DarkGray

    if (-not (Test-Path -LiteralPath $resolvedArchivePath -PathType Leaf)) {
        Write-Error "Archive file not found: $resolvedArchivePath"
        exit 1
    }

    if ($CleanBeforeImport) {
        $existingDriveFiles = Get-FilteredAssetFiles -BaseAssetsDir $assetsDir -Category "DriveOnly"
        $removedCount = 0
        foreach ($oldFile in $existingDriveFiles) {
            $oldMeta = $oldFile.FullName + ".meta"
            Remove-Item -LiteralPath $oldFile.FullName -Force
            if (Test-Path -LiteralPath $oldMeta) {
                Remove-Item -LiteralPath $oldMeta -Force
            }
            $removedCount++
        }
        Write-Host "[CLEANED] Removed $removedCount existing heavy Drive-only assets (and their .meta pairs) under Assets/" -ForegroundColor Yellow
    }

    $stagingDir = Join-Path ([System.IO.Path]::GetTempPath()) ("ArcherCraftor_AssetImport_" + [System.Guid]::NewGuid().ToString("N"))
    try {
        New-Item -ItemType Directory -Path $stagingDir -Force | Out-Null
        Expand-Archive -LiteralPath $resolvedArchivePath -DestinationPath $stagingDir -Force

        $stagingAssets = Join-Path $stagingDir "Assets"
        if (-not (Test-Path -LiteralPath $stagingAssets -PathType Container)) {
            Write-Error "Invalid archive structure: 'Assets/' directory not found inside '$resolvedArchivePath'."
            exit 1
        }

        $extractedFiles = Get-ChildItem -LiteralPath $stagingAssets -Recurse -File -Force
        $restoredAssetCount = 0
        $restoredTotalCount = 0
        foreach ($ef in $extractedFiles) {
            $relInAssets = $ef.FullName.Substring($stagingAssets.Length).TrimStart('\', '/')
            $targetPath = Join-Path $assetsDir $relInAssets
            $targetDir = Split-Path -Path $targetPath -Parent
            if (-not (Test-Path -LiteralPath $targetDir)) {
                New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
            }
            Copy-Item -LiteralPath $ef.FullName -Destination $targetPath -Force
            $restoredTotalCount++
            if ($ef.Extension -ine ".meta") {
                $restoredAssetCount++
            }
        }

        Write-Host "[IMPORTED] Restored $restoredAssetCount heavy asset files ($restoredTotalCount total files including .meta) into Assets/" -ForegroundColor Green

        $restoredDriveFiles = Get-FilteredAssetFiles -BaseAssetsDir $assetsDir -Category "DriveOnly"
        $missingAfterImport = 0
        foreach ($rb in $restoredDriveFiles) {
            if (-not (Test-Path -LiteralPath ($rb.FullName + ".meta"))) {
                $missingAfterImport++
            }
        }
        if ($missingAfterImport -gt 0) {
            Write-Host "[WARN] $missingAfterImport heavy assets are missing .meta files after import. Open Unity Editor to regenerate them." -ForegroundColor Yellow
        }
    } finally {
        if (Test-Path -LiteralPath $stagingDir) {
            Remove-Item -LiteralPath $stagingDir -Recurse -Force -ErrorAction SilentlyContinue
        }
    }
    exit 0
}
