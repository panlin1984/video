namespace VideoHub.Core.Interfaces;

public interface ISystemMonitor
{
    SystemMetricsSnapshot GetLatestMetrics();
}

public class SystemMetricsSnapshot
{
    public double CpuUsagePercent { get; set; }
    public long TotalMemoryBytes { get; set; }
    public long UsedMemoryBytes { get; set; }
    public double MemoryUsagePercent { get; set; }
    public double? GpuUsagePercent { get; set; }
    public double? GpuMemoryUsedMB { get; set; }
    public double? GpuMemoryTotalMB { get; set; }
    public string GpuName { get; set; } = "N/A";
    public double DiskUsagePercent { get; set; }
    public long DiskTotalBytes { get; set; }
    public long DiskFreeBytes { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public int ActiveTranscodeJobs { get; set; }
}
