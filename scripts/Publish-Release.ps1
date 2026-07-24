param(
    [string]$Version = '1.0.0',
    [string]$OutputRoot = 'artifacts/release',
    [switch]$AllowDirty,
    [switch]$SingleFile,
    [switch]$Both
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$repoRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
Set-Location -LiteralPath $repoRoot
if ($Version -ne '1.0.0') { throw '当前源码固定产品版本为 1.0.0。' }

$status = @(git status --porcelain)
if ($LASTEXITCODE -ne 0) { throw '无法读取 Git 工作区状态。' }
$isDirty = $status.Count -gt 0
if ($isDirty -and -not $AllowDirty) {
    throw '正式发布要求 Git 工作区干净；提交前候选包请显式使用 -AllowDirty。'
}

$commit = (git rev-parse --short HEAD).Trim()
if ($LASTEXITCODE -ne 0) { throw '无法读取 Git 提交号。' }
$resolvedOutputRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot $OutputRoot))
$allowedRoot = [System.IO.Path]::GetFullPath((Join-Path $repoRoot 'artifacts/release'))
if (-not $resolvedOutputRoot.StartsWith($allowedRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw '发布输出必须位于仓库 artifacts/release 目录内。'
}

# Determine which variants to build.
$buildNormal = -not $SingleFile
$buildSingleFile = $SingleFile -or $Both

# Common steps: restore, format, build, test.
dotnet restore AutoFlow.sln
if ($LASTEXITCODE -ne 0) { throw 'dotnet restore 失败。' }
dotnet restore AutoFlow.App/AutoFlow.App.csproj -r win-x64
if ($LASTEXITCODE -ne 0) { throw 'win-x64 runtime restore 失败。' }
dotnet format AutoFlow.sln --no-restore --verify-no-changes
if ($LASTEXITCODE -ne 0) { throw 'dotnet format 验证失败。' }
dotnet build AutoFlow.sln -c Release --no-restore --maxcpucount:1
if ($LASTEXITCODE -ne 0) { throw 'Release 构建失败。' }
dotnet test AutoFlow.sln -c Release --no-build --no-restore --maxcpucount:1
if ($LASTEXITCODE -ne 0) { throw 'Release 测试失败。' }

$sha256 = [System.Security.Cryptography.SHA256]::Create()

function Publish-Variant {
    param(
        [string]$Suffix,
        [bool]$IsSingleFile
    )

    $packageName = if ($Suffix) { "Actorym-$Version-win-x64-$Suffix" } else { "Actorym-$Version-win-x64" }
    $packageDirectory = Join-Path $resolvedOutputRoot $packageName
    $zipPath = Join-Path $resolvedOutputRoot "$packageName.zip"
    $zipHashPath = "$zipPath.sha256"

    if (Test-Path -LiteralPath $packageDirectory) { Remove-Item -LiteralPath $packageDirectory -Recurse -Force }
    if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
    if (Test-Path -LiteralPath $zipHashPath) { Remove-Item -LiteralPath $zipHashPath -Force }
    New-Item -ItemType Directory -Path $packageDirectory -Force | Out-Null

    $publishArgs = @(
        'publish', 'AutoFlow.App/AutoFlow.App.csproj',
        '-c', 'Release', '--no-restore', '-r', 'win-x64', '--self-contained', 'true',
        "-p:PublishSingleFile=$($IsSingleFile.ToString().ToLower())",
        '-p:PublishTrimmed=false',
        '-p:PublishReadyToRun=false',
        '-o', $packageDirectory
    )
    & dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish 失败（$packageName）。" }

    Copy-Item -LiteralPath (Join-Path $repoRoot 'packaging/使用说明.txt') -Destination (Join-Path $packageDirectory '使用说明.txt')

    # Smoke test only for normal variant.
    if (-not $IsSingleFile) {
        & (Join-Path $PSScriptRoot 'Test-ReleasePackage.ps1') -PublishDirectory $packageDirectory
    }

    $files = Get-ChildItem -LiteralPath $packageDirectory -Recurse -File | ForEach-Object {
        $relativePath = $_.FullName.Substring($packageDirectory.Length + 1).Replace('\', '/')
        $stream = [System.IO.File]::OpenRead($_.FullName)
        $hash = ($sha256.ComputeHash($stream) | ForEach-Object { $_.ToString("x2") }) -join ''
        $stream.Close()
        [PSCustomObject]@{
            path = $relativePath
            sha256 = $hash
            size = $_.Length
        }
    }
    $manifest = [ordered]@{
        product = 'Actorym'
        version = $Version
        runtime = 'win-x64'
        selfContained = $true
        singleFile = $IsSingleFile
        commit = $commit
        dirty = $isDirty
        createdAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
        files = $files
    }
    $manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $packageDirectory 'manifest.json') -Encoding utf8

    $checksumLines = Get-ChildItem -LiteralPath $packageDirectory -Recurse -File | Where-Object Name -ne 'checksums.sha256' | ForEach-Object {
        $relative = $_.FullName.Substring($packageDirectory.Length + 1).Replace('\', '/')
        $stream = [System.IO.File]::OpenRead($_.FullName)
        $hash = ($sha256.ComputeHash($stream) | ForEach-Object { $_.ToString("x2") }) -join ''
        $stream.Close()
        "$hash  $relative"
    }
    $checksumLines | Set-Content -LiteralPath (Join-Path $packageDirectory 'checksums.sha256') -Encoding ascii
    Compress-Archive -LiteralPath $packageDirectory -DestinationPath $zipPath -CompressionLevel Optimal
    $zipStream = [System.IO.File]::OpenRead($zipPath)
    $zipHash = ($sha256.ComputeHash($zipStream) | ForEach-Object { $_.ToString("x2") }) -join ''
    $zipStream.Close()
    "$zipHash  $([System.IO.Path]::GetFileName($zipPath))" | Set-Content -LiteralPath $zipHashPath -Encoding ascii

    Write-Output ""
    Write-Output "[$packageName]"
    Write-Output "发布包：$zipPath"
    Write-Output "SHA-256：$zipHash"
}

if ($buildNormal) {
    Publish-Variant -Suffix '' -IsSingleFile $false
}
if ($buildSingleFile) {
    Publish-Variant -Suffix 'singlefile' -IsSingleFile $true
}

$sha256.Dispose()
