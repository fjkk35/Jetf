# 建置並平行執行全部測試。Configuration 可用 Debug 或 Test；Release 會啟動排程，不可用於測試。
param([ValidateSet('Debug', 'Test')][string]$Configuration = 'Debug')

$names = 'Service.Tests', 'JETFTAX.Tests', 'JetfData.Tests'
foreach ($name in $names) {
    dotnet build "$PSScriptRoot\$name\$name.csproj" -c $Configuration -v quiet --nologo '-clp:ErrorsOnly;NoSummary'
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

dotnet vstest ($names | ForEach-Object { "$PSScriptRoot\$_\bin\$Configuration\net10.0\$_.dll" }) --Parallel
exit $LASTEXITCODE
