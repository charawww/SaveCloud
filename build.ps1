param([switch]$Test)
$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
New-Item -Type Directory work,dist -Force | Out-Null
python -B Installer/catalog.py
if ($LASTEXITCODE) { throw 'Invalid game definitions' }
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$zip = 'work\millennium.zip'
if (!(Test-Path $zip)) {
    Invoke-WebRequest 'https://github.com/SteamClientHomebrew/Millennium/releases/download/v3.10.0/millennium-v3.10.0-windows-x86_64.zip' -OutFile $zip -UseBasicParsing
}
if ((Get-FileHash $zip).Hash -ne '068faaed44de255e493bb842c4db0d3b7d87e9fc373091aa342a04ffba7243ef') { throw 'Millennium SHA256 mismatch' }
npm.cmd install --prefix work --no-audit --no-fund --ignore-scripts --no-save @steambrew/starlight@1.1.7
if ($LASTEXITCODE) { throw 'Starlight install failed' }
Push-Location work/Plugin
try {
    & ..\node_modules\@steambrew\starlight\binaries\starlight-win32-x64.exe pack
    if ($LASTEXITCODE) { throw 'Plugin compilation failed' }
} finally { Pop-Location }
function Build-Program {
    param([string[]]$Options)
    & $csc /nologo /codepage:65001 /optimize+ /platform:x64 /win32manifest:SoulsCloud.manifest @Options Core\GameSpec.cs work\Catalog.g.cs
    if ($LASTEXITCODE) { throw 'C# compilation failed' }
}
$setup = @('/r:System.IO.Compression.dll','/r:System.Web.Extensions.dll','/resource:work\millennium.zip,framework','/resource:Millennium-LICENSE.md,license','/resource:work\local.soulscloud.star,plugin','/resource:work\SoulsCloud.exe,launcher','Installer\Setup.cs')
Build-Program @('/target:winexe','/out:work\SoulsCloud.exe','Core\SoulsCloud.cs')
Build-Program (@('/target:winexe','/out:dist\SoulsCloud-Setup.exe') + $setup)
if ($Test) {
    Build-Program @('/define:TEST','/out:work\test.exe','Core\SoulsCloud.cs')
    Build-Program (@('/define:TEST','/out:work\setup-test.exe') + $setup)
    python -B tests/catalog.py
    if ($LASTEXITCODE) { throw 'Catalog tests failed' }
    python tests/sync.py
    if ($LASTEXITCODE) { throw 'Sync tests failed' }
    python tests/install.py
    if ($LASTEXITCODE) { throw 'Installer tests failed' }
}
Get-FileHash dist\SoulsCloud-Setup.exe
