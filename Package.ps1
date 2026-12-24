$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot 'src'
$build = Join-Path $src 'bin\Release\net48'
$version = ([xml](Get-Content "$src\WindowShelf.csproj" -Raw)).Project.PropertyGroup.Version
$stage = Join-Path $PSScriptRoot "artifacts\stage-$([guid]::NewGuid())\WindowShelf"
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$assets = Get-Content "$src\obj\project.assets.json" -Raw | ConvertFrom-Json
$package = $assets.libraries.PSObject.Properties | Where-Object Name -Like 'Microsoft.Web.WebView2/*' | Select-Object -First 1
$base = $assets.packageFolders.PSObject.Properties.Name | Where-Object { Test-Path (Join-Path $_ $package.Value.path) } | Select-Object -First 1
$sdk = Join-Path $base $package.Value.path
# Explicit allowlist keeps developer profiles and debug symbols out of releases.
foreach ($name in 'WindowShelf.exe','WindowShelf.exe.config','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll') {
    Copy-Item -LiteralPath "$build\$name" -Destination $stage
}
$notices = Join-Path $stage 'ThirdParty'
New-Item -ItemType Directory -Path $notices | Out-Null
foreach ($name in 'LICENSE.txt','NOTICE.txt') {
    Copy-Item -LiteralPath "$sdk\$name" -Destination "$notices\WebView2-$name"
}
$zip = "$PSScriptRoot\artifacts\WindowShelf-$version-win-x64.zip"
Compress-Archive -LiteralPath $stage -DestinationPath $zip -Force
Get-FileHash $zip
