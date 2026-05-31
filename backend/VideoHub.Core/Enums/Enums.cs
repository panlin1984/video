namespace VideoHub.Core.Enums;

public enum VideoStatus
{
    Pending = 0,
    Transcoding = 1,
    Ready = 2,
    Failed = 3
}

public enum TranscodeTaskStatus
{
    Pending = 0,
    Running = 1,
    Done = 2,
    Failed = 3
}

public enum UserRole
{
    User = 0,
    Admin = 1
}

public enum VideoVisibility
{
    Public = 0,
    Private = 1
}
