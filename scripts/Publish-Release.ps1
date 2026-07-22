param(
    [string]$Version = '1.0.0',
    [string]$OutputRoot = 'artifacts/release',
    [switch]$AllowDirty
)

$ErrorActionPreference = 'Stop'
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

$packageName = "AutoFlow-$Version-win-x64"
$packageDirectory = Join-Path $resolvedOutputRoot $packageName
$zipPath = Join-Path $resolvedOutputRoot "$packageName.zip"
$zipHashPath = "$zipPath.sha256"

if (Test-Path -LiteralPath $packageDirectory) { Remove-Item -LiteralPath $packageDirectory -Recurse -Force }
if (Test-Path -LiteralPath $zipPath) { Remove-Item -LiteralPath $zipPath -Force }
if (Test-Path -LiteralPath $zipHashPath) { Remove-Item -LiteralPath $zipHashPath -Force }
New-Item -ItemType Directory -Path $packageDirectory -Force | Out-Null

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
dotnet publish AutoFlow.App/AutoFlow.App.csproj -c Release --no-restore -r win-x64 --self-contained true -p:PublishSingleFile=false -p:PublishTrimmed=false -p:PublishReadyToRun=false -o $packageDirectory
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish 失败。' }

Copy-Item -LiteralPath (Join-Path $repoRoot 'packaging/使用说明.txt') -Destination (Join-Path $packageDirectory '使用说明.txt')
& (Join-Path $PSScriptRoot 'Test-ReleasePackage.ps1') -PublishDirectory $packageDirectory

$files = Get-ChildItem -LiteralPath $packageDirectory -Recurse -File | ForEach-Object {
    [PSCustomObject]@{
        path = [System.IO.Path]::GetRelativePath($packageDirectory, $_.FullName).Replace('\', '/')
        sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        size = $_.Length
    }
}
$manifest = [ordered]@{
    product = 'AutoFlow'
    version = $Version
    runtime = 'win-x64'
    selfContained = $true
    commit = $commit
    dirty = $isDirty
    createdAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
    files = $files
}
$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $packageDirectory 'manifest.json') -Encoding utf8

$checksumLines = Get-ChildItem -LiteralPath $packageDirectory -Recurse -File | Where-Object Name -ne 'checksums.sha256' | ForEach-Object {
    $relative = [System.IO.Path]::GetRelativePath($packageDirectory, $_.FullName).Replace('\', '/')
    "$((Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $relative"
}
$checksumLines | Set-Content -LiteralPath (Join-Path $packageDirectory 'checksums.sha256') -Encoding ascii
Compress-Archive -LiteralPath $packageDirectory -DestinationPath $zipPath -CompressionLevel Optimal
$zipHash = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant()
"$zipHash  $([System.IO.Path]::GetFileName($zipPath))" | Set-Content -LiteralPath $zipHashPath -Encoding ascii

Write-Output "发布包：$zipPath"
Write-Output "SHA-256：$zipHash"
