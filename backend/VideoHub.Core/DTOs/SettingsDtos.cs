using System.Text.Json.Serialization;

namespace VideoHub.Core.DTOs;

/// <summary>转码引擎配置</summary>
public class TranscodeEngineSettings
{
    [JsonPropertyName("Qualities")]
    public List<TranscodeQualitySetting> Qualities { get; set; } = DefaultQualities();

    [JsonPropertyName("GpuMode")]
    public string GpuMode { get; set; } = "auto"; // "auto" | "force-gpu" | "force-cpu"

    [JsonPropertyName("GpuConcurrency")]
    public int GpuConcurrency { get; set; } = 4;

    [JsonPropertyName("CpuConcurrency")]
    public int CpuConcurrency { get; set; } = 2;

    [JsonPropertyName("FfmpegPath")]
    public string FfmpegPath { get; set; } = "C:\\ffmpeg\\bin\\ffmpeg.exe";

    [JsonPropertyName("EnableEncryption")]
    public bool EnableEncryption { get; set; } = false;

    private static List<TranscodeQualitySetting> DefaultQualities() => new()
    {
        new() { Quality = "360p", Enabled = true,  VideoBitrate = 800,  AudioBitrate = 96,  Width = 640,  Height = 360,  GpuCq = 31, CpuCrf = 28 },
        new() { Quality = "720p", Enabled = true,  VideoBitrate = 2500, AudioBitrate = 128, Width = 1280, Height = 720,  GpuCq = 28, CpuCrf = 23 },
        new() { Quality = "1080p",Enabled = false, VideoBitrate = 5000, AudioBitrate = 192, Width = 1920, Height = 1080, GpuCq = 26, CpuCrf = 20 },
    };
}

public class TranscodeQualitySetting
{
    [JsonPropertyName("Quality")]
    public string Quality { get; set; } = string.Empty;

    [JsonPropertyName("Enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("VideoBitrate")]
    public int VideoBitrate { get; set; }

    [JsonPropertyName("AudioBitrate")]
    public int AudioBitrate { get; set; }

    [JsonPropertyName("Width")]
    public int Width { get; set; }

    [JsonPropertyName("Height")]
    public int Height { get; set; }

    [JsonPropertyName("GpuCq")]
    public int GpuCq { get; set; } = 28;

    [JsonPropertyName("CpuCrf")]
    public int CpuCrf { get; set; } = 23;
}

/// <summary>设置 API 响应</summary>
public class SettingsResponse
{
    [JsonPropertyName("TranscodeEngine")]
    public TranscodeEngineSettings TranscodeEngine { get; set; } = new();
}

/// <summary>更新设置请求</summary>
public class UpdateSettingsRequest
{
    [JsonPropertyName("TranscodeEngine")]
    public TranscodeEngineSettings? TranscodeEngine { get; set; }
}
