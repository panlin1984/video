# test-gpu-wmi.ps1 - Test GPU monitoring via WMI
$ErrorActionPreference = 'SilentlyContinue'

# GPU utilization via WMI performance counters
$gpuEngines = Get-CimInstance -ClassName Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine -Namespace root/cimv2
$gpu3d = $gpuEngines | Where-Object { $_.Name -match 'engtype_3D' }
$gpuUsage3D = ($gpu3d | Measure-Object -Property UtilizationPercentage -Sum).Sum

# GPU Encode usage
$gpuEncode = $gpuEngines | Where-Object { $_.Name -match 'engtype_VideoEncode' }
$gpuUsageEncode = ($gpuEncode | Measure-Object -Property UtilizationPercentage -Sum).Sum

$gpuUsageTotal = [Math]::Min(100, $gpuUsage3D + $gpuUsageEncode)

Write-Output "GPU 3D: $gpuUsage3D%"
Write-Output "GPU Encode: $gpuUsageEncode%"
Write-Output "GPU Total: $gpuUsageTotal%"

# GPU name and memory via Win32_VideoController
$gpu = Get-CimInstance Win32_VideoController | Where-Object { $_.Name -match 'NVIDIA' }
if ($gpu) {
    Write-Output "GPU Name: $($gpu.Name)"
    Write-Output "GPU Memory (AdapterRAM): $([math]::Round($gpu.AdapterRAM / 1MB)) MB"

    # Check DedicatedUsage from GPU process counters
    $gpuProcess = Get-CimInstance -ClassName Win32_PerfFormattedData_GPUPerformanceCounters_GPUGraphics -Namespace root/cimv2
    if ($gpuProcess) {
        $dedicated = ($gpuProcess | Measure-Object -Property DedicatedUsage -Sum).Sum
        Write-Output "GPU DedicatedUsage: $([math]::Round($dedicated / 1MB)) MB"
    }
}

# System CPU
$cpu = Get-CimInstance Win32_Processor
Write-Output "CPU Load: $($cpu.LoadPercentage)%"

# System Memory
$os = Get-CimInstance Win32_OperatingSystem
$totalMemMB = [math]::Round($os.TotalVisibleMemorySize / 1024)
$freeMemMB = [math]::Round($os.FreePhysicalMemory / 1024)
$usedMemMB = $totalMemMB - $freeMemMB
$memPercent = [math]::Round($usedMemMB / $totalMemMB * 100, 1)
Write-Output "Memory: $usedMemMB MB / $totalMemMB MB ($memPercent%)"
