# Cursor sessionStart/sessionEnd/stop: restore durable GitHub Desktop hooksPath.
$ErrorActionPreference = "Continue"
try { [void][Console]::In.ReadToEnd() } catch { }
$homeEnsure = Join-Path $env:USERPROFILE ".kuarenta\ensure-ghd-hooks.ps1"
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$repoEnsure = Join-Path $repoRoot "Tools\ensure-ghd-hooks.ps1"
if (Test-Path -LiteralPath $homeEnsure) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $homeEnsure -RepoRoot $repoRoot.Path 2>&1 | Out-Null
} elseif (Test-Path -LiteralPath $repoEnsure) {
    Copy-Item -LiteralPath $repoEnsure -Destination $homeEnsure -Force -ErrorAction SilentlyContinue
    & powershell -NoProfile -ExecutionPolicy Bypass -File $repoEnsure -RepoRoot $repoRoot.Path 2>&1 | Out-Null
}
Write-Output '{}'
exit 0
