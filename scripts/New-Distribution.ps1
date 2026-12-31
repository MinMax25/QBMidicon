#Requires -Version 7.0
<#
.SYNOPSIS
    QBMidicon の配布ZIP（本体）を生成して検証する。

.DESCRIPTION
    コミット済みの HEAD を出力先へ展開し、空のパッケージフォルダーへ復元して
    Release build / publish（Windows x64・フレームワーク依存）を行う。
    構成、音色定義、第三者通知、国旗画像、ガイドの参照、非公開情報の混入を検査し、
    ZIPとSHA-256一覧を出力する。push や Release の公開は行わない。
    ZIPは全検査に合格した場合だけ出力先の直下に置く。

    出力先は存在しないフォルダーを指定する。既存の資産は上書きも削除もしない。
    build-info.json はビルド元のコミットを含むローカル確認用で、配布しない。

    SHA256SUMS.txt は UTF-8（BOMなし）、改行LFで出力する。

.PARAMETER OutputDirectory
    出力先。リポジトリと、他のGit作業ツリーの外に指定する。

.PARAMETER ForbiddenText
    成果物に含まれてはならない追加の文字列（非公開リポジトリ名など）。

.PARAMETER PackageSource
    NuGetの復元元。

.EXAMPLE
    pwsh -File scripts\New-Distribution.ps1 -OutputDirectory D:\dist\QBMidicon-candidate
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string]$OutputDirectory,

    [string[]]$ForbiddenText = @(),

    [string]$PackageSource = 'https://api.nuget.org/v3/index.json'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
Add-Type -AssemblyName System.IO.Compression.FileSystem

$Runtime = 'win-x64'
$ManualPageCount = 11

function Assert-That([bool]$Condition, [string]$Message) {
    if (-not $Condition) {
        throw "検証に失敗しました: $Message"
    }
}

function Get-RelativeFiles([string]$Root) {
    @(Get-ChildItem -LiteralPath $Root -Recurse -File -Force |
        ForEach-Object { [IO.Path]::GetRelativePath($Root, $_.FullName).Replace('\', '/') } |
        Sort-Object)
}

function Get-Sha256([string]$Path) {
    (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Copy-Tree([string]$Source, [string]$Destination) {
    foreach ($relative in Get-RelativeFiles $Source) {
        $target = Join-Path $Destination $relative
        $null = New-Item -ItemType Directory -Force -Path (Split-Path $target)
        [IO.File]::Copy((Join-Path $Source $relative), $target, $false)
    }
}

function Get-FlagRecords([string]$Path) {
    $text = Get-Content -LiteralPath $Path -Raw
    $records = @{}
    foreach ($match in [regex]::Matches($text, '(?m)^- (\S+\.png)\r?\n\s+https://\S+\r?\n\s+([0-9a-f]{64})\r?$')) {
        $records[$match.Groups[1].Value] = $match.Groups[2].Value
    }
    $records
}

# ---- 入力と出力先の確認 ----

$repository = [IO.Path]::GetFullPath((git -C $PSScriptRoot rev-parse --show-toplevel))
Assert-That (-not (git -C $repository status --porcelain)) '未コミットの変更があります。配布候補はコミット済みの内容から作成します。'
$commit = git -C $repository rev-parse HEAD

$output = [IO.Path]::GetFullPath($OutputDirectory, (Get-Location).ProviderPath).TrimEnd('\')
Assert-That (-not (Test-Path -LiteralPath $output)) "出力先が既に存在します: $output"
Assert-That (-not ($output + '\').StartsWith($repository + '\', [StringComparison]::OrdinalIgnoreCase)) '出力先はリポジトリの外に指定してください。'
Assert-That (Test-Path -LiteralPath (Split-Path $output) -PathType Container) "出力先の親フォルダーがありません: $(Split-Path $output)"
for ($parent = Split-Path $output; $parent; $parent = Split-Path $parent) {
    Assert-That (-not (Test-Path -LiteralPath (Join-Path $parent '.git'))) "出力先の親がGit作業ツリーです: $parent"
}

$work = Join-Path $output 'work'
$source = Join-Path $work 'src'
$publish = Join-Path $work 'publish'
$mainStage = Join-Path $work 'stage\main'
$null = New-Item -ItemType Directory -Path $output, $work

git -C $repository archive --format=zip --output (Join-Path $work 'source.zip') HEAD
[IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $work 'source.zip'), $source)

$project = Join-Path $source 'QBMidicon\QBMidicon.csproj'
[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [string]$projectXml.SelectSingleNode('//PropertyGroup/Version').InnerText
Assert-That ($version -match '^\d+\.\d+\.\d+$') "Version の形式が想定外です: $version"
foreach ($name in 'AssemblyVersion', 'FileVersion') {
    Assert-That ($projectXml.SelectSingleNode("//PropertyGroup/$name").InnerText -eq "$version.0") "$name が Version と一致しません。"
}

# ---- restore / build / publish ----

$properties = @(
    "-p:RuntimeIdentifier=$Runtime"
    '-p:SelfContained=false'
    '-p:ContinuousIntegrationBuild=true'
    '-p:Deterministic=true'
    '-p:DebugType=none'
    '-p:DebugSymbols=false'
    '-p:EnableSourceLink=false'
    '-p:EnableSourceControlManagerQueries=false'
    '-p:IncludeSourceRevisionInInformationalVersion=false'
    "-p:PathMap=$work\=/_/"
    '-p:UseSharedCompilation=false'
)

$nugetConfig = Join-Path $work 'NuGet.Config'
Set-Content -LiteralPath $nugetConfig -Encoding utf8NoBOM -Value @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear />
    <add key="distribution" value="$([Security.SecurityElement]::Escape($PackageSource))" />
  </packageSources>
  <fallbackPackageFolders>
    <clear />
  </fallbackPackageFolders>
</configuration>
"@

$previousPackages = $env:NUGET_PACKAGES
$previousCliTelemetry = $env:DOTNET_CLI_TELEMETRY_OPTOUT
$previousAvaloniaTelemetry = $env:AVALONIA_TELEMETRY_OPTOUT
Push-Location $source
try {
    $env:NUGET_PACKAGES = Join-Path $work 'packages'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:AVALONIA_TELEMETRY_OPTOUT = '1'
    $sdkVersion = dotnet --version
    dotnet restore $project --configfile $nugetConfig --no-cache @properties
    dotnet build $project -c Release --no-restore --disable-build-servers -warnaserror @properties
    dotnet publish $project -c Release --no-build --output $publish @properties
    $appHost = dotnet msbuild $project -p:Configuration=Release @properties -t:ResolveFrameworkReferences -getProperty:AppHostSourcePath
}
finally {
    Pop-Location
    $env:NUGET_PACKAGES = $previousPackages
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousCliTelemetry
    $env:AVALONIA_TELEMETRY_OPTOUT = $previousAvaloniaTelemetry
}

# ---- 配置 ----

Copy-Tree $publish $mainStage
Get-ChildItem -LiteralPath $mainStage -Recurse -File -Filter '*.pdb' | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
Copy-Item -LiteralPath (Join-Path $source 'QBMidicon\LICENSE.txt') -Destination (Join-Path $mainStage 'LICENSE.txt')

# ---- ZIP作成と展開 ----

$mainZip = Join-Path $work "QBMidicon-v$version-$Runtime.zip"
$verify = Join-Path $work 'verify'
$extractedMain = Join-Path $verify 'main'

[IO.Compression.ZipFile]::CreateFromDirectory($mainStage, $mainZip)
[IO.Compression.ZipFile]::ExtractToDirectory($mainZip, $extractedMain)

$archive = [IO.Compression.ZipFile]::OpenRead($mainZip)
try {
    $names = @($archive.Entries | ForEach-Object { $_.FullName.ToLowerInvariant() })
    Assert-That (@($names | Sort-Object -Unique).Count -eq $names.Count) "ZIP内に重複した項目があります: $mainZip"
    Assert-That (-not @($names | Where-Object { $_ -match '(^|/)\.\.(/|$)|^/|\\' }).Count) "ZIP内に想定外のパスがあります: $mainZip"
}
finally {
    $archive.Dispose()
}

$staged = Get-RelativeFiles $mainStage
Assert-That (($staged -join '|') -eq ((Get-RelativeFiles $extractedMain) -join '|')) "展開結果の一覧が一致しません: $mainZip"
foreach ($relative in $staged) {
    Assert-That ((Get-Sha256 (Join-Path $mainStage $relative)) -eq (Get-Sha256 (Join-Path $extractedMain $relative))) "展開結果の内容が一致しません: $relative"
}

# ---- 構成の検証 ----

$mainFiles = Get-RelativeFiles $extractedMain

$required = @(
    'QBMidicon.exe', 'QBMidicon.dll', 'QBMidicon.deps.json', 'QBMidicon.runtimeconfig.json',
    'LICENSE.txt', 'Resources/LICENSE.txt', 'Resources/ThirdPartyNotices.txt', 'Resources/QB.ico', 'Resources/QBMidicon.ico',
    'Resources/Flags/jp.png', 'Resources/Flags/us.png',
    'Config/Instrument/GM.json', 'Config/Instrument/GS.json', 'Config/Instrument/XG.json',
    'Languages/README.md',
    'libSkiaSharp.dll', 'libHarfBuzzSharp.dll', 'av_libglesv2.dll', 'ja/QBMidicon.resources.dll'
)
foreach ($relative in $required) {
    Assert-That ($mainFiles -ccontains $relative) "本体に必要なファイルがありません: $relative"
}
foreach ($language in 'ja', 'en') {
    $pages = @($mainFiles -like "Resources/Document/Manual/$language/*.html")
    Assert-That ($pages.Count -eq $ManualPageCount) "本体の $language ガイドが $ManualPageCount ページではありません（実際: $($pages.Count)）。"
}
Assert-That (@($mainFiles -like 'Languages/*').Count -eq 1) '本体の Languages に追加言語が混入しています。'

$mainAllowed = '\.(dll|exe|png|html|css|js|ico)$|^LICENSE\.txt$|^QBMidicon\.(deps|runtimeconfig)\.json$|^Config/Instrument/(GM|GS|XG)\.json$|^Resources/(LICENSE|ThirdPartyNotices)\.txt$|^Languages/README\.md$'
$unexpected = @($mainFiles | Where-Object { $_ -notmatch $mainAllowed })
Assert-That ($unexpected.Count -eq 0) "想定外のファイルがあります: $($unexpected -join ', ')"

# フレームワーク依存・x64・版・PDB検査
$runtimeConfig = Get-Content -LiteralPath "$extractedMain\QBMidicon.runtimeconfig.json" -Raw | ConvertFrom-Json
Assert-That ($runtimeConfig.runtimeOptions.PSObject.Properties.Name -contains 'framework') 'フレームワーク依存の構成ではありません。'
$framework = $runtimeConfig.runtimeOptions.framework

$peStream = [IO.File]::OpenRead("$extractedMain\QBMidicon.exe")
$peReader = [Reflection.PortableExecutable.PEReader]::new($peStream)
try {
    Assert-That ($peReader.PEHeaders.CoffHeader.Machine -eq 'Amd64') 'QBMidicon.exe が x64 ではありません。'
}
finally {
    $peReader.Dispose()
    $peStream.Dispose()
}

foreach ($name in 'QBMidicon.exe', 'QBMidicon.dll', 'ja\QBMidicon.resources.dll') {
    $info = [Diagnostics.FileVersionInfo]::GetVersionInfo("$extractedMain\$name")
    Assert-That ($info.FileVersion -eq "$version.0") "$name の FileVersion が一致しません: $($info.FileVersion)"
    Assert-That ($info.ProductVersion -eq $version) "$name の ProductVersion が一致しません: $($info.ProductVersion)"
}

$peStream = [IO.File]::OpenRead("$extractedMain\QBMidicon.dll")
$peReader = [Reflection.PortableExecutable.PEReader]::new($peStream)
try {
    Assert-That ($peReader.ReadDebugDirectory().Where({ $_.Type -in 'CodeView', 'EmbeddedPortablePdb' }).Count -eq 0) 'QBMidicon.dll にPDBの参照または埋込があります。'
}
finally {
    $peReader.Dispose()
    $peStream.Dispose()
}

# ---- 第三者通知と国旗 ----

$notices = Get-Content -LiteralPath "$extractedMain\Resources\ThirdPartyNotices.txt" -Raw
$listed = @([regex]::Matches($notices, '(?m)^- (\S+) (\d[\w.\-]*) \|') |
    ForEach-Object { "$($_.Groups[1].Value)/$($_.Groups[2].Value)" } |
    Where-Object { $_ -notlike '.NET/*' })
$dependencies = Get-Content -LiteralPath "$extractedMain\QBMidicon.deps.json" -Raw | ConvertFrom-Json -AsHashtable
$target = $dependencies.targets[($dependencies.targets.Keys | Where-Object { $_ -like "*/$Runtime" })]
$assetKinds = 'runtime', 'native', 'runtimeTargets', 'resources'
$shipped = @($target.Keys | Where-Object {
        $entry = $target[$_]
        $dependencies.libraries[$_].type -eq 'package' -and @($assetKinds | Where-Object { $entry.ContainsKey($_) }).Count
    })
$missing = @($shipped | Where-Object { $listed -notcontains $_ })
$stale = @($listed | Where-Object { $shipped -notcontains $_ })
Assert-That ($missing.Count -eq 0) "第三者通知にない配布依存があります: $($missing -join ', ')"
Assert-That ($stale.Count -eq 0) "第三者通知に配布していない依存があります: $($stale -join ', ')"

Assert-That ($appHost -match '\\Microsoft\.NETCore\.App\.Host\.[\w-]+\\([\d.]+)\\') "apphost の版を特定できません: $appHost"
$appHostVersion = $Matches[1]
Assert-That ($notices.Contains(".NET apphost $appHostVersion ")) "第三者通知の apphost の版が実際の版 $appHostVersion と一致しません。"

$mainFlags = Get-FlagRecords "$extractedMain\Resources\ThirdPartyNotices.txt"
$mainFlagFiles = @($mainFiles -like 'Resources/Flags/*.png')
Assert-That ($mainFlagFiles.Count -eq $mainFlags.Count) '本体の国旗の数が通知の記録と一致しません。'
foreach ($relative in $mainFlagFiles) {
    Assert-That ($mainFlags[$relative] -eq (Get-Sha256 "$extractedMain\$relative")) "国旗が通知の記録と一致しません: $relative"
}

# ---- ガイドのリンク参照検証 ----

$referenceCount = 0
foreach ($page in Get-ChildItem -LiteralPath "$extractedMain\Resources\Document\Manual" -Recurse -File -Filter '*.html') {
    $html = Get-Content -LiteralPath $page.FullName -Raw
    foreach ($match in [regex]::Matches($html, '\b(?:src|href)="([^"]*)"')) {
        $reference = ($match.Groups[1].Value -split '[#?]')[0]
        if (-not $reference -or $reference -match '^[a-z][a-z0-9+.\-]*:') {
            continue
        }
        $referenceCount++
        $resolved = [IO.Path]::GetFullPath([Uri]::UnescapeDataString($reference), $page.DirectoryName)
        Assert-That ((Test-Path -LiteralPath $resolved) -and $resolved.StartsWith("$extractedMain\", [StringComparison]::OrdinalIgnoreCase)) "参照先がありません: $([IO.Path]::GetRelativePath($extractedMain, $page.FullName)) -> $reference"
    }
}

# ---- 非公開情報の混入検査 ----

$identifiers = @(
    $env:USERPROFILE, $env:USERNAME, $env:COMPUTERNAME, $repository, $output,
    (git -C $repository config --default '' user.email)
) + $ForbiddenText
$needles = @($identifiers | Where-Object { $_ -and $_.Length -ge 4 } |
    ForEach-Object { $_; $_.Replace('\', '/') } | Sort-Object -Unique)
$needles = @($needles | Where-Object { $_ -notlike '*@users.noreply.github.com' })
$history = [Collections.Generic.HashSet[string]]::new([string[]]@(git -C $repository rev-list --all), [StringComparer]::OrdinalIgnoreCase)
$latin1 = [Text.Encoding]::Latin1

$findings = [Collections.Generic.List[string]]::new()
$scanned = 0
foreach ($relative in Get-RelativeFiles $extractedMain) {
    $bytes = [IO.File]::ReadAllBytes((Join-Path $extractedMain $relative))
    $scanned++
    $views = @(
        $latin1.GetString($bytes)
        [Text.Encoding]::Unicode.GetString($bytes)
        [Text.Encoding]::Unicode.GetString($bytes, 1, [Math]::Max(0, $bytes.Length - 1))
    )
    foreach ($needle in $needles) {
        $utf8 = $latin1.GetString([Text.Encoding]::UTF8.GetBytes($needle))
        if ($views[0].Contains($utf8, [StringComparison]::OrdinalIgnoreCase) -or
            $views[1].Contains($needle, [StringComparison]::OrdinalIgnoreCase) -or
            $views[2].Contains($needle, [StringComparison]::OrdinalIgnoreCase)) {
            $findings.Add("$relative : $needle")
        }
    }
    foreach ($view in $views) {
        foreach ($match in [regex]::Matches($view, '(?<![0-9a-fA-F])[0-9a-fA-F]{40}(?![0-9a-fA-F])')) {
            if ($history.Contains($match.Value)) {
                $findings.Add("$relative : ビルド元のコミット $($match.Value)")
            }
        }
    }
    if ($relative -match '^(ja/QBMidicon\.resources\.dll|QBMidicon\.(dll|deps\.json|runtimeconfig\.json))$') {
        foreach ($view in $views) {
            foreach ($match in [regex]::Matches($view, '(?<![A-Za-z])[A-Za-z]:[\\/][\w .\-\\/]{3,}')) {
                $findings.Add("$relative : 絶対パス $($match.Value)")
            }
        }
    }
}
Assert-That ($findings.Count -eq 0) "非公開情報の可能性がある文字列があります:`n$(($findings | Sort-Object -Unique) -join "`n")"

# ---- 結果の出力 ----

$finalZip = Join-Path $output (Split-Path $mainZip -Leaf)
[IO.File]::Move($mainZip, $finalZip, $false)

$sumLine = "$(Get-Sha256 $finalZip)  $(Split-Path $finalZip -Leaf)"
[IO.File]::WriteAllText((Join-Path $output 'SHA256SUMS.txt'), ($sumLine + "`n"), [Text.UTF8Encoding]::new($false))

[ordered]@{
    version        = $version
    sourceCommit   = $commit
    sdk            = $sdkVersion
    appHost        = $appHostVersion
    framework      = "$($framework.name) $($framework.version)"
    packageCount   = $shipped.Count
    htmlReferences = $referenceCount
    scannedFiles   = $scanned
    archive        = [ordered]@{ name = Split-Path $finalZip -Leaf; size = (Get-Item -LiteralPath $finalZip).Length; sha256 = Get-Sha256 $finalZip }
} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $output 'build-info.json') -Encoding utf8NoBOM

Write-Host "配布候補を作成し、検証に合格しました: $output"
Write-Host "本体 $($mainFiles.Count) ファイル / 依存 $($shipped.Count) 件 / ガイド参照 $referenceCount 件 / 検査 $scanned ファイル"
Write-Host $sumLine
