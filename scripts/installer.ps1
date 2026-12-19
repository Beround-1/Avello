# Run with PowerShell 7 after package.ps1
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$version = ([xml](Get-Content Avello.csproj -Raw)).Project.PropertyGroup.Version
if ((Get-Item publish/Avello.exe).VersionInfo.ProductVersion -ne $version) { throw 'Rebuild Avello first' }
$runtime = 'publish/WebView2Setup.exe'
Invoke-WebRequest 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' -OutFile $runtime
$auth = Get-AuthenticodeSignature $runtime
if ($auth.Status -ne 'Valid' -or $auth.SignerCertificate.Subject -notmatch '^CN=Microsoft Corporation,') {
    throw 'Invalid WebView2 bootstrapper signature'
}
'Avello' | Set-Content publish/Avello.installed
$compiler = "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
if (!(Test-Path $compiler)) { $compiler = 'ISCC.exe' }
& $compiler /Q "$PSScriptRoot\Avello.iss"
if ($LASTEXITCODE) { throw 'Installer build failed' }
$hash = (Get-FileHash publish/AvelloSetup.exe).Hash
$keys = [Security.Cryptography.RSA]::Create()
try {
    $protected = [IO.File]::ReadAllBytes((Join-Path ([Environment]::GetFolderPath('Desktop')) 'Server_and_GitHub_Access/avello-updates.dpapi'))
    $secret = [Security.Cryptography.ProtectedData]::Unprotect($protected,$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
    $keys.ImportPkcs8PrivateKey($secret,[ref]$null)
    $public = [Convert]::ToBase64String($keys.ExportSubjectPublicKeyInfo())
    if (!(Get-Content Updates.cs -Raw).Contains($public)) { throw 'Wrong signing key' }
    $signature = [Convert]::ToBase64String($keys.SignData([Text.Encoding]::UTF8.GetBytes("Avello|$version|$hash"),'SHA256',[Security.Cryptography.RSASignaturePadding]::Pss))
} finally {
    if ($secret) { [Array]::Clear($secret,0,$secret.Length) }
    $keys.Dispose()
}
$site = "publish/site-$version"
$release = "$site/releases/$version"
New-Item -ItemType Directory -Path $release -Force | Out-Null
Copy-Item publish/AvelloSetup.exe $release
"$hash  AvelloSetup.exe" | Set-Content "$release/SHA256SUMS.txt" -Encoding ascii
@{version=$version; sha256=$hash; signature=$signature} | ConvertTo-Json | Set-Content "$site/latest.json"
$size = [Math]::Round((Get-Item publish/AvelloSetup.exe).Length/1MB,1).ToString('0.0',[cultureinfo]'ru-RU')
(Get-Content scripts/download.html -Raw).Replace('VERSION',$version).Replace('SIZE',$size).Replace('HASH',$hash) | Set-Content "$site/index.html"
Copy-Item ui/avello.png,ui/Manrope.ttf,ui/OFL.txt,docs/images/normal.jpg,docs/images/sakura.jpg,docs/images/midnight.jpg $site
Get-FileHash publish/Avello.exe,publish/Avello-source.zip,publish/AvelloSetup.exe | ForEach-Object {
    $_.Hash + '  ' + [IO.Path]::GetFileName($_.Path)
} | Set-Content publish/SHA256SUMS.txt -Encoding ascii
Write-Output "Ready: $site"
