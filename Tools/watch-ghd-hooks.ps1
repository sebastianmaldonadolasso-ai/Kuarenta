#Requires -Version 5.1
<#
.SYNOPSIS
  Silent durable watcher: re-runs ensure-ghd-hooks when Cursor rewrites hooks.

.DESCRIPTION
  Cursor agents reset core.hooksPath to ~/.cursor/agent-hooks/<id>/ and regenerate
  commit-msg with #!/bin/bash (WSL stub). Logon-only ensure is not enough.

  Hardening vs prior watcher (died with 0xC000013A / Ctrl+C, no restart):
  - Outer forever loop so the process self-respawns its watchers after errors
  - FileSystemWatcher on agent-hooks, .git/config, config.worktree, config.local
  - Poll every 15s: if hooksPath or shebang drifted, repair even if FSW missed it
#>
$ErrorActionPreference = 'Continue'
$ensure = Join-Path $env:USERPROFILE '.kuarenta\ensure-ghd-hooks.ps1'
$repoRoot = 'C:\Users\Randi\Documents\ENGINE\Kuarenta'
$agentRoot = Join-Path $env:USERPROFILE '.cursor\agent-hooks'
$knownAgent = Join-Path $agentRoot 'QzpcVXNlcnNcUmFuZGlcRG9jdW1lbnRzXEVOR0lORVxLdWFyZW50YQ'
$logPath = Join-Path $env:USERPROFILE '.kuarenta\ghd-hooks-watch.log'
$ghdHooksUnix = ((Join-Path $env:USERPROFILE '.kuarenta\ghd-hooks') -replace '\\', '/')
$script:lastRun = [datetime]::MinValue
$script:pending = $false
$script:lastPoll = [datetime]::MinValue

function Write-WatchLog([string]$msg) {
    $line = ('{0:yyyy-MM-dd HH:mm:ss} {1}' -f (Get-Date), $msg)
    try {
        if ((Test-Path -LiteralPath $logPath) -and ((Get-Item -LiteralPath $logPath).Length -gt 512KB)) {
            Move-Item -LiteralPath $logPath -Destination ($logPath + '.old') -Force -ErrorAction SilentlyContinue
        }
        Add-Content -LiteralPath $logPath -Value $line -Encoding UTF8
    } catch { }
}

function Get-RepoHooksPath([string]$root) {
    if (-not $root -or -not (Test-Path -LiteralPath $root)) { return $null }
    try {
        return (& git -C $root config --local --get core.hooksPath 2>$null)
    } catch { return $null }
}

function Test-HooksHealthy {
    $path = Get-RepoHooksPath $repoRoot
    if (-not $path) { return $false }
    $norm = ($path -replace '\\', '/').TrimEnd('/')
    $want = $ghdHooksUnix.TrimEnd('/')
    if ($norm -ne $want) { return $false }

    $cm = Join-Path $knownAgent 'commit-msg'
    if (Test-Path -LiteralPath $cm) {
        $first = Get-Content -LiteralPath $cm -TotalCount 1 -ErrorAction SilentlyContinue
        if ($first -match '#!/bin/bash\s*$') { return $false }
    }
    $co = Join-Path $knownAgent 'commit-msg.cursor.co-author'
    if (Test-Path -LiteralPath $co) {
        $firstCo = Get-Content -LiteralPath $co -TotalCount 1 -ErrorAction SilentlyContinue
        if ($firstCo -match '#!/bin/bash\s*$') { return $false }
    }
    return $true
}

function Invoke-EnsureDebounced([string]$reason) {
    $now = Get-Date
    if (($now - $script:lastRun).TotalSeconds -lt 3) {
        $script:pending = $true
        return
    }
    $script:lastRun = $now
    $script:pending = $false
    if (-not (Test-Path -LiteralPath $ensure)) {
        Write-WatchLog "MISSING ensure script: $ensure"
        return
    }
    Write-WatchLog "Running ensure ($reason)"
    try {
        & powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File $ensure -RepoRoot $repoRoot -SkipWatchdog | Out-Null
        $wt = & git -C $repoRoot worktree list --porcelain 2>$null
        foreach ($line in $wt) {
            if ($line -match '^worktree (.+)$') {
                $p = $Matches[1]
                if ($p -and (Test-Path -LiteralPath $p) -and ($p -ne $repoRoot)) {
                    & powershell.exe -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File $ensure -RepoRoot $p -SkipWatchdog | Out-Null
                }
            }
        }
        $hp = Get-RepoHooksPath $repoRoot
        Write-WatchLog "ensure OK hooksPath=$hp"
    } catch {
        Write-WatchLog ("ensure FAIL: " + $_.Exception.Message)
    }
}

function Register-Watcher([string]$path, [string]$filter, [bool]$subtree) {
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    try {
        $w = New-Object System.IO.FileSystemWatcher
        $w.Path = $path
        $w.Filter = $filter
        $w.IncludeSubdirectories = $subtree
        $w.NotifyFilter = [IO.NotifyFilters]::LastWrite -bor [IO.NotifyFilters]::FileName `
            -bor [IO.NotifyFilters]::Size -bor [IO.NotifyFilters]::CreationTime
        $handler = { $script:pending = $true }
        $null = Register-ObjectEvent -InputObject $w -EventName Changed -Action $handler
        $null = Register-ObjectEvent -InputObject $w -EventName Created -Action $handler
        $null = Register-ObjectEvent -InputObject $w -EventName Renamed -Action $handler
        $null = Register-ObjectEvent -InputObject $w -EventName Deleted -Action $handler
        $w.EnableRaisingEvents = $true
        Write-WatchLog "FSW $path filter=$filter subtree=$subtree"
        return $w
    } catch {
        Write-WatchLog ("FSW FAIL $path : " + $_.Exception.Message)
        return $null
    }
}

function Register-AllWatchers {
    $list = @()
    if (Test-Path -LiteralPath $agentRoot) {
        $list += Register-Watcher $agentRoot '*' $true
    }
    if (Test-Path -LiteralPath $knownAgent) {
        $list += Register-Watcher $knownAgent '*' $false
    }
    $gitDir = Join-Path $repoRoot '.git'
    if (Test-Path -LiteralPath $gitDir) {
        # Plain file or gitdir pointer
        $gitDirFile = Join-Path $repoRoot '.git'
        $resolvedGit = $gitDir
        if ((Get-Item -LiteralPath $gitDirFile).PSIsContainer -eq $false) {
            $raw = (Get-Content -LiteralPath $gitDirFile -Raw -ErrorAction SilentlyContinue)
            if ($raw -match 'gitdir:\s*(.+)') {
                $resolvedGit = $Matches[1].Trim()
                if (-not [IO.Path]::IsPathRooted($resolvedGit)) {
                    $resolvedGit = Join-Path $repoRoot $resolvedGit
                }
            }
        }
        if (Test-Path -LiteralPath $resolvedGit) {
            $list += Register-Watcher $resolvedGit 'config' $false
            $list += Register-Watcher $resolvedGit 'config.worktree' $false
            $list += Register-Watcher $resolvedGit 'config.local' $false
            # worktree private configs live under .git/worktrees/<name>/
            $wtDir = Join-Path $resolvedGit 'worktrees'
            if (Test-Path -LiteralPath $wtDir) {
                $list += Register-Watcher $wtDir 'config.worktree' $true
                $list += Register-Watcher $wtDir 'config' $true
            }
        }
    }
    return @($list | Where-Object { $_ -ne $null })
}

Write-WatchLog 'Watcher start (poll+FSW+restart-loop)'
Invoke-EnsureDebounced 'startup'

while ($true) {
    $watchers = @()
    try {
        $watchers = Register-AllWatchers
        while ($true) {
            Start-Sleep -Seconds 2
            if ($script:pending) {
                Invoke-EnsureDebounced 'fsw-event'
            }
            $now = Get-Date
            if (($now - $script:lastPoll).TotalSeconds -ge 15) {
                $script:lastPoll = $now
                if (-not (Test-HooksHealthy)) {
                    Write-WatchLog 'POLL drift detected'
                    Invoke-EnsureDebounced 'poll-drift'
                }
            }
        }
    } catch {
        Write-WatchLog ("loop FAIL: " + $_.Exception.Message + ' — respawn in 5s')
    } finally {
        foreach ($w in $watchers) {
            try { $w.EnableRaisingEvents = $false; $w.Dispose() } catch { }
        }
        Get-EventSubscriber -ErrorAction SilentlyContinue | Where-Object {
            $_.SourceObject -is [IO.FileSystemWatcher]
        } | ForEach-Object {
            try { Unregister-Event -SubscriptionId $_.SubscriptionId -Force -ErrorAction SilentlyContinue } catch { }
        }
    }
    Start-Sleep -Seconds 5
    Invoke-EnsureDebounced 'respawn'
}
