param(
    [Parameter(Mandatory = $true)]
    [int]$TargetProcessId,
    [Parameter(Mandatory = $true)]
    [string]$ExpectedProcessPath,
    [Parameter(Mandatory = $true)]
    [string]$OutputDirectory,
    [double]$DurationHours = 8,
    [int]$WarmupMinutes = 30,
    [int]$SampleIntervalMinutes = 60
)

$ErrorActionPreference = 'Stop'
$expectedPath = [System.IO.Path]::GetFullPath($ExpectedProcessPath)
$outputRoot = [System.IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
$samplesPath = Join-Path $outputRoot 'stability-samples.csv'
$summaryPath = Join-Path $outputRoot 'stability-summary.json'
$startedAt = [DateTimeOffset]::UtcNow
$endsAt = $startedAt.AddHours($DurationHours)
$nextSampleAt = $startedAt.AddMinutes($WarmupMinutes)
$samples = [System.Collections.Generic.List[object]]::new()

function Add-Sample([string]$Label) {
    $process = Get-Process -Id $TargetProcessId -ErrorAction Stop
    $actualPath = [System.IO.Path]::GetFullPath($process.Path)
    if (-not $actualPath.Equals($expectedPath, [StringComparison]::OrdinalIgnoreCase)) {
        throw "进程路径发生变化：$actualPath"
    }

    $sample = [PSCustomObject]@{
        timestampUtc = [DateTimeOffset]::UtcNow.ToString('O')
        label = $Label
        privateMemoryMb = [Math]::Round($process.PrivateMemorySize64 / 1MB, 2)
        workingSetMb = [Math]::Round($process.WorkingSet64 / 1MB, 2)
        handleCount = $process.HandleCount
        threadCount = $process.Threads.Count
        responding = $process.Responding
    }
    $samples.Add($sample)
    $sample | Export-Csv -LiteralPath $samplesPath -NoTypeInformation -Append -Encoding utf8
}

try {
    while ([DateTimeOffset]::UtcNow -lt $endsAt) {
        if (-not (Get-Process -Id $TargetProcessId -ErrorAction SilentlyContinue)) {
            throw 'AutoFlow 在浸泡测试结束前退出。'
        }

        if ([DateTimeOffset]::UtcNow -ge $nextSampleAt) {
            Add-Sample -Label ($(if ($samples.Count -eq 0) { 'warmup-baseline' } else { "hour-$($samples.Count)" }))
            $nextSampleAt = $nextSampleAt.AddMinutes($SampleIntervalMinutes)
        }

        Start-Sleep -Seconds 60
    }

    Add-Sample -Label 'final'
    $baseline = $samples[0]
    $final = $samples[$samples.Count - 1]
    $handleDelta = $final.handleCount - $baseline.handleCount
    $privateMemoryDeltaMb = $final.privateMemoryMb - $baseline.privateMemoryMb
    $passed = $samples.Count -ge 2 -and
        -not ($samples | Where-Object { -not $_.responding }) -and
        $handleDelta -le 20 -and
        $privateMemoryDeltaMb -le 100
    $summary = [ordered]@{
        passed = $passed
        startedAtUtc = $startedAt.ToString('O')
        completedAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
        processId = $TargetProcessId
        processPath = $expectedPath
        sampleCount = $samples.Count
        handleDelta = $handleDelta
        privateMemoryDeltaMb = [Math]::Round($privateMemoryDeltaMb, 2)
        thresholds = [ordered]@{ maximumHandleDelta = 20; maximumPrivateMemoryDeltaMb = 100 }
        failure = $null
    }
    $summary | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $summaryPath -Encoding utf8
    if (-not $passed) { exit 2 }
}
catch {
    [ordered]@{
        passed = $false
        startedAtUtc = $startedAt.ToString('O')
        completedAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
        processId = $TargetProcessId
        processPath = $expectedPath
        sampleCount = $samples.Count
        failure = $_.Exception.Message
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $summaryPath -Encoding utf8
    exit 1
}
