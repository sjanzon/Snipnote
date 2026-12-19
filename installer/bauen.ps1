# Builds the installer into installer\out. The version comes from Snipnote.csproj.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'src\Snipnote\Snipnote.csproj'
$out = Join-Path $PSScriptRoot 'out'
$app = Join-Path $out 'app'

$version = ([xml](Get-Content $project -Raw -Encoding UTF8)).SelectSingleNode('//Version').InnerText
$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { Write-Output 'FEHLER: Inno Setup fehlt (winget install JRSoftware.InnoSetup --scope user)'; exit 1 }

# Leftovers of an older version must not end up in the installer
if (Test-Path $app) { Remove-Item $app -Recurse -Force }

# .NET is included so that Snipnote also runs on machines without .NET
& 'C:\Program Files\dotnet\dotnet.exe' publish $project -c Release -r win-x64 --self-contained true `
    -p:PublishReadyToRun=true -p:DebugType=none -p:SatelliteResourceLanguages=de -o $app -v q --nologo
if ($LASTEXITCODE -ne 0) { Write-Output 'FEHLER: Build gescheitert.'; exit 1 }

# The license texts of Snipnote and of the included .NET have to be passed on with the program
$licenses = Join-Path $app 'licenses'
New-Item -ItemType Directory -Force $licenses | Out-Null
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $app 'LICENSE.txt')
Copy-Item 'C:\Program Files\dotnet\LICENSE.txt' (Join-Path $licenses 'dotnet-LICENSE.txt')
Copy-Item 'C:\Program Files\dotnet\ThirdPartyNotices.txt' (Join-Path $licenses 'dotnet-ThirdPartyNotices.txt')

& $iscc /Qp "/DAppVersion=$version" (Join-Path $PSScriptRoot 'Snipnote.iss')
if ($LASTEXITCODE -ne 0) { Write-Output 'FEHLER: Inno Setup gescheitert.'; exit 1 }

$setup = Get-Item (Join-Path $out "Snipnote-Setup-$version.exe")
Write-Output ('Fertig: {0} ({1:N0} MB)' -f $setup.FullName, ($setup.Length / 1MB))
