# check-commit-msg.ps1 - ArcherCraftor Korean Git commit message validator
# Pure ASCII PowerShell source; reads all inputs and git output strictly as UTF-8.

param (
    [string]$MessageFile = "",
    [string]$Message = "",
    [string]$PrePushInputFile = "",
    [string]$CommitRange = "",
    [switch]$CheckHeadOrUnpushed = $false
)

$ErrorActionPreference = "Stop"

$script:ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$script:Utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$script:ZeroSha = "0000000000000000000000000000000000000000"

function Resolve-HookPath {
    param ([string]$PathValue)

    if ([string]::IsNullOrWhiteSpace($PathValue)) {
        return $PathValue
    }

    if (Test-Path -LiteralPath $PathValue) {
        return (Resolve-Path -LiteralPath $PathValue).Path
    }

    if ($PathValue -match '^/([a-zA-Z])/(.*)$') {
        $winPath = "$($Matches[1].ToUpperInvariant()):/$($Matches[2])"
        if (Test-Path -LiteralPath $winPath) {
            return (Resolve-Path -LiteralPath $winPath).Path
        }
        return $winPath
    }

    $joined = Join-Path $script:ProjectRoot $PathValue
    if (Test-Path -LiteralPath $joined) {
        return (Resolve-Path -LiteralPath $joined).Path
    }

    return $PathValue
}

function Format-ProcessArg {
    param ([string]$Arg)

    if ($null -eq $Arg) {
        return '""'
    }
    if ($Arg.Length -eq 0) {
        return '""'
    }
    if ($Arg -notmatch '[\s"]') {
        return $Arg
    }
    $escaped = $Arg -replace '(\\*)"', '$1$1\"'
    $escaped = $escaped -replace '(\\+)$', '$1$1'
    return '"' + $escaped + '"'
}

function Invoke-GitUtf8 {
    param ([string[]]$GitArgs)

    $allArgs = @("-C", $script:ProjectRoot, "-c", "i18n.logOutputEncoding=utf-8") + $GitArgs
    $argString = ($allArgs | ForEach-Object { Format-ProcessArg $_ }) -join " "

    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = "git"
    $psi.Arguments = $argString
    $psi.UseShellExecute = $false
    $psi.CreateNoWindow = $true
    $psi.RedirectStandardOutput = $true
    $psi.RedirectStandardError = $true
    $psi.StandardOutputEncoding = $script:Utf8NoBom
    $psi.StandardErrorEncoding = $script:Utf8NoBom

    $proc = New-Object System.Diagnostics.Process
    $proc.StartInfo = $psi
    [void]$proc.Start()

    $stdoutTask = $proc.StandardOutput.ReadToEndAsync()
    $stderrTask = $proc.StandardError.ReadToEndAsync()
    $proc.WaitForExit()

    return [PSCustomObject]@{
        ExitCode = $proc.ExitCode
        StdOut   = $stdoutTask.GetAwaiter().GetResult()
        StdErr   = $stderrTask.GetAwaiter().GetResult()
    }
}

function Test-KoreanCommitMessage {
    param ([string]$RawMessage)

    if ($null -eq $RawMessage) {
        $RawMessage = ""
    }

    $normalized = $RawMessage -replace "`r`n", "`n" -replace "`r", "`n"
    $rawLines = $normalized -split "`n"

    $cleanLines = New-Object System.Collections.Generic.List[string]
    foreach ($line in $rawLines) {
        if ($line -match '^#\s*-+\s*>8\s*-+$') {
            break
        }
        if ($line -match '^#') {
            continue
        }
        $cleanLines.Add($line)
    }

    while ($cleanLines.Count -gt 0 -and [string]::IsNullOrWhiteSpace($cleanLines[0])) {
        $cleanLines.RemoveAt(0)
    }
    while ($cleanLines.Count -gt 0 -and [string]::IsNullOrWhiteSpace($cleanLines[$cleanLines.Count - 1])) {
        $cleanLines.RemoveAt($cleanLines.Count - 1)
    }

    if ($cleanLines.Count -eq 0) {
        return [PSCustomObject]@{
            IsValid = $false
            Subject = ""
            Reason  = "Commit message is empty."
        }
    }

    $subject = $cleanLines[0].Trim()

    if ($subject -match '^Merge (pull request|branch|remote-tracking branch|tag)\b' -or
        $subject -match "^Merge '" -or
        $subject -match '^Revert "') {
        return [PSCustomObject]@{
            IsValid = $true
            Subject = $subject
            Reason  = ""
        }
    }

    $desc = $subject -replace '^(?:(?:fixup|squash|amend)!\s+)*(?:[a-zA-Z]+(?:\([^)]+\))?!?\s*:\s*)?', ''
    $desc = $desc.Trim()

    if (-not ($desc -match '[\uAC00-\uD7A3]')) {
        return [PSCustomObject]@{
            IsValid = $false
            Subject = $subject
            Reason  = "Commit subject must be written in Korean (Hangul required after optional type prefix, e.g. 'feat: <Korean summary>')."
        }
    }

    if ($cleanLines.Count -gt 1) {
        $bodyLines = New-Object System.Collections.Generic.List[string]
        $inFence = $false
        $trailerPattern = '^(?:Co-authored-by|Signed-off-by|Reviewed-by|Acked-by|Tested-by|Reported-by|Suggested-by|Helped-by|Fixes|Closes|Resolves|Refs|See-also|Change-Id|Cherry-picked-from):\s+.*'

        for ($i = 1; $i -lt $cleanLines.Count; $i++) {
            $bLine = $cleanLines[$i]
            if ($bLine -match '^\s*```') {
                $inFence = -not $inFence
                continue
            }
            if ($inFence) {
                continue
            }
            if ([string]::IsNullOrWhiteSpace($bLine)) {
                continue
            }
            if ($bLine.Trim() -imatch $trailerPattern) {
                continue
            }
            $bodyLines.Add($bLine)
        }

        $bodyText = ($bodyLines -join "`n").Trim()
        if ($bodyText.Length -gt 0 -and -not ($bodyText -match '[\uAC00-\uD7A3]')) {
            $cleaned = $bodyText -replace 'https?://\S+', ' '
            $cleaned = $cleaned -replace '`[^`]+`', ' '
            $cleaned = $cleaned -replace '\S*[\\/]\S+', ' '
            $cleaned = $cleaned -replace '\b\w+\.\w+(?:\.\w+)*\b', ' '
            $cleaned = $cleaned -replace '#\d+', ' '
            $cleaned = $cleaned -replace '\b[0-9a-fA-F]{7,40}\b', ' '

            $wordCount = [regex]::Matches($cleaned, '\b[A-Za-z]{3,}\b').Count
            if ($wordCount -ge 4) {
                return [PSCustomObject]@{
                    IsValid = $false
                    Subject = $subject
                    Reason  = "Commit body appears to be English-only prose. Write body explanations in Korean as well."
                }
            }
        }
    }

    return [PSCustomObject]@{
        IsValid = $true
        Subject = $subject
        Reason  = ""
    }
}

function Get-CommitsInRange {
    param ([string[]]$RevListArgs)

    $args = @("rev-list", "--no-merges") + $RevListArgs
    $res = Invoke-GitUtf8 -GitArgs $args
    if ($res.ExitCode -ne 0) {
        throw "git rev-list failed: $($res.StdErr)"
    }
    $shas = @()
    foreach ($line in ($res.StdOut -split "`r?`n")) {
        $trimmed = $line.Trim()
        if (-not [string]::IsNullOrWhiteSpace($trimmed)) {
            $shas += $trimmed
        }
    }
    return $shas
}

function Invoke-ValidateCommitShas {
    param (
        [string[]]$Shas,
        [string]$ContextLabel
    )

    $uniqueShas = New-Object System.Collections.Generic.List[string]
    $seen = New-Object System.Collections.Generic.HashSet[string]
    foreach ($sha in $Shas) {
        if (-not [string]::IsNullOrWhiteSpace($sha) -and $seen.Add($sha)) {
            $uniqueShas.Add($sha)
        }
    }

    if ($uniqueShas.Count -eq 0) {
        Write-Host "[OK] No non-merge commits to check ($ContextLabel)." -ForegroundColor Green
        return $true
    }

    $failures = New-Object System.Collections.Generic.List[object]
    foreach ($sha in $uniqueShas) {
        $msgRes = Invoke-GitUtf8 -GitArgs @("log", "-1", "--format=%B", $sha)
        if ($msgRes.ExitCode -ne 0) {
            $failures.Add([PSCustomObject]@{
                Sha     = $sha.Substring(0, [Math]::Min(7, $sha.Length))
                Subject = "(unable to read commit)"
                Reason  = $msgRes.StdErr.Trim()
            })
            continue
        }

        $check = Test-KoreanCommitMessage -RawMessage $msgRes.StdOut
        if (-not $check.IsValid) {
            $failures.Add([PSCustomObject]@{
                Sha     = $sha.Substring(0, [Math]::Min(7, $sha.Length))
                Subject = $check.Subject
                Reason  = $check.Reason
            })
        }
    }

    if ($failures.Count -gt 0) {
        Write-Host "[FAIL] Korean commit message policy violation ($ContextLabel):" -ForegroundColor Red
        foreach ($f in $failures) {
            Write-Host "  - Commit $($f.Sha): $($f.Subject)" -ForegroundColor Red
            Write-Host "    Reason: $($f.Reason)" -ForegroundColor Yellow
        }
        Write-Host "  Fix: Use 'git commit --amend' (for HEAD) or 'git rebase -i' to rewrite commit message(s) in Korean." -ForegroundColor Gray
        return $false
    }

    Write-Host "[OK] Korean commit message check passed ($($uniqueShas.Count) commit(s), $ContextLabel)." -ForegroundColor Green
    return $true
}

# -------------------------------------------------------------------------
# Entrypoint dispatch
# -------------------------------------------------------------------------

if ($PSBoundParameters.ContainsKey("MessageFile")) {
    $resolvedFile = Resolve-HookPath -PathValue $MessageFile
    if (-not (Test-Path -LiteralPath $resolvedFile -PathType Leaf)) {
        Write-Host "[FAIL] Commit message file not found: $MessageFile" -ForegroundColor Red
        exit 1
    }
    $raw = [System.IO.File]::ReadAllText($resolvedFile, $script:Utf8NoBom)
    $result = Test-KoreanCommitMessage -RawMessage $raw
    if (-not $result.IsValid) {
        Write-Host "[FAIL] Korean commit message required." -ForegroundColor Red
        Write-Host "  Subject: $($result.Subject)" -ForegroundColor Red
        Write-Host "  Reason : $($result.Reason)" -ForegroundColor Yellow
        Write-Host "  Format : <type>: <Korean summary> (e.g. feat: ..., fix: ..., docs: ..., refactor: ..., chore: ...)" -ForegroundColor Gray
        exit 1
    }
    exit 0
}

if ($PSBoundParameters.ContainsKey("Message")) {
    $result = Test-KoreanCommitMessage -RawMessage $Message
    if (-not $result.IsValid) {
        Write-Host "[FAIL] Korean commit message required." -ForegroundColor Red
        Write-Host "  Subject: $($result.Subject)" -ForegroundColor Red
        Write-Host "  Reason : $($result.Reason)" -ForegroundColor Yellow
        Write-Host "  Format : <type>: <Korean summary> (e.g. feat: ..., fix: ..., docs: ..., refactor: ..., chore: ...)" -ForegroundColor Gray
        exit 1
    }
    Write-Host "[OK] Korean commit message valid: $($result.Subject)" -ForegroundColor Green
    exit 0
}

if ($PSBoundParameters.ContainsKey("PrePushInputFile")) {
    $resolvedInput = Resolve-HookPath -PathValue $PrePushInputFile
    if (-not (Test-Path -LiteralPath $resolvedInput -PathType Leaf)) {
        Write-Host "[FAIL] Pre-push input file not found: $PrePushInputFile" -ForegroundColor Red
        exit 1
    }

    $inputText = [System.IO.File]::ReadAllText($resolvedInput, $script:Utf8NoBom)
    $shasToCheck = New-Object System.Collections.Generic.List[string]

    foreach ($line in ($inputText -split "`r?`n")) {
        $trimmed = $line.Trim()
        if ([string]::IsNullOrWhiteSpace($trimmed)) {
            continue
        }
        $parts = $trimmed -split '\s+'
        if ($parts.Count -lt 4) {
            continue
        }

        $localSha = $parts[1]
        $remoteSha = $parts[3]

        if ($localSha -eq $script:ZeroSha) {
            continue
        }

        $typeRes = Invoke-GitUtf8 -GitArgs @("cat-file", "-t", $localSha)
        if ($typeRes.ExitCode -ne 0) {
            continue
        }
        $objType = $typeRes.StdOut.Trim()
        if ($objType -ne "commit" -and $objType -ne "tag") {
            continue
        }

        if ($remoteSha -ne $script:ZeroSha) {
            $remoteCheck = Invoke-GitUtf8 -GitArgs @("cat-file", "-e", "$remoteSha^{commit}")
            if ($remoteCheck.ExitCode -eq 0) {
                $rangeShas = @(Get-CommitsInRange -RevListArgs @("$remoteSha..$localSha"))
                foreach ($s in $rangeShas) { $shasToCheck.Add($s) }
                continue
            }
        }

        $newBranchShas = @(Get-CommitsInRange -RevListArgs @($localSha, "--not", "--remotes"))
        foreach ($s in $newBranchShas) { $shasToCheck.Add($s) }
    }

    $ok = Invoke-ValidateCommitShas -Shas $shasToCheck.ToArray() -ContextLabel "pre-push"
    if ($ok) { exit 0 } else { exit 1 }
}

if ($PSBoundParameters.ContainsKey("CommitRange")) {
    $rangeShas = @(Get-CommitsInRange -RevListArgs @($CommitRange))
    $ok = Invoke-ValidateCommitShas -Shas $rangeShas -ContextLabel "range $CommitRange"
    if ($ok) { exit 0 } else { exit 1 }
}

if ($CheckHeadOrUnpushed) {
    $headVerify = Invoke-GitUtf8 -GitArgs @("rev-parse", "--verify", "HEAD")
    if ($headVerify.ExitCode -ne 0) {
        Write-Host "[OK] Repository has no commits yet." -ForegroundColor Green
        exit 0
    }

    $shasToCheck = @()
    $contextLabel = "HEAD"

    $upstreamRes = Invoke-GitUtf8 -GitArgs @("rev-parse", "--abbrev-ref", "--symbolic-full-name", "@{u}")
    if ($upstreamRes.ExitCode -eq 0) {
        $unpushed = @(Get-CommitsInRange -RevListArgs @("@{u}..HEAD"))
        if ($unpushed.Count -gt 0) {
            $shasToCheck = $unpushed
            $contextLabel = "unpushed @{u}..HEAD"
        }
    }

    if ($shasToCheck.Count -eq 0) {
        $headSha = $headVerify.StdOut.Trim()
        $nonMergeHead = @(Get-CommitsInRange -RevListArgs @("-n", "1", "HEAD"))
        if ($nonMergeHead.Count -gt 0 -and $nonMergeHead[0] -eq $headSha) {
            $shasToCheck = @($headSha)
            $contextLabel = "HEAD"
        } else {
            $contextLabel = "HEAD (merge commit)"
        }
    }

    $ok = Invoke-ValidateCommitShas -Shas $shasToCheck -ContextLabel $contextLabel
    if ($ok) { exit 0 } else { exit 1 }
}

Write-Host "Usage: check-commit-msg.ps1 (-MessageFile <path> | -Message <text> | -PrePushInputFile <path> | -CommitRange <range> | -CheckHeadOrUnpushed)" -ForegroundColor Yellow
exit 1
