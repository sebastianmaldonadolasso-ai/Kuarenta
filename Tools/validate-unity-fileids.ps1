# Validates Unity YAML local fileIDs fit in signed int64 and synthetic IDs are defined.
# Usage: powershell -File Tools/validate-unity-fileids.ps1 [path...]
param(
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]] $Paths
)

$ErrorActionPreference = "Stop"
$max = [Int64]::MaxValue
$min = [Int64]::MinValue
$root = Split-Path $PSScriptRoot -Parent
if (-not $Paths -or $Paths.Count -eq 0) {
    $Paths = @(
        "Assets/Malandro/Prefabs/Combat/MatchCanvas.prefab",
        "Assets/Malandro/Prefabs/Combat/SuperCaidaBanner.prefab",
        "Assets/Scenes/MalandroMatch.unity"
    )
}

$failed = $false
foreach ($rel in $Paths) {
    $full = Join-Path $root $rel
    if (-not (Test-Path $full)) {
        Write-Host "MISSING $rel"
        $failed = $true
        continue
    }
    $text = [IO.File]::ReadAllText($full)
    $defined = New-Object 'System.Collections.Generic.HashSet[string]'
    $overflow = New-Object System.Collections.Generic.List[string]
    [regex]::Matches($text, '^--- !u!\d+ &(-?\d+)', 'Multiline') | ForEach-Object {
        [void]$defined.Add($_.Groups[1].Value)
    }
    $ids = [regex]::Matches($text, '(?:^|&|fileID:\s*)(-?\d+)', 'Multiline') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique
    foreach ($id in $ids) {
        if ($id -eq '0') { continue }
        try {
            $n = [bigint]$id
            if ($n -gt $max -or $n -lt $min) { $overflow.Add($id) }
        } catch {
            $overflow.Add($id)
        }
    }
    $missing = @()
    # Solo refs locales {fileID: N} sin guid (los de PrefabInstance anidado apuntan a otro asset).
    foreach ($m in [regex]::Matches($text, '\{fileID:\s*(-?\d+)(?=[^}]*\})')) {
        $lineStart = $text.LastIndexOf("`n", $m.Index) + 1
        $lineEnd = $text.IndexOf("`n", $m.Index)
        if ($lineEnd -lt 0) { $lineEnd = $text.Length }
        $line = $text.Substring($lineStart, $lineEnd - $lineStart)
        if ($line -match 'guid:') { continue }
        $r = $m.Groups[1].Value
        if ($r -eq '0') { continue }
        if ($r.StartsWith('8101') -or $r.StartsWith('8102') -or $r.StartsWith('9201') -or $r.StartsWith('9301') -or $r.StartsWith('7201') -or $r.StartsWith('9101')) {
            if (-not $defined.Contains($r)) { $missing += $r }
        }
    }
    $missing = $missing | Sort-Object -Unique
    Write-Host ("{0}: ids={1} overflow={2} missingSynthetic={3}" -f $rel, $ids.Count, $overflow.Count, $missing.Count)
    if ($overflow.Count -gt 0) {
        $failed = $true
        $overflow | ForEach-Object { Write-Host "  OVERFLOW $_" }
    }
    if ($missing.Count -gt 0) {
        $failed = $true
        $missing | Sort-Object -Unique | ForEach-Object { Write-Host "  MISSING $_" }
    }
}

if ($failed) { exit 1 }
Write-Host "OK"
exit 0
