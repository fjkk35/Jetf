# 建置並平行執行全部測試。網站專案需要 Visual Studio 的 MSBuild，不能只用 dotnet build。
param([string]$Configuration = 'Debug')

$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$msbuild = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { Write-Error '找不到 Visual Studio 的 MSBuild。'; exit 1 }

$names = 'Service.Tests', 'JETFTAX.Tests'
foreach ($name in $names) {
    & $msbuild "$PSScriptRoot\$name\$name.csproj" -restore -m -v:quiet -nologo -clp:ErrorsOnly "-p:Configuration=$Configuration"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

dotnet vstest ($names | ForEach-Object { "$PSScriptRoot\$_\bin\$Configuration\net472\$_.dll" }) --Parallel
exit $LASTEXITCODE
