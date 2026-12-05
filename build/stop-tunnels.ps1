$ErrorActionPreference = 'Continue'

$stateDir = if ($env:RUNNER_TEMP) {
  Join-Path $env:RUNNER_TEMP 'fclex-db-tunnels'
} else {
  Join-Path ([System.IO.Path]::GetTempPath()) 'fclex-db-tunnels'
}

$pidFilePath = Join-Path $stateDir 'pids.txt'
if (Test-Path -LiteralPath $pidFilePath) {
  foreach ($line in Get-Content -LiteralPath $pidFilePath) {
    $trimmed = $line.Trim()
    if ($trimmed -match '^\d+$') {
      $tunnelPid = [int]$trimmed
      try {
        Stop-Process -Id $tunnelPid -Force -ErrorAction SilentlyContinue
        Write-Output "Stopped SSH tunnel PID $tunnelPid"
      } catch {
        # Ignore already exited process
      }
    }
  }
}

if (Test-Path -LiteralPath $stateDir) {
  Remove-Item -LiteralPath $stateDir -Recurse -Force -ErrorAction SilentlyContinue
}
