param(
    [Parameter(Mandatory = $true)]
    [string]$PublishDirectory
)

$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$OutputEncoding = [System.Text.Encoding]::UTF8
$resolvedPublish = (Resolve-Path -LiteralPath $PublishDirectory).Path
$forbiddenRoots = @('Config', 'Presets', 'Logs', 'Backups')

if (-not (Test-Path -LiteralPath (Join-Path $resolvedPublish 'Actorym.exe'))) {
    throw '发布目录缺少 Actorym.exe。'
}

if (-not (Test-Path -LiteralPath (Join-Path $resolvedPublish 'coreclr.dll'))) {
    throw '发布目录缺少 self-contained 运行时 coreclr.dll。'
}

if (Get-ChildItem -LiteralPath $resolvedPublish -Recurse -File -Filter '*.pdb') {
    throw '发布目录包含 PDB 调试符号。'
}

if (Get-ChildItem -LiteralPath $resolvedPublish -Recurse -File -Filter 'AutoFlow.Tests*') {
    throw '发布目录包含测试程序集。'
}

foreach ($name in $forbiddenRoots) {
    if (Test-Path -LiteralPath (Join-Path $resolvedPublish $name)) {
        throw "发布目录包含用户数据目录：$name"
    }
}

$smokeRoot = Join-Path ([System.IO.Path]::GetTempPath()) ("autoflow-release-smoke-" + [Guid]::NewGuid().ToString('N'))
try {
    Copy-Item -LiteralPath $resolvedPublish -Destination $smokeRoot -Recurse
    $process = Start-Process -FilePath (Join-Path $smokeRoot 'Actorym.exe') -ArgumentList '--release-smoke-test' -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        throw "Release 冒烟测试失败，退出码：$($process.ExitCode)"
    }
}
finally {
    if (Test-Path -LiteralPath $smokeRoot) {
        Remove-Item -LiteralPath $smokeRoot -Recurse -Force
    }
}
