param(
    [string]$BaseUrl = "http://localhost:5180",
    [int]$Vus = 5,
    [string]$Duration = "30s",
    [string]$ClientId = "dev-client",
    [string]$ClientSecret = "dev-client-secret",
    [string]$AccessToken = "",
    [int]$SampleIntervalSec = 1
)

$ErrorActionPreference = "Stop"

function Get-AppPidFromPort {
    param([int]$Port)
    try {
        $conn = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction Stop |
            Select-Object -First 1
        return $conn.OwningProcess
    }
    catch {
        return $null
    }
}

function Get-ProcessMetrics {
    param([int]$TargetPid)
    $p = Get-Process -Id $TargetPid -ErrorAction Stop
    return [pscustomobject]@{
        CpuSeconds       = $p.CPU
        WorkingSetBytes  = $p.WorkingSet64
        PrivateBytes     = $p.PrivateMemorySize64
        IOReadBytes      = $p.IOReadBytes
        IOWriteBytes     = $p.IOWriteBytes
    }
}

function Get-DiskBytesPerSec {
    try {
        $disk = Get-CimInstance -ClassName Win32_PerfFormattedData_PerfDisk_PhysicalDisk |
            Where-Object { $_.Name -eq "_Total" } |
            Select-Object -First 1
        return [double]$disk.DiskBytesPersec
    }
    catch {
        return 0
    }
}

function Get-NetworkBytesPerSec {
    try {
        $net = Get-CimInstance -ClassName Win32_PerfFormattedData_Tcpip_NetworkInterface
        return [double](($net | Measure-Object -Property BytesTotalPersec -Sum).Sum)
    }
    catch {
        return 0
    }
}

function Parse-DurationSeconds {
    param([string]$Value)
    if ($Value -match "^(\\d+)([smh])$") {
        $n = [int]$matches[1]
        $u = $matches[2]
        switch ($u) {
            "s" { return $n }
            "m" { return $n * 60 }
            "h" { return $n * 3600 }
        }
    }
    return 30
}

$port = [int]([uri]$BaseUrl).Port
$appPid = Get-AppPidFromPort -Port $port
if (-not $appPid) {
    Write-Host "Nao foi possivel encontrar o processo escutando na porta $port. Inicie a API primeiro."
    exit 1
}

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$outDir = Join-Path $PSScriptRoot "results"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$metricsPath = Join-Path $outDir "perf-$timestamp.csv"
$k6OutPath = Join-Path $outDir "k6-$timestamp.txt"

$k6Script = Join-Path $PSScriptRoot "fastpix.k6.js"

$k6Args = @(
    "run",
    "-e", "BASE_URL=$BaseUrl",
    "-e", "VUS=$Vus",
    "-e", "DURATION=$Duration",
    "-e", "CLIENT_ID=$ClientId",
    "-e", "CLIENT_SECRET=$ClientSecret",
    $k6Script
)

if ($AccessToken) {
    $k6Args += @("-e", "ACCESS_TOKEN=$AccessToken")
}

Write-Host "Iniciando k6..."
$k6 = Start-Process -FilePath "k6" -ArgumentList $k6Args -NoNewWindow -PassThru -RedirectStandardOutput $k6OutPath

$totalSeconds = Parse-DurationSeconds -Value $Duration
Write-Host "Coletando metricas por $totalSeconds segundos..."

"timestamp,proc_cpu_percent,proc_working_set_bytes,proc_private_bytes,proc_io_read_bytes_sec,proc_io_write_bytes_sec,disk_bytes_sec,net_bytes_total_sec" |
    Out-File -FilePath $metricsPath -Encoding ascii

$baseline = Get-ProcessMetrics -TargetPid $appPid
for ($i = 0; $i -lt $totalSeconds; $i += $SampleIntervalSec) {
    Start-Sleep -Seconds $SampleIntervalSec
    $current = Get-ProcessMetrics -TargetPid $appPid

    $cpuDelta = $current.CpuSeconds - $baseline.CpuSeconds
    $procCpu = 0
    if ($cpuDelta -ge 0) {
        $procCpu = ($cpuDelta / $SampleIntervalSec) * 100 / [Environment]::ProcessorCount
    }

    $procWs = $current.WorkingSetBytes
    $procPriv = $current.PrivateBytes
    $procRead = ($current.IOReadBytes - $baseline.IOReadBytes) / $SampleIntervalSec
    $procWrite = ($current.IOWriteBytes - $baseline.IOWriteBytes) / $SampleIntervalSec

    $disk = Get-DiskBytesPerSec
    $net = Get-NetworkBytesPerSec

    $baseline = $current

    $line = "{0},{1},{2},{3},{4},{5},{6},{7}" -f `
        (Get-Date).ToString("o"),
        [math]::Round($procCpu, 2),
        [math]::Round($procWs, 0),
        [math]::Round($procPriv, 0),
        [math]::Round($procRead, 2),
        [math]::Round($procWrite, 2),
        [math]::Round($disk, 2),
        [math]::Round($net, 2)

    Add-Content -Path $metricsPath -Value $line
}

Write-Host "Aguardando k6 terminar..."
$k6.WaitForExit()

Write-Host "Benchmark concluido."
Write-Host "k6: $k6OutPath"
Write-Host "metricas: $metricsPath"
