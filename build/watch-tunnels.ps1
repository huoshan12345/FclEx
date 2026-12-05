$ErrorActionPreference = 'Continue'

$sshDir = Join-Path $env:USERPROFILE '.ssh'
$keyPath = Join-Path $sshDir 'id_ed25519_ci_tunnel'
$knownHostsPath = Join-Path $sshDir 'known_hosts_ci_tunnel'

if (-not (Test-Path -LiteralPath $keyPath)) {
  throw "Tunnel key not found: $keyPath"
}

$tunnels = @(
  @{ Name = 'la'; Host = '192.236.247.11'; Ports = @(5432, 3306, 9092) },
  @{ Name = 'ny'; Host = '192.227.229.58'; Ports = @(1433, 6379, 5672) },
  @{ Name = 'pa'; Host = '186.241.106.217'; Ports = @(1521) }
)

$procs = @{}

function Start-Tunnel($t) {
  $args = [System.Collections.Generic.List[string]]::new()
  $args.AddRange([string[]]@(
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
    $args.Add('-L')
    $args.Add("127.0.0.1:${p}:127.0.0.1:${p}")
  }
  $args.Add("ci-tunnel@$($t.Host)")
  return Start-Process -FilePath 'ssh.exe' -ArgumentList $args -WindowStyle Hidden -PassThru
}

try {
  while ($true) {
    foreach ($t in $tunnels) {
      $p = $procs[$t.Name]
      if ($null -eq $p -or $p.HasExited) {
        $procs[$t.Name] = Start-Tunnel $t
      }
    }
    Start-Sleep -Seconds 5
  }
} finally {
  foreach ($p in $procs.Values) {
    if ($p -and -not $p.HasExited) {
      Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
    }
  }
}
