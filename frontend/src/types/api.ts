// 与后端 PascalCase DTO 对齐（PropertyNamingPolicy = null）

export interface RegisterRequest {
  Username: string
  Email: string
  Password: string
}

export interface LoginRequest {
  UsernameOrEmail: string
  Password: string
}

export interface AuthResponse {
  AccessToken: string
  RefreshToken: string
  User: UserDto
}

export interface RefreshTokenRequest {
  Token: string
}

export interface UserDto {
  Id: number
  Username: string
  Email: string
  Role: string
}

export interface VideoListItem {
  Id: string
  Title: string
  ThumbnailUrl: string | null
  Duration: number | null
  ViewCount: number
  Status: string // "Pending" | "Transcoding" | "Ready" | "Failed"
  UploaderName: string
  CategoryName: string | null
  CreatedAt: string
  FileSize: number
  StoragePath: string
  HlsBasePath: string | null
  UploaderId: number
  OriginalFileName: string
  UpdatedAt: string
  Visibility: string
}

export interface VideoDetail {
  Id: string
  Title: string
  Description: string | null
  ThumbnailUrl: string | null
  Duration: number | null
  ViewCount: number
  Status: string
  Uploader: UserDto
  CategoryName: string | null
  CategoryId: number | null
  PlayUrls: HlsPlayUrls | null
  TranscodeTasks: TranscodeTaskDto[]
  CreatedAt: string
  FileSize: number
  StoragePath: string
  HlsBasePath: string | null
  OriginalFileName: string
  Visibility: string
}
  Master: string
  Q360p: string | null
  Q720p: string | null
  Q1080p: string | null
}

export interface TranscodeTaskDto {
  Quality: string
  Status: string // "Pending" | "Running" | "Done" | "Failed"
  Progress: number
  ErrorMessage: string | null
}

export interface VideoQueryParams {
  Search?: string
  CategoryId?: number
  Status?: string
  UserId?: number
  DateFrom?: string
  DateTo?: string
  DurationMin?: number
  DurationMax?: number
  ViewCountMin?: number
  ViewCountMax?: number
  SortBy?: string
  SortOrder?: string
  Page?: number
  PageSize?: number
}

export interface PagedResult<T> {
  Items: T[]
  Total: number
  Page: number
  PageSize: number
}

export interface CreateVideoRequest {
  Title: string
  Description?: string
  CategoryId?: number
}

export interface UpdateVideoRequest {
  Title?: string
  Description?: string
  CategoryId?: number
}

export interface UpdateVideoStatusRequest {
  Status: string
}

export interface BatchDeleteRequest {
  VideoIds: string[]
}

export interface BatchUpdateCategoryRequest {
  VideoIds: string[]
  CategoryId: number
}

// 分类
export interface CategoryDto {
  Id: number
  Name: string
  Slug: string
  Description: string | null
  SortOrder: number
  VideoCount: number
}

export interface CategoryDetailDto {
  Id: number
  Name: string
  Slug: string
  Description: string | null
  SortOrder: number
  VideoCount: number
}

export interface CreateCategoryRequest {
  Name: string
  Slug: string
  Description?: string
  SortOrder?: number
}

export interface UpdateCategoryRequest {
  Name: string
  Slug: string
  Description?: string
  SortOrder?: number
}

// 上传
export interface InitUploadRequest {
  FileName: string
  TotalChunks: number
}

export interface InitUploadResponse {
  UploadId: string
}

export interface UploadStatusResponse {
  UploadId: string
  UploadedChunks: number[]
  TotalChunks: number
}

export interface CompleteUploadRequest {
  UploadId: string
  Title: string
  Description?: string
  CategoryId?: number
}

// 管理统计
export interface DashboardStats {
  TotalVideos: number
  ReadyVideos: number
  PendingVideos: number
  FailedVideos: number
  TotalCategories: number
  TotalUsers: number
  TotalStorageBytes: number
  TotalViewCount: number
  CategoryStats: CategoryStat[]
}

export interface DashboardOverview {
  Counts: DashboardOverviewCounts
  Recent24Hours: DashboardRecentCounts
  QualityStats: DashboardQualityStat[]
  SourceHealth: DashboardSourceHealth
  Storage: DashboardStorageBreakdown
  RecentFailed: DashboardVideoSummary[]
  RecentUploads: DashboardVideoSummary[]
  RecentCompleted: DashboardVideoSummary[]
  CategoryStats: CategoryStat[]
  SystemMetrics: SystemMetrics
}

export interface DashboardOverviewCounts {
  TotalVideos: number
  ReadyVideos: number
  PendingVideos: number
  TranscodingVideos: number
  FailedVideos: number
}

export interface DashboardRecentCounts {
  Uploaded: number
  Completed: number
  Failed: number
}

export interface DashboardQualityStat {
  Quality: string
  DoneCount: number
}

export interface DashboardSourceHealth {
  ReadyTotal: number
  Available: number
  Abnormal: number
}

export interface DashboardStorageBreakdown {
  OriginalBytes: number
  HlsBytes: number
  ThumbnailBytes: number
  TempBytes: number
  TotalBytes: number
}

export interface DashboardVideoSummary {
  Id: string
  Title: string
  Status: string
  Uploader: string | null
  Category: string | null
  CreatedAt: string
  UpdatedAt: string
  FileSize: number
  ErrorMessage: string | null
}

export interface CategoryStat {
  CategoryId: number
  CategoryName: string
  VideoCount: number
}

export interface StorageUsage {
  UsedBytes: number
  VideoFileCount: number
  ThumbnailFileCount: number
}

export interface UploadTrendItem {
  Date: string
  Count: number
  TotalSizeBytes: number
}

export interface TopViewedVideo {
  Id: string
  Title: string
  ViewCount: number
  ThumbnailUrl: string | null
}

// System metrics
export interface SystemMetrics {
  CpuUsagePercent: number
  TotalMemoryBytes: number
  UsedMemoryBytes: number
  MemoryUsagePercent: number
  GpuUsagePercent: number | null
  GpuMemoryUsedMB: number | null
  GpuMemoryTotalMB: number | null
  GpuName: string
  DiskUsagePercent: number
  DiskTotalBytes: number
  DiskFreeBytes: number
  Timestamp: string
  ActiveTranscodeJobs: number
}

// Transcode queue status
export interface TranscodeQueueVideo {
  Id: string
  Title: string
  Status: string
  Uploader: string
  UpdatedAt?: string
  CreatedAt?: string
  Tasks: TranscodeQueueTask[]
  QueuePosition?: number
}

export interface TranscodeQueueTask {
  Quality: string
  Status: string
  Progress: number
  StartedAt?: string
  ErrorMessage?: string | null
}

export interface TranscodeQueueStatus {
  ActiveVideos: TranscodeQueueVideo[]
  PendingVideos: TranscodeQueueVideo[]
  FailedVideos: TranscodeQueueVideo[]
  QueueLength: number
  ActiveCount: number
}

// ===== Settings =====
export interface TranscodeEngineSettings {
  Qualities: TranscodeQualitySetting[]
  GpuMode: string
  GpuConcurrency: number
  CpuConcurrency: number
  FfmpegPath: string
  EnableEncryption: boolean
}

export interface TranscodeQualitySetting {
  Quality: string
  Enabled: boolean
  VideoBitrate: number
  AudioBitrate: number
  Width: number
  Height: number
  GpuCq: number
  CpuCrf: number
}

export interface SettingsResponse {
  TranscodeEngine: TranscodeEngineSettings
}

export interface UpdateSettingsRequest {
  TranscodeEngine?: TranscodeEngineSettings
}

// ===== User Management =====
export interface UserListItem {
  Id: number
  Username: string
  Email: string
  Role: string
  CreatedAt: string
}

// ===== API Keys =====
export interface ApiKeyItem {
  Id: number
  Key: string
  Name: string
  VideoId: string | null
  IsActive: boolean
  CreatedAt: string
}
