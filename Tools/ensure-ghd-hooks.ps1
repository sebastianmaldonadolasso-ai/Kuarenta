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
  5) Registers a per-user Scheduled Task that re-applies every 5 min + at logon

  Safe to re-run. Does not stage/commit repo working tree files.
#>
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

function Install-ScheduledWatchdog([string]$scriptPath) {
    $taskName = 'KuarentaEnsureGhdHooks'
    $arg = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$scriptPath`" -RepoRoot `"C:\Users\Randi\Documents\ENGINE\Kuarenta`""
    $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $arg
    # RepetitionDuration must be finite for schtasks XML (MaxValue is rejected).
    $rep = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) `
        -RepetitionInterval (New-TimeSpan -Minutes 5) `
        -RepetitionDuration (New-TimeSpan -Days 3650)
    $triggers = @(
        (New-ScheduledTaskTrigger -AtLogOn -User $env:USERNAME),
        $rep
    )
    $settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -MultipleInstances IgnoreNew
    $principal = New-ScheduledTaskPrincipal -UserId $env:USERNAME -LogonType Interactive -RunLevel Limited
    Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $triggers -Settings $settings -Principal $principal -Force | Out-Null
    Write-Host "Scheduled task: $taskName (logon + every 5 min)"
}

# --- resolve repo ---
$repoRoot = $null
if ($args -contains '-RepoRoot') {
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
    Write-Host "No Kuarenta git repo found; only writing ghd-hooks + watchdog."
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
if ($repoRoot) {
    Push-Location $repoRoot
    try {
        git config --local core.hooksPath $ghdHooksUnix
        Write-Host "hooksPath => $(git config --local --get core.hooksPath)"
    } finally { Pop-Location }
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
    'Watchdog: Scheduled Task KuarentaEnsureGhdHooks'
    'Manual: powershell -File $env:USERPROFILE\.kuarenta\ensure-ghd-hooks.ps1'
)
Write-Utf8NoBom (Join-Path $ghdHooks 'README.txt') $readme

$self = Join-Path $env:USERPROFILE '.kuarenta\ensure-ghd-hooks.ps1'
# Keep home copy current if invoked from elsewhere
if ($PSCommandPath -and ($PSCommandPath -ne $self)) {
    Copy-Item -LiteralPath $PSCommandPath -Destination $self -Force
}

try {
    Install-ScheduledWatchdog $self
} catch {
    Write-Host "WARN: scheduled task not registered: $($_.Exception.Message)"
}

Write-Host "Patched $patched co-author file(s)."
Write-Host "OK — GitHub Desktop can commit without WSL (agent-hooks + ghd-hooks hardened)."
