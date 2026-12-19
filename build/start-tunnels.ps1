param(
  [string]$KeyFile = (Join-Path $HOME '.ssh/id_ed25519_ci_tunnel')
)

$ErrorActionPreference = 'Stop'

$privateKey = $env:CI_TUNNEL_SSH_KEY
$useEnvKey = -not [string]::IsNullOrWhiteSpace($privateKey)
if (-not $useEnvKey -and -not (Test-Path -LiteralPath $KeyFile -PathType Leaf)) {
  throw "Set CI_TUNNEL_SSH_KEY or provide an SSH private key at '$KeyFile' to start DB SSH tunnels."
}

$stateDir = if ($env:RUNNER_TEMP) {
  Join-Path $env:RUNNER_TEMP 'fclex-db-tunnels'
} else {
  Join-Path ([System.IO.Path]::GetTempPath()) 'fclex-db-tunnels'
}

if (Test-Path -LiteralPath $stateDir) {
  Remove-Item -LiteralPath $stateDir -Recurse -Force
}
New-Item -ItemType Directory -Path $stateDir -Force | Out-Null

$utf8NoBom = [System.Text.UTF8Encoding]::new($false)
$knownHostsPath = Join-Path $stateDir 'known_hosts'
$pidFilePath = Join-Path $stateDir 'pids.txt'

if ($useEnvKey) {
  $keyPath = Join-Path $stateDir 'id_ed25519_ci_tunnel'
  $normalizedKey = ($privateKey -replace "`r`n", "`n").TrimEnd("`n") + "`n"
  [System.IO.File]::WriteAllText($keyPath, $normalizedKey, $utf8NoBom)

  if ($IsWindows) {
    $currentUser = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    & icacls $keyPath /inheritance:r /grant:r "${currentUser}:R" | Out-Null
    if ($LASTEXITCODE -ne 0) {
      throw "Failed to set private key ACLs on $keyPath"
    }
  } else {
    & chmod 600 $keyPath
    if ($LASTEXITCODE -ne 0) {
      throw "Failed to chmod 600 $keyPath"
    }
  }
} else {
  $keyPath = [System.IO.Path]::GetFullPath($KeyFile)
}

$knownHosts = @(
  '[192.236.247.11]:38648 ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIKsv+dEZg+07zk1F0pgVQ3jNrFUKLtm2n0AztUCdqx7+'
  '[192.227.229.58]:38648 ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIAqSsSSXCn+on0snMqSianqHLxDAp0niXZ7gC+9MAZFf'
  '[186.241.106.217]:38648 ssh-ed25519 AAAAC3NzaC1lZDI1NTE5AAAAIJizk87bMluqbk/BM4VI2Hg0Oj6gxFaz+jHeuU+y63LK'
) -join "`n"
[System.IO.File]::WriteAllText($knownHostsPath, $knownHosts + "`n", $utf8NoBom)

$tunnels = @(
  @{
    Name = 'la'
    Host = '192.236.247.11'
    Ports = @(65432, 63306, 9092)
  },
  @{
    Name = 'ny'
    Host = '192.227.229.58'
    Ports = @(61433, 56379, 5672)
  },
  @{
    Name = 'pa'
    Host = '186.241.106.217'
    Ports = @(1521)
  }
)

$pids = [System.Collections.Generic.List[int]]::new()
$errLogs = [System.Collections.Generic.List[string]]::new()

foreach ($t in $tunnels) {
  $sshArgs = [System.Collections.Generic.List[string]]::new()
  $sshArgs.AddRange([string[]]@(
    '-N',
    '-i', $keyPath,
    '-p', '38648',
    '-o', 'BatchMode=yes',
    '-o', 'StrictHostKeyChecking=yes',
    '-o', "UserKnownHostsFile=$knownHostsPath",
    '-o', 'ServerAliveInterval=30',
    '-o', 'ServerAliveCountMax=3',
    '-o', 'ExitOnForwardFailure=yes',
    '-o', 'ConnectTimeout=15'
  ))
  foreach ($p in $t.Ports) {
    $sshArgs.Add('-L')
    $sshArgs.Add("127.0.0.1:${p}:127.0.0.1:${p}")
  }
  $sshArgs.Add("ci-tunnel@$($t.Host)")

  $errLog = Join-Path $stateDir "ssh-$($t.Name).err"
  $errLogs.Add($errLog)

  if ($IsWindows) {
    $proc = Start-Process -FilePath 'ssh' -ArgumentList $sshArgs -RedirectStandardError $errLog -WindowStyle Hidden -PassThru
  } else {
    $proc = Start-Process -FilePath 'ssh' -ArgumentList $sshArgs -RedirectStandardError $errLog -NoNewWindow -PassThru
  }
  $pids.Add($proc.Id)
  Write-Output "Started SSH tunnel '$($t.Name)' (PID $($proc.Id)) -> $($t.Host) ports $($t.Ports -join ',')"
}

[System.IO.File]::WriteAllText($pidFilePath, ($pids -join "`n") + "`n", $utf8NoBom)

$allPorts = $tunnels | ForEach-Object { $_.Ports }
$deadline = (Get-Date).AddSeconds(30)
$pending = [System.Collections.Generic.HashSet[int]]::new([int[]]$allPorts)

while ($pending.Count -gt 0 -and (Get-Date) -lt $deadline) {
  foreach ($p in @($pending)) {
    $tcp = [System.Net.Sockets.TcpClient]::new()
    try {
      $ar = $tcp.BeginConnect('127.0.0.1', $p, $null, $null)
      if ($ar.AsyncWaitHandle.WaitOne(500) -and $tcp.Connected) {
        $tcp.EndConnect($ar)
        [void]$pending.Remove($p)
      }
    } catch {
      # Retry until deadline
    } finally {
      $tcp.Dispose()
    }
  }
  if ($pending.Count -gt 0) {
    Start-Sleep -Milliseconds 300
  }
}

if ($pending.Count -gt 0) {
  foreach ($log in $errLogs) {
    if (Test-Path -LiteralPath $log) {
      Write-Warning "=== $(Split-Path -Leaf $log) ==="
      Get-Content -LiteralPath $log | Write-Warning
    }
  }
  throw "Timed out waiting for forwarded DB ports on 127.0.0.1: $(($pending | Sort-Object) -join ', ')"
}

Write-Output "All DB SSH tunnel ports ready on 127.0.0.1: $(($allPorts | Sort-Object) -join ', ')"
