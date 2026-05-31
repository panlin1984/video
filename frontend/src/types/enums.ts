export enum VideoStatus {
  Pending = 0,
  Transcoding = 1,
  Ready = 2,
  Failed = 3
}

export enum TranscodeTaskStatus {
  Pending = 0,
  Running = 1,
  Done = 2,
  Failed = 3
}

export enum UserRole {
  User = 0,
  Admin = 1
}

export const StatusLabel: Record<string, string> = {
  Pending: '等待中',
  Transcoding: '转码中',
  Ready: '已就绪',
  Failed: '失败'
}

export const StatusColor: Record<string, string> = {
  Pending: 'warning',
  Transcoding: 'primary',
  Ready: 'success',
  Failed: 'danger'
}
