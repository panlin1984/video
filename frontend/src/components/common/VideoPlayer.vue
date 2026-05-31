<template>
  <div class="video-player" ref="playerWrap">
    <video
      ref="videoEl"
      :poster="poster"
      controls
      style="width: 100%; height: 100%; background: #000"
    />
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, onBeforeUnmount, watch, nextTick } from 'vue'
import Hls from 'hls.js'

const props = defineProps<{
  src?: string
  poster?: string
}>()

const videoEl = ref<HTMLVideoElement>()
const playerWrap = ref<HTMLDivElement>()
let hls: Hls | null = null

function destroyHls() {
  if (hls) {
    hls.destroy()
    hls = null
  }
}

function getToken(): string | null {
  return localStorage.getItem('accessToken')
}

function buildAuthUrl(url: string): string {
  const token = getToken()
  if (!token) return url
  const sep = url.includes('?') ? '&' : '?'
  return `${url}${sep}token=${encodeURIComponent(token)}`
}

function initPlayer() {
  destroyHls()
  const video = videoEl.value
  if (!video || !props.src) return

  if (Hls.isSupported()) {
    hls = new Hls({
      enableWorker: false,
      lowLatencyMode: false,
      xhrSetup: (xhr) => {
        const token = getToken()
        if (token) {
          xhr.setRequestHeader('Authorization', `Bearer ${token}`)
        }
      }
    })
    hls.loadSource(props.src)
    hls.attachMedia(video)
    hls.on(Hls.Events.MANIFEST_PARSED, () => {
      // auto play (muted)
    })
    hls.on(Hls.Events.ERROR, (_evt, data) => {
      console.error('HLS error:', data)
    })
  } else if (video.canPlayType('application/vnd.apple.mpegurl')) {
    // Safari: use query param since native HLS doesn't support custom headers
    video.src = buildAuthUrl(props.src)
  }
}

onMounted(() => {
  if (props.src) initPlayer()
})

watch(() => props.src, (newSrc) => {
  if (newSrc) {
    nextTick(() => initPlayer())
  }
})

onBeforeUnmount(() => {
  destroyHls()
})
</script>

<style scoped>
.video-player {
  width: 100%;
  aspect-ratio: 16 / 9;
  background: #000;
  position: relative;
}
</style>
