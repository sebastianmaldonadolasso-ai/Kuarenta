#Requires -Version 5.1
<#
.SYNOPSIS
  Branch-independent durable Git hooks for GitHub Desktop (no WSL).

.DESCRIPTION
  Cursor agents reset local core.hooksPath to ~/.cursor/agent-hooks/<id>/ and
  regenerate commit-msg with #!/bin/bash. GitHub Desktop's git has sh/dash but
  NO bash.exe → Windows resolves System32\bash.exe (WSL stub) → commit fails.

  This script (lives in ~/.kuarenta, not the repo):
  1) Writes ~/.kuarenta/ghd-hooks with absolute Git-for-Windows shebang
  2) OVERWRITES Cursor agent-hooks commit-msg / prepare-commit-msg (same wrappers)
  3) Patches *.cursor.co-author shebangs to absolute Git bash
  4) Sets local core.hooksPath to ~/.kuarenta/ghd-hooks
  5) Optionally registers a per-user Scheduled Task at logon only (hidden; no periodic popup).
     Pass -SkipWatchdog to repair hooks without touching the scheduled task.
     Pass -RemoveWatchdog to delete KuarentaEnsureGhdHooks entirely.

  Safe to re-run. Does not stage/commit repo working tree files.
#>
param(
    [string]$RepoRoot = "",
    [switch]$SkipWatchdog,
    [switch]$RemoveWatchdog
)
$ErrorActionPreference = "Stop"

function Resolve-GitExe([string[]]$names) {
    $roots = @(
        "C:\Program Files\Git\bin",
        "C:\Program Files\Git\usr\bin"
    )
    foreach ($root in $roots) {
        foreach ($n in $names) {
            $p = Join-Path $root $n
            if (Test-Path -LiteralPath $p) { return (Resolve-Path -LiteralPath $p).Path }
        }
    }
    throw "Git for Windows $($names[0]) not found. Install Git for Windows."
}

function Get-Shebang([string]$exePath, [switch]$PreferPrograTilde) {
    $full = (Resolve-Path -LiteralPath $exePath).Path
    if ($PreferPrograTilde -and $full -match '(?i)^[A-Z]:\\Program Files\\Git\\(.+)$') {
        return '#!C:/Progra~1/Git/' + ($Matches[1] -replace '\\', '/')
    }
    return '#!' + ($full -replace '\\', '/')
}

function Write-Utf8NoBom([string]$path, [string[]]$lines) {
    $utf8 = New-Object System.Text.UTF8Encoding $false
    $text = ($lines -join "`n") + "`n"
    [System.IO.File]::WriteAllText($path, $text, $utf8)
}

function Write-HookWrapper([string]$dir, [string]$name, [string]$shShebang, [string]$agentHooksUnix, [string]$gitBashUnix) {
    $lines = @(
        $shShebang
        'set -e'
        "CURSOR_HOOKS=$agentHooksUnix"
        'HOOK_NAME=$(basename "$0")'
        'CO_AUTHOR="$CURSOR_HOOKS/${HOOK_NAME}.cursor.co-author"'
        'if [ ! -f "$CO_AUTHOR" ]; then'
        '  CO_AUTHOR="$CURSOR_HOOKS/commit-msg.cursor.co-author"'
        'fi'
        'if [ -f "$CO_AUTHOR" ]; then'
        ('  exec "' + $gitBashUnix + '" "$CO_AUTHOR" "$@"')
        'fi'
        'exit 0'
    )
    Write-Utf8NoBom (Join-Path $dir $name) $lines
}

function Patch-ShebangInFile([string]$file, [string]$shShebang, [string]$bashShebang) {
    if (-not (Test-Path -LiteralPath $file)) { return $false }
    $raw = [System.IO.File]::ReadAllText($file)
    $orig = $raw
    $useBash = ($file -match '\.cursor\.co-author$') -or ($raw -match 'CO_AUTHORS=\(')
    $target = if ($useBash) { $bashShebang } else { $shShebang }
    $raw = [regex]::Replace($raw, '(?m)^#![^\r\n]*bash[^\r\n]*$', $target)
    $raw = [regex]::Replace($raw, '(?m)^#!/usr/bin/env bash\s*$', $target)
    $raw = [regex]::Replace($raw, '(?m)^#!/bin/sh\s*$', $shShebang)
    $raw = [regex]::Replace($raw, '(?m)^#!/usr/bin/env sh\s*$', $shShebang)
    $raw = [regex]::Replace($raw, '(?m)^#!/bin/bash\s*$', $target)
    if ($raw -eq $orig) {
        # Force absolute shebang on first line if still relative
        if ($raw -match '(?m)^#!/bin/') {
            $lines = $raw -split "`n", 2
            $rest = if ($lines.Count -gt 1) { $lines[1] } else { '' }
            $raw = $target + "`n" + $rest
        } else {
            return $false
        }
    }
    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($file, $raw, $utf8)
    return $true
}

function Remove-ScheduledWatchdog {
    foreach ($taskName in @('KuarentaEnsureGhdHooks', 'KuarentaWatchGhdHooks', 'KuarentaKeepaliveGhdHooks')) {
        $existing = Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue
        if ($null -eq $existing) {
            Write-Host "Scheduled task: $taskName (already absent)"
            continue
        }
        Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
        Write-Host "Scheduled task: $taskName removed"
    }
}

function Install-ScheduledWatchdog([string]$scriptPath) {
    $repo = 'C:\Users\Randi\Documents\ENGINE\Kuarenta'
    $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Limited
    $logonTrigger = New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME

    # 1) One-shot repair at logon (hidden via wscript; no popup).
    $taskName = 'KuarentaEnsureGhdHooks'
    $vbsEarly = Join-Path $env:USERPROFILE '.kuarenta\run-hidden.vbs'
    if (Test-Path -LiteralPath $vbsEarly) {
        $action = New-ScheduledTaskAction -Execute 'wscript.exe' `
            -Argument "//B //Nologo `"$vbsEarly`" `"$scriptPath`" -RepoRoot `"$repo`" -SkipWatchdog"
    } else {
        $arg = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$scriptPath`" -RepoRoot `"$repo`" -SkipWatchdog"
        $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arg
    }
    $settings = New-ScheduledTaskSettingsSet `
        -AllowStartIfOnBatteries `
        -DontStopIfGoingOnBatteries `
        -StartWhenAvailable `
        -MultipleInstances IgnoreNew `
        -Hidden `
        -ExecutionTimeLimit (New-TimeSpan -Minutes 5)
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $logonTrigger -Settings $settings -Principal $principal -Force | Out-Null
    Write-Host "Scheduled task: $taskName (logon one-shot, hidden)"

    # Hidden launcher: wscript window style 0 — powershell -WindowStyle Hidden still flashes a console for some hosts.
    $vbs = Join-Path $env:USERPROFILE '.kuarenta\run-hidden.vbs'

    # 2) Resident watcher — Cursor rewrites hooks mid-session; must restart if killed.
    $watchScript = Join-Path $env:USERPROFILE '.kuarenta\watch-ghd-hooks.ps1'
    if (Test-Path -LiteralPath $watchScript) {
        $watchName = 'KuarentaWatchGhdHooks'
        if (Test-Path -LiteralPath $vbs) {
            $watchAction = New-ScheduledTaskAction -Execute 'wscript.exe' `
                -Argument "//B //Nologo `"$vbs`" `"$watchScript`""
        } else {
            $watchAction = New-ScheduledTaskAction -Execute 'powershell.exe' `
                -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$watchScript`""
        }
        $watchSettings = New-ScheduledTaskSettingsSet `
            -AllowStartIfOnBatteries `
            -DontStopIfGoingOnBatteries `
            -StartWhenAvailable `
            -MultipleInstances IgnoreNew `
            -Hidden `
            -ExecutionTimeLimit ([TimeSpan]::Zero) `
            -RestartCount 999 `
            -RestartInterval (New-TimeSpan -Minutes 1)
        Register-ScheduledTask -TaskName $watchName -Action $watchAction -Trigger $logonTrigger -Settings $watchSettings -Principal $principal -Force | Out-Null
        Write-Host "Scheduled task: $watchName (hidden via wscript, RestartCount 999/1min)"
        try {
            Start-ScheduledTask -TaskName $watchName -ErrorAction Stop
            Write-Host "Scheduled task: $watchName started now"
        } catch {
            if (Test-Path -LiteralPath $vbs) {
                Start-Process -FilePath 'wscript.exe' -ArgumentList "//B","//Nologo","`"$vbs`"","`"$watchScript`"" -WindowStyle Hidden
            }
            Write-Host "Watcher launched via wscript (task start failed: $($_.Exception.Message))"
        }
    } else {
        Write-Host "WARN: missing $watchScript — only logon one-shot installed"
    }

    # 3) Keepalive every 2 min (hidden): revive dead watcher + repair hooksPath drift.
    $keepScript = Join-Path $env:USERPROFILE '.kuarenta\keepalive-ghd-hooks.ps1'
    if (Test-Path -LiteralPath $keepScript) {
        $keepName = 'KuarentaKeepaliveGhdHooks'
        if (Test-Path -LiteralPath $vbs) {
            $keepAction = New-ScheduledTaskAction -Execute 'wscript.exe' `
                -Argument "//B //Nologo `"$vbs`" `"$keepScript`""
        } else {
            $keepAction = New-ScheduledTaskAction -Execute 'powershell.exe' `
                -Argument "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$keepScript`""
        }
        $keepSettings = New-ScheduledTaskSettingsSet `
            -AllowStartIfOnBatteries `
            -DontStopIfGoingOnBatteries `
            -StartWhenAvailable `
            -MultipleInstances IgnoreNew `
            -Hidden `
            -ExecutionTimeLimit (New-TimeSpan -Minutes 2)
        $keepOnce = New-ScheduledTaskTrigger -Once -At ((Get-Date).AddMinutes(1)) `
            -RepetitionInterval (New-TimeSpan -Minutes 2) `
            -RepetitionDuration (New-TimeSpan -Days 3650)
        Register-ScheduledTask -TaskName $keepName -Action $keepAction -Trigger @($logonTrigger, $keepOnce) -Settings $keepSettings -Principal $principal -Force | Out-Null
        Write-Host "Scheduled task: $keepName (every 2 min via wscript, hidden)"
        try { Start-ScheduledTask -TaskName $keepName -ErrorAction SilentlyContinue } catch { }
    }
}

# --- resolve repo ---
$repoRoot = $null
if (-not [string]::IsNullOrWhiteSpace($RepoRoot)) {
    $repoRoot = $RepoRoot
}
if (-not $repoRoot -and $args -contains '-RepoRoot') {
    $ix = [array]::IndexOf($args, '-RepoRoot')
    if ($ix -ge 0 -and $ix + 1 -lt $args.Count) { $repoRoot = $args[$ix + 1] }
}
if (-not $repoRoot) {
    # Prefer known Kuarenta checkout; else cwd if it is a git repo
    $known = 'C:\Users\Randi\Documents\ENGINE\Kuarenta'
    if (Test-Path -LiteralPath (Join-Path $known '.git')) { $repoRoot = $known }
    elseif (Test-Path -LiteralPath (Join-Path (Get-Location) '.git')) { $repoRoot = (Get-Location).Path }
}
if (-not $repoRoot -or -not (Test-Path -LiteralPath (Join-Path $repoRoot '.git'))) {
    Write-Host "No Kuarenta git repo found; only writing ghd-hooks (+ optional watchdog)."
}

$gitSh = Resolve-GitExe @('sh.exe')
$gitBash = Resolve-GitExe @('bash.exe')
$shShebang = Get-Shebang $gitSh -PreferPrograTilde
$bashShebang = Get-Shebang $gitBash -PreferPrograTilde
$gitBashUnix = ($gitBash -replace '\\', '/')

$knownAgent = Join-Path $env:USERPROFILE '.cursor\agent-hooks\QzpcVXNlcnNcUmFuZGlcRG9jdW1lbnRzXEVOR0lORVxLdWFyZW50YQ'
$agentHooks = $knownAgent
if ($repoRoot) {
    Push-Location $repoRoot
    try {
        $current = git config --local --get core.hooksPath 2>$null
        if ($current -and ($current -match '[/\\]\.cursor[/\\]agent-hooks[/\\]')) {
            $agentHooks = $current -replace '/', '\'
        }
    } finally { Pop-Location }
}
if (-not (Test-Path -LiteralPath $agentHooks)) {
    New-Item -ItemType Directory -Force -Path $agentHooks | Out-Null
}
$agentHooksUnix = ((Resolve-Path -LiteralPath $agentHooks).Path) -replace '\\', '/'

$ghdHooks = Join-Path $env:USERPROFILE '.kuarenta\ghd-hooks'
New-Item -ItemType Directory -Force -Path $ghdHooks | Out-Null

foreach ($name in @('commit-msg', 'prepare-commit-msg')) {
    Write-HookWrapper $ghdHooks $name $shShebang $agentHooksUnix $gitBashUnix
    # Critical: overwrite Cursor-managed hooks so EVEN IF hooksPath points here, GHD works
    Write-HookWrapper $agentHooks $name $shShebang $agentHooksUnix $gitBashUnix
}

$patched = 0
Get-ChildItem -LiteralPath $agentHooks -File -ErrorAction SilentlyContinue | ForEach-Object {
    if ($_.Name -match '\.cursor\.co-author$') {
        if (Patch-ShebangInFile $_.FullName $shShebang $bashShebang) {
            $patched++
            Write-Host "Patched shebang: $($_.Name)"
        }
    }
}

$ghdHooksUnix = ($ghdHooks -replace '\\', '/')
function Set-HooksPathForRepo([string]$root, [string]$hooksUnix) {
    if (-not $root -or -not (Test-Path -LiteralPath $root)) { return }
    Push-Location $root
    try {
        git config --local core.hooksPath $hooksUnix
        Write-Host "hooksPath ($root) => $(git config --local --get core.hooksPath)"
    } finally { Pop-Location }
}
if ($repoRoot) {
    Set-HooksPathForRepo $repoRoot $ghdHooksUnix
    # Shared .git/config covers linked worktrees; still walk list in case of private configs.
    $wt = & git -C $repoRoot worktree list --porcelain 2>$null
    foreach ($line in $wt) {
        if ($line -match '^worktree (.+)$') {
            $p = $Matches[1]
            if ($p -and ($p -ne $repoRoot)) { Set-HooksPathForRepo $p $ghdHooksUnix }
        }
    }
}

$readme = @(
    'Kuarenta GitHub Desktop hooks (durable, home-level)'
    '===================================================='
    ("Generated: {0} America/Toronto" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
    ''
    "core.hooksPath (local) => $ghdHooks"
    "Cursor agent-hooks     => $agentHooks (wrappers overwritten with absolute shebang)"
    "Shebang sh:   $shShebang"
    "Shebang bash: $bashShebang (co-author only)"
    ''
    'Watchdog: KuarentaEnsureGhdHooks (logon) + KuarentaWatchGhdHooks (resident FSW+poll, RestartCount) + KuarentaKeepaliveGhdHooks (every 2 min)'
    'Cause of regressions: Cursor agents reset core.hooksPath to agent-hooks and rewrite #!/bin/bash.'
    'Manual Unity: Malandro > Reparar hooks de Git (GitHub Desktop)'
    'Manual CLI: powershell -File $env:USERPROFILE\.kuarenta\ensure-ghd-hooks.ps1'
)
Write-Utf8NoBom (Join-Path $ghdHooks 'README.txt') $readme

$self = Join-Path $env:USERPROFILE '.kuarenta\ensure-ghd-hooks.ps1'
# Keep home copy current if invoked from elsewhere
if ($PSCommandPath -and ($PSCommandPath -ne $self)) {
    $homeDir = Split-Path -Parent $self
    if (-not (Test-Path -LiteralPath $homeDir)) {
        New-Item -ItemType Directory -Path $homeDir -Force | Out-Null
    }
    Copy-Item -LiteralPath $PSCommandPath -Destination $self -Force
}

if ($RemoveWatchdog) {
    try { Remove-ScheduledWatchdog } catch {
        Write-Host "WARN: could not remove scheduled task: $($_.Exception.Message)"
    }
}
elseif (-not $SkipWatchdog) {
    try {
        Install-ScheduledWatchdog $self
    } catch {
        Write-Host "WARN: scheduled task not registered: $($_.Exception.Message)"
    }
}
else {
    Write-Host "Scheduled task: skipped (-SkipWatchdog)"
}

Write-Host "Patched $patched co-author file(s)."
Write-Host "OK — GitHub Desktop can commit without WSL (agent-hooks + ghd-hooks hardened)."
