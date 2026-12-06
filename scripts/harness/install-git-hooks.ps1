# install-git-hooks.ps1 - Configure repository-local Git hooks and UTF-8 Korean commit policy
# Pure ASCII PowerShell script.

$ErrorActionPreference = "Stop"

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$hooksDir = Join-Path $projectRoot ".githooks"
$validatorScript = Join-Path $projectRoot "scripts\harness\check-commit-msg.ps1"
$templateFile = Join-Path $projectRoot ".gitmessage"

$requiredFiles = @(
    (Join-Path $hooksDir "commit-msg"),
    (Join-Path $hooksDir "pre-push"),
    (Join-Path $hooksDir "post-checkout"),
    (Join-Path $hooksDir "post-commit"),
    (Join-Path $hooksDir "post-merge"),
    $validatorScript,
    $templateFile
)

foreach ($req in $requiredFiles) {
    if (-not (Test-Path -LiteralPath $req -PathType Leaf)) {
        Write-Host "[FAIL] Required hook/template file missing: $req" -ForegroundColor Red
        exit 1
    }
}

$configs = @(
    @("core.hooksPath", ".githooks"),
    @("commit.template", ".gitmessage"),
    @("i18n.commitEncoding", "utf-8"),
    @("i18n.logOutputEncoding", "utf-8")
)

foreach ($pair in $configs) {
    $key = $pair[0]
    $val = $pair[1]
    & git -C $projectRoot config --local $key $val
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[FAIL] Failed to set git config $key=$val" -ForegroundColor Red
        exit 1
    }
}

Write-Host "[PASS] ArcherCraftor Korean Git hooks and commit template configured:" -ForegroundColor Green
foreach ($pair in $configs) {
    $actual = (& git -C $projectRoot config --local --get $pair[0])
    Write-Host "  - $($pair[0]) = $actual" -ForegroundColor Gray
}
exit 0
