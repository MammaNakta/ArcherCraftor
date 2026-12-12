# verify.ps1 - ArcherCraftor project-wide harness verification script
# Runs all 6 validation gates: meta integrity, asmdef syntax, C# & .agent guardrails, test suites, heavy asset guardrails, and Git hooks / Korean commit policy.

param (
    [double]$MaxNonLfsAssetMB = 5.0,
    [double]$MaxLfsAssetMB = 20.0,
    [switch]$SkipHooksPathCheck = $false
)

$ErrorActionPreference = "Continue"
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$assetsPath = Join-Path $projectRoot "Assets"
$scriptsPath = Join-Path $projectRoot "Assets\Scripts"
$testsPath = Join-Path $projectRoot "Assets\Tests"

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "    ArcherCraftor Harness Verification (Verify)   " -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Project Root: $projectRoot" -ForegroundColor DarkGray
Write-Host ""

$failedChecks = 0

# -------------------------------------------------------------------------
# Gate 1: Unity .meta File Integrity Check
# -------------------------------------------------------------------------
Write-Host "[1/6] Checking Unity .meta file integrity..." -ForegroundColor Yellow
$metaScript = Join-Path $PSScriptRoot "check-meta.ps1"
if (Test-Path $metaScript) {
    & powershell -ExecutionPolicy Bypass -File $metaScript
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[FAIL] .meta check failed" -ForegroundColor Red
        $failedChecks++
    } else {
        Write-Host "[OK] .meta check passed" -ForegroundColor Green
    }
} else {
    Write-Host "[WARN] check-meta.ps1 script not found." -ForegroundColor Yellow
}
Write-Host ""

# -------------------------------------------------------------------------
# Gate 2: Assembly Definition (.asmdef) Validation
# -------------------------------------------------------------------------
Write-Host "[2/6] Checking Assembly Definitions (.asmdef)..." -ForegroundColor Yellow
$asmdefFiles = Get-ChildItem -Path $assetsPath -Recurse -Filter "*.asmdef"
$asmdefError = $false

foreach ($asm in $asmdefFiles) {
    try {
        $content = Get-Content $asm.FullName -Raw | ConvertFrom-Json
        if ([string]::IsNullOrWhiteSpace($content.name)) {
            Write-Host "  [ERROR] asmdef 'name' field missing: $($asm.Name)" -ForegroundColor Red
            $asmdefError = $true
        } else {
            Write-Host "  [OK] $($content.name) (File: $($asm.Name))" -ForegroundColor Gray
        }
    } catch {
        Write-Host "  [ERROR] asmdef JSON parse error: $($asm.FullName)" -ForegroundColor Red
        $asmdefError = $true
    }
}

if ($asmdefError) {
    Write-Host "[FAIL] .asmdef check failed" -ForegroundColor Red
    $failedChecks++
} else {
    Write-Host "[OK] All .asmdef files valid" -ForegroundColor Green
}
Write-Host ""

# -------------------------------------------------------------------------
# Gate 3: C# Code Static Analysis & .agent Harness Guardrails
# -------------------------------------------------------------------------
Write-Host "[3/6] C# Code & .agent Harness Guardrail Static Analysis..." -ForegroundColor Yellow
$csFiles = Get-ChildItem -Path $scriptsPath -Recurse -Filter "*.cs"
$codeViolations = 0

foreach ($file in $csFiles) {
    $lines = Get-Content $file.FullName
    $relPath = $file.FullName.Substring($projectRoot.Length + 1)
    $isEditorScript = ($relPath -like "*Editor*")

    # 3-1. Namespace check (ArcherCraftor.* required)
    $hasNamespace = $lines | Where-Object { $_ -match "^\s*namespace\s+ArcherCraftor" }
    if (-not $hasNamespace) {
        Write-Host "  [VIOLATION: Missing Namespace] $relPath (Expected: ArcherCraftor.*)" -ForegroundColor Red
        $codeViolations++
    }

    # 3-2. Runtime loop anti-pattern checks (Update / FixedUpdate / LateUpdate)
    $inLoopMethod = $false
    $waitingForLoopBrace = $false
    $loopMethodName = ""
    $loopBraceDepth = 0
    $inBlockComment = $false

    for ($i = 0; $i -lt $lines.Length; $i++) {
        $rawLine = $lines[$i]
        $scanLine = $rawLine

        if ($inBlockComment) {
            $endCommentIdx = $scanLine.IndexOf("*/")
            if ($endCommentIdx -ge 0) {
                $scanLine = $scanLine.Substring($endCommentIdx + 2)
                $inBlockComment = $false
            } else {
                continue
            }
        }

        while ($scanLine -match '/\*') {
            $startIdx = $scanLine.IndexOf("/*")
            $endIdx = $scanLine.IndexOf("*/", $startIdx + 2)
            if ($endIdx -ge 0) {
                $scanLine = $scanLine.Remove($startIdx, ($endIdx - $startIdx) + 2)
            } else {
                $scanLine = $scanLine.Substring(0, $startIdx)
                $inBlockComment = $true
                break
            }
        }

        $scanLine = [regex]::Replace($scanLine, '"([^"\\]|\\.)*"', '""')
        $scanLine = [regex]::Replace($scanLine, '//.*$', '')

        if (-not $inLoopMethod -and -not $waitingForLoopBrace) {
            if ($scanLine -match '\b(?:void|IEnumerator)\s+(Update|FixedUpdate|LateUpdate)\s*\(') {
                $loopMethodName = $Matches[1]
                $waitingForLoopBrace = $true
            }
        }

        if ($waitingForLoopBrace) {
            if ($scanLine.Contains("{")) {
                $inLoopMethod = $true
                $waitingForLoopBrace = $false
                $loopBraceDepth = 0
            } elseif ($scanLine -match ';') {
                $waitingForLoopBrace = $false
                $loopMethodName = ""
            }
        }

        if ($inLoopMethod) {
            if (-not $isEditorScript) {
                if ($scanLine -match '\b(FindObjectOfType|FindFirstObjectByType|FindGameObjectWithTag)\b') {
                    Write-Host "  [VIOLATION: Expensive Find in $loopMethodName] $relPath (Line $($i + 1)): $($rawLine.Trim())" -ForegroundColor Red
                    $codeViolations++
                }
                if ($scanLine -match '\bPhysics\.(RaycastAll|SphereCastAll|CapsuleCastAll|OverlapSphere|OverlapBox|OverlapCapsule)\s*\(' -or
                    $scanLine -match '\bPhysics2D\.(RaycastAll|CircleCastAll|BoxCastAll|OverlapCircleAll|OverlapBoxAll)\s*\(') {
                    Write-Host "  [VIOLATION: Allocating Physics Query in $loopMethodName] $relPath (Line $($i + 1)): $($rawLine.Trim())" -ForegroundColor Red
                    $codeViolations++
                }
                if ($scanLine -match '\.material\b') {
                    Write-Host "  [VIOLATION: Dynamic Material Access in $loopMethodName (Use MaterialPropertyBlock)] $relPath (Line $($i + 1)): $($rawLine.Trim())" -ForegroundColor Red
                    $codeViolations++
                }
            }

            $openCount = ([regex]::Matches($scanLine, '\{')).Count
            $closeCount = ([regex]::Matches($scanLine, '\}')).Count
            $loopBraceDepth += ($openCount - $closeCount)
            if ($loopBraceDepth -le 0) {
                $inLoopMethod = $false
                $loopMethodName = ""
                $loopBraceDepth = 0
            }
        }
    }
}

# 3-3. .agent Harness Integrity Check (no .meta files, no local PC absolute paths)
$agentRoot = Join-Path $projectRoot ".agent"
if (Test-Path -LiteralPath $agentRoot -PathType Container) {
    $agentMetaFiles = Get-ChildItem -Path $agentRoot -Recurse -Filter "*.meta" -File -ErrorAction SilentlyContinue
    foreach ($am in $agentMetaFiles) {
        $relAgentPath = $am.FullName.Substring($projectRoot.Length + 1)
        Write-Host "  [VIOLATION: Forbidden Unity .meta in .agent] $relAgentPath" -ForegroundColor Red
        $codeViolations++
    }

    $agentFiles = Get-ChildItem -Path $agentRoot -Recurse -File -ErrorAction SilentlyContinue | Where-Object {
        $_.Extension -ine ".meta"
    }
    foreach ($af in $agentFiles) {
        $afLines = Get-Content $af.FullName -ErrorAction SilentlyContinue
        $relAgentPath = $af.FullName.Substring($projectRoot.Length + 1)
        for ($li = 0; $li -lt $afLines.Length; $li++) {
            $afLine = $afLines[$li]
            if ($afLine -match '[A-Za-z]:\\[A-Za-z0-9_-]+\\[A-Za-z0-9_-]+' -or $afLine -match '/Users/[A-Za-z0-9_-]+/') {
                Write-Host "  [VIOLATION: Local Absolute Path in .agent] $relAgentPath (Line $($li + 1))" -ForegroundColor Red
                $codeViolations++
            }
        }
    }
}

if ($codeViolations -gt 0) {
    Write-Host "[FAIL] Found $codeViolations code/harness guardrail violations" -ForegroundColor Red
    $failedChecks++
} else {
    Write-Host "[OK] C# & .agent static analysis passed ($($csFiles.Count) C# files scanned)" -ForegroundColor Green
}
Write-Host ""

# -------------------------------------------------------------------------
# Gate 4: Test Harness & Package Configuration
# -------------------------------------------------------------------------
Write-Host "[4/6] Checking Test Harness & Package Environment..." -ForegroundColor Yellow
$manifestPath = Join-Path $projectRoot "Packages\manifest.json"
if (Test-Path $manifestPath) {
    $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
    if ($manifest.dependencies.PSObject.Properties.Name -contains "com.unity.test-framework") {
        Write-Host "  [OK] com.unity.test-framework package registered" -ForegroundColor Gray
    } else {
        Write-Host "  [WARN] com.unity.test-framework package missing in manifest.json" -ForegroundColor Yellow
    }
}

$editModeTests = Get-ChildItem -Path (Join-Path $testsPath "EditMode") -Filter "*.cs" -ErrorAction SilentlyContinue
$playModeTests = Get-ChildItem -Path (Join-Path $testsPath "PlayMode") -Filter "*.cs" -ErrorAction SilentlyContinue

Write-Host "  [OK] EditMode Test Suites: $($editModeTests.Count) files found" -ForegroundColor Gray
Write-Host "  [OK] PlayMode Test Suites: $($playModeTests.Count) files found" -ForegroundColor Gray
Write-Host "[OK] Test Harness structure valid" -ForegroundColor Green
Write-Host ""

# -------------------------------------------------------------------------
# Gate 5: Hybrid Git LFS & Heavy Asset Guardrails
# -------------------------------------------------------------------------
Write-Host "[5/6] Checking Hybrid Git LFS & Heavy Asset Guardrails..." -ForegroundColor Yellow

$lfsExtensions = @(
    ".png", ".jpg", ".jpeg", ".tga", ".webp", ".gif", ".svg",
    ".wav", ".ogg", ".mp3", ".flac", ".m4a", ".aif", ".aiff",
    ".ttf", ".otf", ".fon", ".fnt"
)

$driveOnlyExtensions = @(
    ".psd", ".psb", ".aseprite", ".ase", ".clip", ".ai", ".tif", ".tiff", ".bmp", ".exr", ".hdr",
    ".fbx", ".obj", ".blend", ".dae", ".3ds", ".max", ".glb", ".gltf",
    ".mp4", ".mov", ".webm", ".avi", ".mkv",
    ".zip", ".7z", ".tar", ".gz", ".rar", ".bytes", ".bin", ".unitypackage"
)

$maxNonLfsBytes = [long]($MaxNonLfsAssetMB * 1MB)
$maxLfsBytes = [long]($MaxLfsAssetMB * 1MB)
$trackedFiles = & git -C $projectRoot ls-files Assets
if ($LASTEXITCODE -ne 0) {
    Write-Host "  [ERROR] Failed to run 'git ls-files Assets'" -ForegroundColor Red
    $failedChecks++
} else {
    $gitViolations = 0
    $checkedTrackedCount = 0

    foreach ($relGitPath in $trackedFiles) {
        if ([string]::IsNullOrWhiteSpace($relGitPath)) { continue }
        $fullGitPath = Join-Path $projectRoot ($relGitPath -replace '/', '\')
        if (-not (Test-Path -LiteralPath $fullGitPath -PathType Leaf)) { continue }

        $checkedTrackedCount++
        $item = Get-Item -LiteralPath $fullGitPath
        $ext = $item.Extension.ToLowerInvariant()
        $normalizedRel = $relGitPath.Replace('\', '/')

        if ($normalizedRel -match '^Assets/ExternalAssets/') {
            Write-Host "  [VIOLATION: ExternalAssets Tracked in Git] $relGitPath" -ForegroundColor Red
            $gitViolations++
            continue
        }

        if ($driveOnlyExtensions -contains $ext) {
            Write-Host "  [VIOLATION: Drive-Only Heavy Asset Tracked in Git] $relGitPath" -ForegroundColor Red
            $gitViolations++
        } elseif ($lfsExtensions -contains $ext) {
            $attrResult = & git -C $projectRoot check-attr filter -- $relGitPath
            if ($LASTEXITCODE -ne 0 -or ($attrResult -notmatch ':\s*lfs\s*$')) {
                Write-Host "  [VIOLATION: Runtime Binary Tracked Without Git LFS] $relGitPath" -ForegroundColor Red
                $gitViolations++
            } elseif ($item.Length -gt $maxLfsBytes) {
                $sizeMB = [math]::Round($item.Length / 1MB, 2)
                Write-Host "  [VIOLATION: Oversized LFS Asset] $relGitPath ($sizeMB MB > $MaxLfsAssetMB MB)" -ForegroundColor Red
                $gitViolations++
            }
        } elseif ($item.Length -gt $maxNonLfsBytes) {
            $sizeMB = [math]::Round($item.Length / 1MB, 2)
            Write-Host "  [VIOLATION: Heavy Non-LFS File Tracked in Git] $relGitPath ($sizeMB MB > $MaxNonLfsAssetMB MB)" -ForegroundColor Red
            $gitViolations++
        }
    }

    $allAssetFiles = Get-ChildItem -Path $assetsPath -Recurse -File -Force -ErrorAction SilentlyContinue | Where-Object {
        $_.Extension -ine ".meta"
    }

    $localLfsFiles = @()
    $localDriveFiles = @()
    $localLfsBytes = 0L
    $localDriveBytes = 0L

    foreach ($af in $allAssetFiles) {
        $relFromAssets = $af.FullName.Substring($assetsPath.Length).TrimStart('\', '/')
        $firstSeg = ($relFromAssets -split '[\\/]')[0]
        $isExternal = ($firstSeg -ieq "ExternalAssets")
        $ext = $af.Extension.ToLowerInvariant()

        if ($isExternal -or ($driveOnlyExtensions -contains $ext)) {
            $localDriveFiles += $af
            $localDriveBytes += $af.Length
        } elseif ($lfsExtensions -contains $ext) {
            $localLfsFiles += $af
            $localLfsBytes += $af.Length
        }
    }

    $localLfsKB = [math]::Round($localLfsBytes / 1KB, 2)
    $localDriveKB = [math]::Round($localDriveBytes / 1KB, 2)
    Write-Host "  [INFO] Local Git LFS runtime assets under Assets/: $($localLfsFiles.Count) files ($localLfsKB KB)" -ForegroundColor DarkGray
    Write-Host "  [INFO] Local Drive-only heavy assets under Assets/: $($localDriveFiles.Count) files ($localDriveKB KB) -> sync via scripts/sync-assets.ps1" -ForegroundColor DarkGray

    if ($gitViolations -gt 0) {
        Write-Host "  In-game 2D assets must use Git LFS (.gitattributes); heavy sources/3D/video/packages must stay out of Git (.gitignore) and sync via Google Drive." -ForegroundColor Yellow
        Write-Host "[FAIL] Found $gitViolations hybrid asset guardrail violations" -ForegroundColor Red
        $failedChecks++
    } else {
        Write-Host "[OK] Hybrid Git LFS & heavy asset guardrail passed ($checkedTrackedCount tracked files under Assets/ checked)" -ForegroundColor Green
    }
}
Write-Host ""

# -------------------------------------------------------------------------
# Gate 6: Git Hooks & Korean Commit Message Harness
# -------------------------------------------------------------------------
Write-Host "[6/6] Checking Git Hooks & Korean Commit Message Harness..." -ForegroundColor Yellow

$gate6Failed = $false
$requiredHookFiles = @(
    ".githooks\commit-msg",
    ".githooks\pre-push",
    ".githooks\post-checkout",
    ".githooks\post-commit",
    ".githooks\post-merge",
    "scripts\harness\check-commit-msg.ps1"
)

foreach ($relHook in $requiredHookFiles) {
    $fullHook = Join-Path $projectRoot $relHook
    if (-not (Test-Path -LiteralPath $fullHook -PathType Leaf)) {
        Write-Host "  [MISSING] Required Git hook/validator file: $relHook" -ForegroundColor Red
        $gate6Failed = $true
    }
}

if (-not $SkipHooksPathCheck) {
    $hooksPath = (& git -C $projectRoot config --get core.hooksPath 2>$null)
    if ($LASTEXITCODE -ne 0 -or ([string]$hooksPath).Trim() -ne ".githooks") {
        Write-Host "  [FAIL] git core.hooksPath is not set to '.githooks' (current: '$hooksPath')." -ForegroundColor Red
        Write-Host "  Run: powershell -ExecutionPolicy Bypass -File scripts/harness/install-git-hooks.ps1" -ForegroundColor Yellow
        $gate6Failed = $true
    } else {
        Write-Host "  [OK] git core.hooksPath = .githooks" -ForegroundColor Gray
    }
}

$commitCheckScript = Join-Path $PSScriptRoot "check-commit-msg.ps1"
if (Test-Path -LiteralPath $commitCheckScript -PathType Leaf) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $commitCheckScript -CheckHeadOrUnpushed
    if ($LASTEXITCODE -ne 0) {
        $gate6Failed = $true
    }
}

if ($gate6Failed) {
    Write-Host "[FAIL] Git hooks / Korean commit message harness check failed" -ForegroundColor Red
    $failedChecks++
} else {
    Write-Host "[OK] Git hooks & Korean commit message harness passed" -ForegroundColor Green
}
Write-Host ""

# -------------------------------------------------------------------------
# Summary Report
# -------------------------------------------------------------------------
Write-Host "==================================================" -ForegroundColor Cyan
if ($failedChecks -eq 0) {
    Write-Host "[PASS] All harness verification gates passed successfully!" -ForegroundColor Green
    Write-Host "==================================================" -ForegroundColor Cyan
    exit 0
} else {
    Write-Host "[FAIL] Total $failedChecks verification gates failed." -ForegroundColor Red
    Write-Host "==================================================" -ForegroundColor Cyan
    exit 1
}
