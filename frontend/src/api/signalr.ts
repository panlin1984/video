import { HubConnectionBuilder, HubConnection, LogLevel } from '@microsoft/signalr'
import { useAuthStore } from '@/stores/auth'

type ProgressCallback = (data: { videoId: string; quality: string; percent: number }) => void
type CompletionCallback = (data: { videoId: string; status: string }) => void

class TranscodeSignalR {
  private connection: HubConnection | null = null
  private progressCallbacks: ProgressCallback[] = []
  private completionCallbacks: CompletionCallback[] = []
  private connectedVideoIds = new Set<string>()

  async connect(): Promise<void> {
    if (this.connection && this.connection.state === 'Connected') return

    const authStore = useAuthStore()
    const token = authStore.accessToken

    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/transcode', {
        accessTokenFactory: () => token || '',
        transport: 1 // WebSocketOnly
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(LogLevel.Warning)
      .build()

    this.connection.on('ReceiveProgress', (data: { videoId: string; quality: string; percent: number }) => {
      this.progressCallbacks.forEach(cb => cb(data))
    })

    this.connection.on('TranscodeCompleted', (data: { videoId: string; status: string }) => {
      this.completionCallbacks.forEach(cb => cb(data))
      // Leave group after completion
      this.leaveVideoGroup(data.videoId)
    })

    this.connection.onreconnected(async () => {
      // Rejoin all groups after reconnection
      for (const videoId of this.connectedVideoIds) {
        try {
          await this.connection!.invoke('JoinVideoGroup', videoId)
        } catch { }
      }
    })

    try {
      await this.connection.start()
      console.log('[SignalR] Transcode hub connected')
    } catch (err) {
      console.error('[SignalR] Failed to connect to transcode hub:', err)
    }
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      await this.connection.stop()
      this.connection = null
      this.connectedVideoIds.clear()
    }
  }

  async joinVideoGroup(videoId: string): Promise<void> {
    if (!this.connection || this.connection.state !== 'Connected') {
      await this.connect()
    }
    if (this.connection && !this.connectedVideoIds.has(videoId)) {
      try {
        await this.connection.invoke('JoinVideoGroup', videoId)
        this.connectedVideoIds.add(videoId)
      } catch (err) {
        console.error(`[SignalR] Failed to join video group ${videoId}:`, err)
      }
    }
  }

  async leaveVideoGroup(videoId: string): Promise<void> {
    if (this.connection && this.connectedVideoIds.has(videoId)) {
      try {
        await this.connection.invoke('LeaveVideoGroup', videoId)
      } catch { }
      this.connectedVideoIds.delete(videoId)
    }
  }

  onProgress(callback: ProgressCallback): void {
    this.progressCallbacks.push(callback)
  }

  offProgress(callback: ProgressCallback): void {
    this.progressCallbacks = this.progressCallbacks.filter(cb => cb !== callback)
  }

  onCompleted(callback: CompletionCallback): void {
    this.completionCallbacks.push(callback)
  }

  offCompleted(callback: CompletionCallback): void {
    this.completionCallbacks = this.completionCallbacks.filter(cb => cb !== callback)
  }

  get isConnected(): boolean {
    return this.connection?.state === 'Connected'
  }
}

export const transcodeHub = new TranscodeSignalR()
