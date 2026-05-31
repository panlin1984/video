namespace VideoHub.Core.DTOs;

/// <summary>IMS server-side request to generate a short-lived play token</summary>
public class RegisterTokenRequest
{
    public string ApiKey { get; set; } = string.Empty;
    public Guid VideoId { get; set; }
    public int ExpiryMinutes { get; set; } = 30;
}
