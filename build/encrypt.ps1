$rootDir = [io.path]::combine($PSScriptRoot, "..")
$settingsDir = [io.path]::combine($rootDir, "test", "FclEx.Core.Tests")
$encryptedPath = [io.path]::combine($settingsDir, "appsettings.encrypted.json")
$decryptedPath = [io.path]::combine($settingsDir, "appsettings.decrypted.json")

$sopsConfigPath = [io.path]::combine($PSScriptRoot, ".sops.yaml")
$content = sops --config $sopsConfigPath -e --indent 2 $decryptedPath | Out-String
if ($LASTEXITCODE -ne 0) {
  throw "Failed to encrypt $decryptedPath"
}

[System.IO.File]::WriteAllText($encryptedPath, $content, [System.Text.UTF8Encoding]::new($false))