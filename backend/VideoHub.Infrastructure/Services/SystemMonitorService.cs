using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VideoHub.Core.Interfaces;

namespace VideoHub.Infrastructure.Services;

public class SystemMonitorService : BackgroundService, ISystemMonitor
{
    private readonly ILogger<SystemMonitorService> _logger;
    private readonly object _lock = new();
    private readonly string _nvidiaSmiPath;

    private SystemMetricsSnapshot _latest = new();
    private CpuTimes? _previousCpuTimes;
    private bool _gpuAvailable;
    private string _gpuName = "N/A";
    private double _gpuMemoryTotalMB;

    public SystemMonitorService(ILogger<SystemMonitorService> logger)
    {
        _logger = logger;
        _nvidiaSmiPath = FindNvidiaSmi();
        DetectGpu();
    }

    public SystemMetricsSnapshot GetLatestMetrics()
    {
        lock (_lock)
        {
            return _latest;
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("SystemMonitorService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
                cts.CancelAfter(8000);
                await CollectMetricsAsync(cts.Token);
            }
            catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogWarning("Metrics collection timed out, retrying next cycle");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error collecting system metrics");
            }

            await Task.Delay(2000, stoppingToken);
        }
    }

    private async Task CollectMetricsAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var cpuUsagePercent = GetCpuUsagePercent();
        var memory = GetMemoryMetrics();
        var gpu = await GetGpuMetricsAsync(ct);

        CollectDisk(out var diskTotal, out var diskFree, out var diskUsagePercent);

        var activeJobs = 0;
        try
        {
            activeJobs = Process.GetProcessesByName("ffmpeg").Length;
        }
        catch
        {
            // Process enumeration may fail under restricted accounts.
        }

        var snapshot = new SystemMetricsSnapshot
        {
            CpuUsagePercent = Math.Round(cpuUsagePercent, 1),
            TotalMemoryBytes = memory.TotalBytes,
            UsedMemoryBytes = memory.UsedBytes,
            MemoryUsagePercent = Math.Round(memory.UsagePercent, 1),
            GpuUsagePercent = gpu.Available ? Math.Round(gpu.UsagePercent, 1) : null,
            GpuMemoryUsedMB = gpu.Available ? gpu.MemoryUsedMB : null,
            GpuMemoryTotalMB = gpu.Available ? gpu.MemoryTotalMB : null,
            GpuName = _gpuName,
            DiskUsagePercent = Math.Round(diskUsagePercent, 1),
            DiskTotalBytes = diskTotal,
            DiskFreeBytes = diskFree,
            Timestamp = DateTime.UtcNow,
            ActiveTranscodeJobs = activeJobs
        };

        lock (_lock)
        {
            _latest = snapshot;
        }
    }

    private void CollectDisk(out long diskTotal, out long diskFree, out double diskUsagePercent)
    {
        diskTotal = 0;
        diskFree = 0;
        diskUsagePercent = 0;

        try
        {
            var drives = DriveInfo.GetDrives()
                .Where(d => d.DriveType == DriveType.Fixed && d.IsReady);
            var mainDrive = drives.FirstOrDefault(d => d.RootDirectory.FullName.Contains("D")) ?? drives.FirstOrDefault();
            if (mainDrive == null)
            {
                return;
            }

            diskTotal = mainDrive.TotalSize;
            diskFree = mainDrive.AvailableFreeSpace;
            diskUsagePercent = diskTotal > 0 ? (double)(diskTotal - diskFree) / diskTotal * 100 : 0;
        }
        catch
        {
            // Keep the latest collection alive even if one drive is not readable.
        }
    }

    private void DetectGpu()
    {
        if (string.IsNullOrEmpty(_nvidiaSmiPath))
        {
            _logger.LogInformation("nvidia-smi not found, GPU metrics disabled");
            return;
        }

        try
        {
            var result = RunProcessSync(_nvidiaSmiPath, "--query-gpu=name,memory.total --format=csv,noheader,nounits");
            var line = result?.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            var parts = line.Split(',');
            if (parts.Length < 2)
            {
                return;
            }

            _gpuAvailable = true;
            _gpuName = parts[0].Trim();
            double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out _gpuMemoryTotalMB);
            _logger.LogInformation("GPU detected: {GpuName}, Memory: {MemMB} MB", _gpuName, _gpuMemoryTotalMB);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "GPU detection failed via nvidia-smi");
        }
    }

    private double GetCpuUsagePercent()
    {
        if (!OperatingSystem.IsWindows() || !GetSystemTimes(out var idleTime, out var kernelTime, out var userTime))
        {
            return 0;
        }

        var current = new CpuTimes(ToUInt64(idleTime), ToUInt64(kernelTime), ToUInt64(userTime));
        var previous = _previousCpuTimes;
        _previousCpuTimes = current;

        if (previous == null)
        {
            return _latest.CpuUsagePercent;
        }

        var idleDelta = current.Idle - previous.Value.Idle;
        var kernelDelta = current.Kernel - previous.Value.Kernel;
        var userDelta = current.User - previous.Value.User;
        var totalDelta = kernelDelta + userDelta;

        if (totalDelta == 0)
        {
            return _latest.CpuUsagePercent;
        }

        var usage = (1d - (double)idleDelta / totalDelta) * 100d;
        return Math.Max(0, Math.Min(100, usage));
    }

    private static MemoryMetrics GetMemoryMetrics()
    {
        if (!OperatingSystem.IsWindows())
        {
            return new MemoryMetrics(0, 0);
        }

        var status = new MemoryStatusEx();
        if (!GlobalMemoryStatusEx(status))
        {
            return new MemoryMetrics(0, 0);
        }

        var total = (long)Math.Min(status.ullTotalPhys, long.MaxValue);
        var available = (long)Math.Min(status.ullAvailPhys, long.MaxValue);
        return new MemoryMetrics(total, Math.Max(0, total - available));
    }

    private async Task<GpuMetrics> GetGpuMetricsAsync(CancellationToken ct)
    {
        if (!_gpuAvailable || string.IsNullOrEmpty(_nvidiaSmiPath))
        {
            return GpuMetrics.Unavailable;
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _nvidiaSmiPath,
                Arguments = "--query-gpu=utilization.gpu,memory.used,memory.total --format=csv,noheader,nounits",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                return GpuMetrics.Unavailable;
            }

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();
            var timeoutTask = Task.Delay(3000, ct);
            var exitTask = Task.Run(() =>
            {
                process.WaitForExit();
                return process.ExitCode;
            }, ct);

            var completed = await Task.WhenAny(exitTask, timeoutTask);
            if (completed == timeoutTask)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                return GpuMetrics.Unavailable;
            }

            var output = (await stdoutTask).Trim();
            await stderrTask;

            if (process.ExitCode != 0)
            {
                return GpuMetrics.Unavailable;
            }

            var line = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrWhiteSpace(line))
            {
                return GpuMetrics.Unavailable;
            }

            var parts = line.Split(',');
            if (parts.Length < 3 ||
                !double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var usage) ||
                !double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var usedMb) ||
                !double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var totalMb))
            {
                return GpuMetrics.Unavailable;
            }

            _gpuMemoryTotalMB = totalMb;
            return new GpuMetrics(true, Math.Max(0, Math.Min(100, usage)), usedMb, totalMb);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            return GpuMetrics.Unavailable;
        }
    }

    private static string? RunProcessSync(string fileName, string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                return null;
            }

            var output = process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit(5000);

            return process.ExitCode == 0 ? output.Trim() : null;
        }
        catch
        {
            return null;
        }
    }

    private static string FindNvidiaSmi()
    {
        var candidates = new[]
        {
            @"C:\Program Files\NVIDIA Corporation\NVSMI\nvidia-smi.exe",
            @"C:\Windows\System32\nvidia-smi.exe"
        };

        foreach (var path in candidates)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "where.exe",
                Arguments = "nvidia-smi",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                return string.Empty;
            }

            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit(3000);
            if (process.ExitCode == 0 && !string.IsNullOrEmpty(output))
            {
                return output.Split('\n')[0].Trim();
            }
        }
        catch
        {
            // No NVIDIA CLI on PATH.
        }

        return string.Empty;
    }

    private static ulong ToUInt64(FILETIME time)
    {
        return ((ulong)time.dwHighDateTime << 32) | time.dwLowDateTime;
    }

    private readonly record struct CpuTimes(ulong Idle, ulong Kernel, ulong User);

    private readonly record struct MemoryMetrics(long TotalBytes, long UsedBytes)
    {
        public double UsagePercent => TotalBytes > 0 ? (double)UsedBytes / TotalBytes * 100 : 0;
    }

    private readonly record struct GpuMetrics(bool Available, double UsagePercent, double MemoryUsedMB, double MemoryTotalMB)
    {
        public static GpuMetrics Unavailable => new(false, 0, 0, 0);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint dwLowDateTime;
        public uint dwHighDateTime;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class MemoryStatusEx
    {
        public uint dwLength = (uint)Marshal.SizeOf(typeof(MemoryStatusEx));
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out FILETIME lpIdleTime, out FILETIME lpKernelTime, out FILETIME lpUserTime);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx([In, Out] MemoryStatusEx lpBuffer);
}
