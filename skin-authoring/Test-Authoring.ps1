param([string]$Tool, [string]$SimpleTouReference)
$ErrorActionPreference = 'Stop'
if (-not $Tool) {
    $Tool = Join-Path $PSScriptRoot 'bin/SkinAuthoring.exe'
    if (-not (Test-Path -LiteralPath $Tool)) { $Tool = Join-Path $PSScriptRoot '../tools/SkinAuthoring/bin/Release/net10.0/SkinAuthoring.exe' }
}
$toolPath = [IO.Path]::GetFullPath($Tool)
if (-not (Test-Path -LiteralPath $toolPath)) { throw '找不到已编译的作者工具。' }
$verificationRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot ('work/verification-' + [Guid]::NewGuid().ToString('N'))))
$expectedRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'work')) + [IO.Path]::DirectorySeparatorChar
if (-not $verificationRoot.StartsWith($expectedRoot, [StringComparison]::OrdinalIgnoreCase)) { throw '验证目录不在制作套件内。' }
New-Item -ItemType Directory -Path $verificationRoot | Out-Null
$results = [Collections.Generic.List[object]]::new()
function Get-ContentHash([string]$Path) {
    $stream = [IO.File]::OpenRead($Path)
    $algorithm = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($algorithm.ComputeHash($stream))).Replace('-', '').ToLowerInvariant() }
    finally { $algorithm.Dispose(); $stream.Dispose() }
}
function Assert-SimpleTouSource([string]$Reference, [string]$Source) {
    $originalRoot = (Get-Item -LiteralPath $Reference).FullName
    $sourceRoot = (Get-Item -LiteralPath $Source).FullName
    $files = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($file in Get-ChildItem -LiteralPath $sourceRoot -File -Recurse -Force) {
        $files.Add($file.FullName.Substring($sourceRoot.Length + 1), $file.FullName)
    }

    $utf8 = [Text.UTF8Encoding]::new($false, $true)
    $transparentKeyHash = Get-ContentHash (Join-Path $originalRoot '4k/1.png')
    foreach ($original in Get-ChildItem -LiteralPath $originalRoot -File -Recurse -Force) {
        $name = $original.FullName.Substring($originalRoot.Length + 1)
        if (-not $files.ContainsKey($name)) { throw "SimpleTou 缺少原文件：$name" }
        $adapted = $files[$name]
        $null = $files.Remove($name)
        if ($name -ceq 'skin.ini' -or $original.Extension -eq '.json') {
            # Git stores LF in these legacy text blobs. Compare their Windows release bytes, including any BOM.
            $expected = $utf8.GetString([IO.File]::ReadAllBytes($original.FullName)).Replace("`r`n", "`n").Replace("`n", "`r`n")
            $actual = $utf8.GetString([IO.File]::ReadAllBytes($adapted))
            if ($name -ceq 'skin.ini') {
                if (-not $actual.StartsWith($expected, [StringComparison]::Ordinal)) { throw 'SimpleTou 原 skin.ini 字节发生变化。OMS 配置须追加在原文之后。' }
                $extension = $actual.Substring($expected.Length)
                if ($extension -notmatch '(?im)^\[Bms\][ \t]*\r?$') { throw 'SimpleTou 缺少追加的 BMS 配置。' }
                $sections = [regex]::Matches($extension, '(?m)^\s*\[([^\]]+)\]')
                foreach ($section in $sections) {
                    if ($section.Groups[1].Value -notin @('Bms', 'Mania', 'OMS', 'GameplaySkin.Common:1')) { throw "SimpleTou 只允许追加 OMS 兼容配置及玩法映射：$($section.Value.Trim())" }
                }
                $keyCount = '(?im)^[ \t]*Keys[ \t]*:[ \t]*(\d+)[ \t]*\r?$'
                $originalKeys = @([regex]::Matches($expected, $keyCount) | ForEach-Object { [int]$_.Groups[1].Value })
                foreach ($mapping in [regex]::Matches($extension, $keyCount)) {
                    if ([int]$mapping.Groups[1].Value -in $originalKeys) { throw "SimpleTou 追加配置覆盖了原有键数：$($mapping.Value.Trim())" }
                }
            } elseif (-not [string]::Equals($actual, $expected, [StringComparison]::Ordinal)) {
                throw "SimpleTou 原布局或元数据已改变：$name"
            }
        } elseif ($name.Replace('\', '/') -cmatch '^(7k/[0-7]p?|mania-key[12S]D?)\.png$') {
            if ((Get-ContentHash $adapted) -ne $transparentKeyHash) { throw "SimpleTou 装饰键面应使用原作透明键图：$name" }
        } elseif ((Get-ContentHash $adapted) -ne (Get-ContentHash $original.FullName)) {
            throw "SimpleTou 原素材字节已改变：$name"
        }
    }
    foreach ($adapter in @('gameplay-skin.json', 'gameplay-skin.scene.json')) {
        if (-not $files.Remove($adapter)) { throw "SimpleTou 缺少 BMS 判定映射：$adapter" }
    }
    if ($files.Count) { throw ("SimpleTou 包中存在原作及 BMS 映射以外的文件：" + ($files.Keys -join ', ')) }
}
function Assert-PackageContentsEqual([string]$Expected, [string]$Actual) {
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $expectedArchive = [IO.Compression.ZipFile]::OpenRead($Expected)
    try {
        $actualArchive = [IO.Compression.ZipFile]::OpenRead($Actual)
        try {
            if ($expectedArchive.Entries.Count -ne $actualArchive.Entries.Count) { throw '成品与源文件数量不一致。' }
            foreach ($entry in $expectedArchive.Entries) {
                $actualEntry = $actualArchive.GetEntry($entry.FullName)
                if ($null -eq $actualEntry) { throw "成品缺少 $($entry.FullName)" }
                $hashes = @($entry, $actualEntry) | ForEach-Object {
                    $stream = $_.Open()
                    $algorithm = [Security.Cryptography.SHA256]::Create()
                    try { [Convert]::ToBase64String($algorithm.ComputeHash($stream)) }
                    finally { $algorithm.Dispose(); $stream.Dispose() }
                }
                if ($hashes[0] -cne $hashes[1]) { throw "成品内容与源文件不一致：$($entry.FullName)" }
            }
        } finally { $actualArchive.Dispose() }
    } finally { $expectedArchive.Dispose() }
}
function Invoke-Expected([string]$Case, [int]$ExitCode, [string[]]$ToolArguments) {
    $previousPreference = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try { $output = (& $toolPath @ToolArguments 2>&1 | Out-String); $actualExit = $LASTEXITCODE }
    finally { $ErrorActionPreference = $previousPreference }
    if ($actualExit -ne $ExitCode) { throw "$Case 返回 $actualExit，预期 $ExitCode。$output" }
    $results.Add([pscustomobject]@{ Case = $Case; ExitCode = $actualExit; Output = $output.Trim() })
}
if (-not $SimpleTouReference -and (Test-Path -LiteralPath (Join-Path $PSScriptRoot '../osu.sln') -PathType Leaf)) {
    $SimpleTouReference = Join-Path $PSScriptRoot '../SKIN/SimpleTou-Lazer'
}
foreach ($name in @('oms-simple', 'oms-simpletou', 'aurora-study')) {
    $source = Join-Path $PSScriptRoot ('sources/' + $name)
    Invoke-Expected "$name valid" 0 @('check', $source)
    $first = Join-Path $verificationRoot ($name + '-a.osk')
    $second = Join-Path $verificationRoot ($name + '-b.osk')
    Invoke-Expected "$name pack first" 0 @('pack', $source, $first)
    Invoke-Expected "$name pack repeated" 0 @('pack', $source, $second)
    if ((Get-ContentHash $first) -ne (Get-ContentHash $second)) { throw "$name 重复打包的字节不一致。" }
    # The Windows build packer and the standalone author tool may use different ZIP implementations.
    Assert-PackageContentsEqual $first (Join-Path $PSScriptRoot ('dist/' + $name + '.osk'))
    # SimpleTou uses the supplied artwork directly. Only the recipe-based examples regenerate their images.
    if ($name -eq 'oms-simpletou') {
        if ($SimpleTouReference) {
            Assert-SimpleTouSource $SimpleTouReference $source
            $results.Add([pscustomobject]@{ Case = 'SimpleTou original assets, transparent keyboard, layouts and INI prefix'; ExitCode = 0; Output = 'Original assets and transparent key replacements verified.' })
        }
        continue
    }
    $regenerated = Join-Path $verificationRoot ($name + '-regenerated')
    Copy-Item -LiteralPath $source -Destination $regenerated -Recurse
    Invoke-Expected "$name regenerate artwork from author profile" 0 @('generate', $regenerated)
    foreach ($generatedName in @('author.json', 'gameplay-skin.json', 'gameplay-skin.scene.json')) {
        if ([IO.File]::ReadAllText((Join-Path $regenerated $generatedName)).Contains("`r")) { throw "$name 作者文件 $generatedName 不是固定 LF 换行，无法保证新检出重打包一致。" }
    }
    $regeneratedPackage = Join-Path $verificationRoot ($name + '-regenerated.osk')
    Invoke-Expected "$name pack regenerated artwork" 0 @('pack', $regenerated, $regeneratedPackage)
    if ((Get-ContentHash $first) -ne (Get-ContentHash $regeneratedPackage)) { throw "$name 重新绘制和打包后与保留成品不同。" }
}
$newAuthor = Join-Path $verificationRoot 'new-author-lf'
Invoke-Expected 'new author profile uses reproducible LF text' 0 @('new', (Join-Path $PSScriptRoot 'sources/oms-simple'), $newAuthor, 'LF Author Exercise')
if ([IO.File]::ReadAllText((Join-Path $newAuthor 'author.json')).Contains("`r")) { throw '新作者配置不是固定 LF 换行。' }
$copy = Join-Path $verificationRoot 'damaged-author'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'sources/aurora-study') -Destination $copy -Recurse
$asset = Join-Path $copy 'bms/note-white.png'
$original = [IO.File]::ReadAllBytes($asset)
[IO.File]::WriteAllBytes($asset, [byte[]]@(0, 1, 2))
Invoke-Expected 'invalid PNG rejected' 1 @('check', $copy)
[IO.File]::WriteAllBytes($asset, $original)
$ini = Join-Path $copy 'skin.ini'
$iniOriginal = [IO.File]::ReadAllBytes($ini)
[IO.File]::AppendAllText($ini, "`n[GameplaySkin.Common:1]`nTarget: Global ruleset=any keymode=any stage-mode=any`nunknown.part: resource Provide `"missing`"`n", [Text.UTF8Encoding]::new($false))
Invoke-Expected 'unknown public field rejected with source line' 1 @('check', $copy)
[IO.File]::WriteAllBytes($ini, $iniOriginal)
[IO.File]::AppendAllText($ini, "`n//" + ('x' * 1048576), [Text.UTF8Encoding]::new($false))
Invoke-Expected 'oversized folder metadata rejected before distribution' 1 @('check', $copy)
[IO.File]::WriteAllBytes($ini, $iniOriginal)
$preserved = Join-Path $verificationRoot 'preserved.osk'
Invoke-Expected 'prepare previous package' 0 @('pack', $copy, $preserved)
$before = Get-ContentHash $preserved
[IO.File]::WriteAllBytes($preserved + '.pending', [byte[]]@(5, 8, 13))
Invoke-Expected 'unfinished output preserved' 1 @('pack', $copy, $preserved)
if ((Get-ContentHash $preserved) -ne $before) { throw '已有成品被中断操作覆盖。' }
if ([Convert]::ToBase64String([IO.File]::ReadAllBytes($preserved + '.pending')) -ne 'BQgN') { throw '中断操作证据被改写。' }
Invoke-Expected 'source-contained package rejected' 1 @('pack', $copy, (Join-Path $copy 'recursive.osk'))
Invoke-Expected 'existing author destination preserved' 1 @('new', $copy, $copy, 'Do not overwrite')
Invoke-Expected 'repaired source passes' 0 @('check', $copy)
$toolAssembly = Join-Path ([IO.Path]::GetDirectoryName($toolPath)) 'SkinAuthoring.dll'
$engineAssembly = Join-Path ([IO.Path]::GetDirectoryName($toolPath)) 'osu.Game.dll'
$record = [pscustomobject]@{
    ExecutedUtc = [DateTime]::UtcNow.ToString('o')
    ToolSha256 = (Get-ContentHash $toolPath)
    ToolAssemblySha256 = $(if (Test-Path -LiteralPath $toolAssembly) { Get-ContentHash $toolAssembly } else { $null })
    EngineAssemblySha256 = $(if (Test-Path -LiteralPath $engineAssembly) { Get-ContentHash $engineAssembly } else { $null })
    EvidenceDirectory = $verificationRoot
    Results = $results
}
$evidence = Join-Path $PSScriptRoot 'docs/authoring-tool-verification.json'
[IO.File]::WriteAllText($evidence, ($record | ConvertTo-Json -Depth 8) + "`n", [Text.UTF8Encoding]::new($false))
Write-Output '作者正常制作、重复打包、错误拒绝与中断成品保护检查通过。'
Write-Output $evidence
