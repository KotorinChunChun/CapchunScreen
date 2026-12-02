param([string]$RecordVersion)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$projectPath = Join-Path $projectRoot 'src/CapchunScreen/CapchunScreen.csproj'
$current = ([xml](Get-Content -LiteralPath $projectPath -Raw)).Project.PropertyGroup.Version
if (-not $RecordVersion) { $RecordVersion = 'v' + $current }
if ($RecordVersion -cnotmatch '\Av\d+\.\d+\.\d+(?:\.[1-9]\d*)?\z') { throw '記録先の版はvX.Y.ZまたはvX.Y.Z.Nで指定してください。' }
$run = Join-Path $projectRoot "dev/history/$RecordVersion/logs/corrected-release-$([DateTime]::Now.ToString('yyyyMMdd-HHmmss-fff'))"
New-Item -ItemType Directory -Path $run | Out-Null
$definitionPath = Join-Path $projectRoot 'tool.json'
$definitionHash = (Get-FileHash -LiteralPath $definitionPath).Hash
$projectHash = (Get-FileHash -LiteralPath $projectPath).Hash
$definition = Get-Content -LiteralPath $definitionPath -Raw | ConvertFrom-Json
if ($definition.version -cne $current -or $definition.id -cne 'capchun-screen' -or
    $definition.appId -cne 'KotorinToys.CapchunScreen' -or $definition.name -cne 'CapchunWindow') { throw '現行版の製品定義が一致しません。' }
$parsed = [version]$current
$firstCorrection = [version]::new($parsed.Major, $parsed.Minor, $parsed.Build, [Math]::Max(0, $parsed.Revision) + 1)
$secondCorrection = [version]::new($parsed.Major, $parsed.Minor, $parsed.Build, $firstCorrection.Revision + 1)
$distributionScript = Join-Path (Split-Path (Split-Path $projectRoot -Parent) -Parent) 'dev/scripts/distribution-products.ps1'
if (Test-Path -LiteralPath $distributionScript) { . $distributionScript }

foreach ($version in @($current, $firstCorrection.ToString(4), $secondCorrection.ToString(4))) {
    $artifacts = Join-Path $run "build-$version"
    dotnet build (Join-Path $projectRoot 'tests/CapchunScreen.Tests/CapchunScreen.Tests.csproj') -c Debug --artifacts-path $artifacts "-p:Version=$version" -p:UseSharedCompilation=false -m:1 -nr:false |
        Tee-Object -FilePath (Join-Path $run "build-$version.log") | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "隔離ビルドに失敗しました: $version" }
    $tests = Join-Path $artifacts 'bin/CapchunScreen.Tests/debug/CapchunScreen.Tests.exe'
    & $tests --version-tests --expected-version $version --output (Join-Path $run 'shared-settings') |
        Tee-Object -FilePath (Join-Path $run "test-$version.log") | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "版の試験に失敗しました: $version" }
    $manifest = Join-Path $artifacts 'obj/CapchunScreen/debug/CapchunScreen.manifest'
    $identity = ([xml](Get-Content -LiteralPath $manifest -Raw)).assembly.assemblyIdentity
    $numeric = [version]$version
    $expectedManifestVersion = [version]::new($numeric.Major, $numeric.Minor, $numeric.Build, [Math]::Max(0, $numeric.Revision))
    if ([version]$identity.version -ne $expectedManifestVersion) {
        throw "マニフェストの版が一致しません: $version"
    }
    $fixture = Join-Path $run "payload-$version"
    New-Item -ItemType Directory -Path $fixture | Out-Null
    $packageDefinition = $definition.PSObject.Copy()
    $packageDefinition.version = $version
    $packageDefinition | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $fixture 'tool.json') -Encoding utf8
    $exe = Join-Path $artifacts 'bin/CapchunScreen.Tests/debug/CapchunWindow.exe'
    Copy-Item -LiteralPath $exe -Destination $fixture
    $package = [ordered]@{
        id = $definition.id
        name = $definition.name
        version = $version
        appId = $definition.appId
        file = "CapchunWindow-$version-setup.exe"
        distributionStatus = 'unpublished'
        payloadSha256 = (Get-FileHash -LiteralPath $exe).Hash
    }
    $package | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $fixture 'packages.json') -Encoding utf8
    $savedDefinition = Get-Content -LiteralPath (Join-Path $fixture 'tool.json') -Raw | ConvertFrom-Json
    $savedPackage = Get-Content -LiteralPath (Join-Path $fixture 'packages.json') -Raw | ConvertFrom-Json
    if ($savedDefinition.version -cne $version -or $savedPackage.version -cne $version -or
        $savedPackage.appId -cne $definition.appId -or $savedDefinition.appId -cne $definition.appId -or
        $savedPackage.file -cne "CapchunWindow-$version-setup.exe") { throw '隔離製品定義と配布台帳が一致しません。' }
    if (Test-Path -LiteralPath $distributionScript) {
        $info = [Diagnostics.FileVersionInfo]::GetVersionInfo((Join-Path $fixture 'CapchunWindow.exe'))
        if (!(Test-DistributionVersion $version) -or (Get-DistributionFileVersion $info) -cne $version) {
            throw '親の配布スクリプトによる実EXEの版照合が一致しません。'
        }
        Write-Output "PASS 親の配布スクリプトによる${version}の実EXE照合"
    }
    Write-Output "PASS 版${version}のマニフェストと隔離製品定義・配布台帳"
}
if ($definitionHash -cne (Get-FileHash -LiteralPath $definitionPath).Hash -or
    $projectHash -cne (Get-FileHash -LiteralPath $projectPath).Hash) { throw '現行版の定義が変更されました。' }
Write-Output "検証結果: $run"
