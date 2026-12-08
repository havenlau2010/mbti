import { api } from '../api/client'

const CHANNEL_STORAGE_KEY = 'mindprism_channel'

export function captureChannelFromUrl(): string {
  try {
    const params = new URLSearchParams(window.location.search)
    const raw = params.get('ch') || params.get('utm_source')
    if (raw) {
      const cleaned = raw.trim().replace(/[^a-zA-Z0-9_-]/g, '').slice(0, 36).toLowerCase()
      if (cleaned) {
        localStorage.setItem(CHANNEL_STORAGE_KEY, cleaned)
        return cleaned
      }
    }
  } catch {
    // ignore
  }
  return getChannel()
}

export function getChannel(): string {
  try {
    return localStorage.getItem(CHANNEL_STORAGE_KEY) || 'direct'
  } catch {
    return 'direct'
  }
}

export function trackFunnelEvent(
  eventName: 'HomeView' | 'QuizStart' | 'CheckoutOpen',
  targetId?: string
): void {
  try {
    if (eventName === 'HomeView') {
      const flagKey = 'mindprism_tracked_home'
      if (sessionStorage.getItem(flagKey)) return
      sessionStorage.setItem(flagKey, '1')
    }
    void api.trackEvent({
      eventName,
      channel: getChannel(),
      targetId
    }).catch(() => {
      // 埋点静默失败不影响主流程
    })
  } catch {
    // ignore
  }
}
