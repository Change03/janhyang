param([switch]$Test, [switch]$OfflineTest, [string]$CaptureDirectory = '', [switch]$Package, [switch]$InternetTest, [switch]$BalanceTest, [string]$BalanceReport = '', [string]$OutputDirectory = '')
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$core = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Assets/Janhyang/Core') -Filter '*.cs' | ForEach-Object FullName)
$desktop = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Windows') -Filter '*.cs' | ForEach-Object FullName)
$options = @('/nologo','/optimize+','/codepage:65001','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Core.dll')
$options += '/win32icon:' + (Join-Path $PSScriptRoot 'Windows/Janhyang.ico')
$options += '/resource:' + (Join-Path $PSScriptRoot 'Assets/Janhyang/Resources/TitleArt.png') + ',Janhyang.TitleArt'
$options += '/resource:' + (Join-Path $PSScriptRoot 'Assets/Janhyang/Resources/ChamberMaterials.bytes') + ',Janhyang.Materials'
$options += '/resource:' + (Join-Path $PSScriptRoot 'Assets/Janhyang/Resources/BellSky.bytes') + ',Janhyang.BellSky'

function Build-RoomServer([string]$directory) {
    $sim = @('Arena','Motion','Venue','Objectives','Training','Session','LanRooms','RoomService','FriendLink','Powers','ClashCombat','Parkour','Field','Campaign','Loc','Progression') | ForEach-Object {
        Join-Path $PSScriptRoot "Assets/Janhyang/Core/$_.cs"
    }
    $output = Join-Path $directory '잔향 서버.exe'
    $serverMain = Join-Path $PSScriptRoot 'Server/Program.cs'
    & $compiler /nologo /optimize+ /codepage:65001 /target:exe /r:System.Core.dll "/out:$output" @sim $serverMain
    if ($LASTEXITCODE -ne 0) { throw '전용 서버 빌드 실패' }
}
function Copy-GameLink([string]$directory) {
    $target=Join-Path $directory 'JanhyangLink'
    $null=New-Item -ItemType Directory -Path $target -Force
    $vendor=Join-Path $PSScriptRoot 'Assets/StreamingAssets/JanhyangLink'
    foreach ($file in @('dumbpipe.exe','LICENSE-APACHE','LICENSE-MIT')) { Copy-Item -LiteralPath (Join-Path $vendor $file) -Destination (Join-Path $target $file) -Force }
}
if ($Test -or $OfflineTest -or $InternetTest -or $BalanceTest) {
    $testDir = Join-Path ([System.IO.Path]::GetTempPath()) ('janhyang-test-' + [Guid]::NewGuid().ToString('N'))
    $null = New-Item -ItemType Directory -Path $testDir
    $testExe = Join-Path $testDir 'Checks.exe'
    $tests = Join-Path $PSScriptRoot 'Tests/Checks.cs'
    $releaseTests = Join-Path $PSScriptRoot 'Tests/ReleaseChecks.cs'
    $playTests = @(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Tests') -Filter '*.cs' | Where-Object { $_.Name -notin @('Checks.cs','ReleaseChecks.cs') } | ForEach-Object FullName)
    Build-RoomServer $testDir
    Copy-GameLink $testDir
    & $compiler @options /target:exe /main:Janhyang.Tests.Checks "/out:$testExe" @core @desktop $tests $releaseTests @playTests
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    if ($BalanceTest) { if ($BalanceReport) { & $testExe --balance ([IO.Path]::GetFullPath($BalanceReport)) } else { & $testExe --balance } }
    elseif ($InternetTest) { & $testExe --live-invite }
    elseif ($OfflineTest) { if ($CaptureDirectory) { & $testExe --offline ([IO.Path]::GetFullPath($CaptureDirectory)) } else { & $testExe --offline } }
    elseif ($CaptureDirectory) { & $testExe ([IO.Path]::GetFullPath($CaptureDirectory)) } else { & $testExe }
    exit $LASTEXITCODE
}
$releaseDir = if ($OutputDirectory) { [IO.Path]::GetFullPath($OutputDirectory) } else { Split-Path -Parent $PSScriptRoot }
if (-not (Test-Path -LiteralPath $releaseDir)) { $null = New-Item -ItemType Directory -Path $releaseDir -Force }
$dest = Join-Path $releaseDir '잔향.exe'
& $compiler @options /target:winexe "/out:$dest" @core @desktop
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Build-RoomServer $releaseDir
Copy-GameLink $releaseDir
Get-Item -LiteralPath $dest,(Join-Path $releaseDir '잔향 서버.exe') | Select-Object FullName,Length
if (-not $Package) { return }
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Get-Sha256Hex([IO.Stream]$stream) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($stream))).Replace('-','') }
    finally { $sha.Dispose() }
}

function New-ReleaseArchive([string]$name, [System.Collections.IDictionary]$entries) {
    $zipPath = Join-Path $releaseDir $name
    $staging = Join-Path $releaseDir ('janhyang-' + [guid]::NewGuid().ToString('N') + '.zip')
    try {
        $archive = [IO.Compression.ZipFile]::Open($staging,[IO.Compression.ZipArchiveMode]::Create,[Text.Encoding]::UTF8)
        try {
            foreach ($entry in $entries.GetEnumerator()) {
                $null = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$entry.Value,$entry.Key,'Optimal')
            }
        } finally { $archive.Dispose() }
        $archive = [IO.Compression.ZipFile]::OpenRead($staging)
        try {
            foreach ($item in $archive.Entries) {
                $stream = $item.Open()
                try { $packed = Get-Sha256Hex $stream }
                finally { $stream.Dispose() }
                $origStream = [IO.File]::OpenRead($entries[$item.FullName])
                try { $orig = Get-Sha256Hex $origStream }
                finally { $origStream.Dispose() }
                if ($packed -ne $orig) { throw "압축 검증 실패 $($item.FullName)" }
            }
        } finally { $archive.Dispose() }
        if ([IO.File]::Exists($zipPath)) { [IO.File]::Replace($staging,$zipPath,[System.Management.Automation.Language.NullString]::Value) }
        else { [IO.File]::Move($staging,$zipPath) }
    } finally {
        if ([IO.File]::Exists($staging)) { [IO.File]::Delete($staging) }
    }
    Get-Item -LiteralPath $zipPath | Select-Object FullName,Length
}

$player = [ordered]@{'잔향.exe'=$dest; '플레이 안내.txt'=(Join-Path $PSScriptRoot 'Release/플레이 안내.txt')}
foreach ($file in @('dumbpipe.exe','LICENSE-APACHE','LICENSE-MIT')) { $player["JanhyangLink/$file"]=Join-Path $releaseDir "JanhyangLink/$file" }
$server = [ordered]@{'잔향 서버.exe'=(Join-Path $releaseDir '잔향 서버.exe'); '서버 운영.txt'=(Join-Path $PSScriptRoot 'Release/서버 운영.txt')}
New-ReleaseArchive '잔향 Windows 4.1.zip' $player
New-ReleaseArchive '잔향 전용 서버 4.1.zip' $server
$source = [ordered]@{'잔향.exe'=$dest; '잔향 서버.exe'=$server['잔향 서버.exe']}
foreach ($file in @('dumbpipe.exe','LICENSE-APACHE','LICENSE-MIT')) { $source["JanhyangLink/$file"]=$player["JanhyangLink/$file"] }
$sourceRoot = Split-Path -Parent $PSScriptRoot
foreach ($name in @('README.md','Build-Windows.ps1','.gitignore','Assets','Art','Packages','ProjectSettings','Tests','Windows','Server','Release')) {
    $item = Get-Item -LiteralPath (Join-Path $PSScriptRoot $name) -Force
    $files = if ($item.PSIsContainer) { Get-ChildItem -LiteralPath $item.FullName -File -Recurse } else { $item }
    foreach ($file in $files) { $source[$file.FullName.Substring($sourceRoot.Length+1).Replace('\','/')] = $file.FullName }
}
New-ReleaseArchive '잔향 플레이테스트.zip' $source
