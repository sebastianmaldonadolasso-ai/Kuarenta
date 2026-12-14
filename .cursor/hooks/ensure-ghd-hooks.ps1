# Cursor sessionStart/sessionEnd/stop: restore durable GitHub Desktop hooksPath.
$ErrorActionPreference = "Continue"
try { [void][Console]::In.ReadToEnd() } catch { }
$repoRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$ensure = Join-Path $repoRoot "Tools\ensure-ghd-hooks.ps1"
if (Test-Path -LiteralPath $ensure) {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $ensure 2>&1 | Out-Null
}
Write-Output '{}'
exit 0
