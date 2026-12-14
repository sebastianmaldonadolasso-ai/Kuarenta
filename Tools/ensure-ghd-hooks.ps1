#Requires -Version 5.1
<#
.SYNOPSIS
  Durable Git hooks for GitHub Desktop on Windows without WSL.

.DESCRIPTION
  Cursor agents rewrite local core.hooksPath to ~/.cursor/agent-hooks/<id>/ and
  regenerate commit-msg / prepare-commit-msg with shebang #!/bin/bash.
  GitHub Desktop's embedded Git has no bash.exe, so Windows resolves bash to
  System32\bash.exe (WSL stub) → "no tiene distribuciones instaladas".

  This script:
  1) Writes ~/.kuarenta/ghd-hooks wrappers with absolute Git-for-Windows shebang
  2) Sets core.hooksPath (local) to that durable folder (outside Cursor)
  3) Patches Cursor agent-hooks shebangs in place (defense if path is reset)

  Safe to re-run after every agent session. Does not stage or commit repo files.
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

function Patch-ShebangInFile([string]$file, [string]$shShebang, [string]$bashShebang) {
    if (-not (Test-Path -LiteralPath $file)) { return $false }
    $raw = [System.IO.File]::ReadAllText($file)
    $orig = $raw
    $useBash = ($file -match '\.cursor\.co-author$') -or ($raw -match 'CO_AUTHORS=\(')
    $target = if ($useBash) { $bashShebang } else { $shShebang }
    $raw = [regex]::Replace($raw, '(?m)^#!/bin/bash\s*$', $target)
    $raw = [regex]::Replace($raw, '(?m)^#!/usr/bin/env bash\s*$', $target)
    $raw = [regex]::Replace($raw, '(?m)^#!/bin/sh\s*$', $shShebang)
    $raw = [regex]::Replace($raw, '(?m)^#!/usr/bin/env sh\s*$', $shShebang)
    if ($raw -eq $orig) { return $false }
    $utf8 = New-Object System.Text.UTF8Encoding $false
    [System.IO.File]::WriteAllText($file, $raw, $utf8)
    return $true
}

$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $repoRoot

$gitSh = Resolve-GitExe @('sh.exe')
$gitBash = Resolve-GitExe @('bash.exe')
$shShebang = Get-Shebang $gitSh -PreferPrograTilde
$bashShebang = Get-Shebang $gitBash -PreferPrograTilde
$gitBashUnix = ($gitBash -replace '\\', '/')

$knownAgent = Join-Path $env:USERPROFILE '.cursor\agent-hooks\QzpcVXNlcnNcUmFuZGlcRG9jdW1lbnRzXEVOR0lORVxLdWFyZW50YQ'
$agentHooks = $null
$current = git config --local --get core.hooksPath 2>$null
if ($current -and ($current -match '[/\\]\.cursor[/\\]agent-hooks[/\\]')) {
    $agentHooks = $current -replace '/', '\'
}
if (-not $agentHooks -or -not (Test-Path -LiteralPath $agentHooks)) {
    $agentHooks = $knownAgent
}
$agentHooksUnix = ((Resolve-Path -LiteralPath $agentHooks).Path) -replace '\\', '/'

$ghdHooks = Join-Path $env:USERPROFILE '.kuarenta\ghd-hooks'
New-Item -ItemType Directory -Force -Path $ghdHooks | Out-Null

foreach ($name in @('commit-msg', 'prepare-commit-msg')) {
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
    Write-Utf8NoBom (Join-Path $ghdHooks $name) $lines
}

$readme = @(
    'Kuarenta GitHub Desktop hooks (durable)'
    '======================================='
    ("Generated: {0} America/Toronto" -f (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
    ''
    "core.hooksPath (local) => $ghdHooks"
    "Cursor agent-hooks     => $agentHooks"
    "Shebang sh:   $shShebang"
    "Shebang bash: $bashShebang (co-author only)"
    ''
    'Re-run after Cursor agents:'
    '  powershell -File Tools/ensure-ghd-hooks.ps1'
)
Write-Utf8NoBom (Join-Path $ghdHooks 'README.txt') $readme

# Primary: durable hooksPath outside Cursor regeneration
$ghdHooksUnix = ($ghdHooks -replace '\\', '/')
git config --local core.hooksPath $ghdHooksUnix

# Defense: patch Cursor-managed hooks if agents reset hooksPath back
$patched = 0
if (Test-Path -LiteralPath $agentHooks) {
    Get-ChildItem -LiteralPath $agentHooks -File | ForEach-Object {
        if (Patch-ShebangInFile $_.FullName $shShebang $bashShebang) {
            $patched++
            Write-Host "Patched shebang: $($_.Name)"
        }
    }
}

Write-Host "hooksPath => $(git config --local --get core.hooksPath)"
Write-Host "Patched $patched agent-hook file(s)."
Write-Host "OK — GitHub Desktop can commit without WSL."
