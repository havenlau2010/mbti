<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { toPng } from 'html-to-image'
import QRCode from 'qrcode'
import { Download, X, Sparkles, Check } from 'lucide-vue-next'
import type { PersonalReportPreview } from '../api/client'
import { getGroupTheme, getTypeAvatarUrl } from '../utils/theme'

const props = defineProps<{
  open: boolean
  report: PersonalReportPreview
  inviteCode?: string | null
}>()

const emit = defineEmits<{
  (e: 'close'): void
}>()

const posterRef = ref<HTMLElement | null>(null)
const qrDataUrl = ref('')
const exporting = ref(false)
const downloaded = ref(false)
const exportError = ref('')

const theme = computed(() => getGroupTheme(props.report.profile.group))

watch(
  () => [props.open, props.report.shareCode, props.inviteCode],
  async ([isOpen]) => {
    if (!isOpen) return
    downloaded.value = false
    exportError.value = ''
    const origin = window.location.origin
    const targetUrl = props.inviteCode
      ? `${origin}/compatibility/${props.inviteCode}`
      : `${origin}/result/${props.report.shareCode}`
    try {
      qrDataUrl.value = await QRCode.toDataURL(targetUrl, {
        width: 160,
        margin: 1,
        color: { dark: '#26231E', light: '#FFFDF9' }
      })
    } catch {
      qrDataUrl.value = ''
    }
  },
  { immediate: true }
)

async function handleDownload() {
  if (!posterRef.value || exporting.value) return
  exporting.value = true
  exportError.value = ''
  try {
    const dataUrl = await toPng(posterRef.value, {
      pixelRatio: 2.5,
      cacheBust: true
    })
    const link = document.createElement('a')
    link.download = `心镜人格签-${props.report.profile.fullTypeCode}-${props.report.shareCode}.png`
    link.href = dataUrl
    link.click()
    downloaded.value = true
  } catch {
    exportError.value = '生成图片失败，请直接截屏保存签卡'
  } finally {
    exporting.value = false
  }
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="fixed inset-0 z-50 flex items-center justify-center bg-[#1F1C18]/65 p-4 backdrop-blur-sm"
      @click.self="emit('close')"
    >
      <div class="relative flex max-h-[92vh] w-full max-w-md flex-col items-center gap-4 overflow-y-auto rounded-3xl border border-[#EAE2D6] bg-[#FAF7F2] p-5 shadow-2xl">
        <div class="flex w-full items-center justify-between">
          <div class="flex items-center gap-2 text-sm font-bold text-[#26231E]">
            <Sparkles class="h-4 w-4 text-[#B68D40]" />
            <span class="font-serif-cn tracking-wide">国风人格签卡 · 适配小红书与朋友圈</span>
          </div>
          <button
            type="button"
            class="rounded-full p-1.5 text-[#8C8378] transition hover:bg-[#EDE6DA] hover:text-[#26231E]"
            @click="emit('close')"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <!-- 3:4 比例国风外衬丝绸 + 内嵌宣纸签卡 -->
        <div
          ref="posterRef"
          class="relative flex w-full max-w-[340px] flex-col p-3.5 shadow-xl"
          :style="{ background: theme.posterBg, aspectRatio: '3 / 4', borderRadius: '18px' }"
        >
          <!-- 内嵌宣纸画心 -->
          <div class="relative flex flex-1 flex-col justify-between overflow-hidden rounded-xl border border-[#E5DBC9] bg-[#FFFDF9] p-4 text-[#26231E]">
            <!-- 右上角东方月相暗纹 -->
            <svg class="pointer-events-none absolute -right-8 -top-8 h-32 w-32 opacity-12" viewBox="0 0 140 140">
              <circle cx="70" cy="70" r="56" fill="none" :stroke="theme.accentHex" stroke-width="1.5" />
              <circle cx="70" cy="70" r="38" fill="none" :stroke="theme.accentHex" stroke-width="1" stroke-dasharray="3 4" />
            </svg>

            <div>
              <!-- 顶部题头与朱砂小方印 -->
              <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-2.5">
                <div class="text-[10.5px] tracking-widest text-[#8C8378]">
                  心镜 · {{ theme.cnName }}
                </div>
                <span class="rounded border border-[#C04851]/55 bg-[#FCF2F3] px-1.5 py-0.5 font-serif-cn text-[10px] font-bold text-[#B23A43]">
                  稀有 {{ report.profile.rarity }}
                </span>
              </div>

              <!-- 署名、主称号与经典小人插图 -->
              <div class="mt-3 flex items-center justify-between gap-2">
                <div class="min-w-0 flex-1">
                  <div class="text-[11px] font-medium text-[#7A7166]">
                    {{ report.nickname ? `${report.nickname} 的本真画像` : '心镜人格本真签' }}
                  </div>
                  <div class="mt-1 flex flex-wrap items-baseline gap-2">
                    <span class="font-serif-cn text-2xl font-bold tracking-wide" :style="{ color: theme.posterAccent }">
                      {{ report.profile.fullTypeCode }}
                    </span>
                    <span class="font-serif-cn text-sm font-bold text-[#26231E]">
                      {{ report.profile.title }}
                    </span>
                  </div>
                </div>
                <img
                  :src="getTypeAvatarUrl(report.profile.typeCode)"
                  :alt="report.profile.typeCode"
                  class="h-16 w-16 shrink-0 object-contain"
                />
              </div>
              <p class="font-serif-cn mt-1.5 text-[11px] leading-relaxed text-[#59524A]">
                「{{ report.profile.motto }}」
              </p>

              <!-- 关键词签条 -->
              <div class="mt-3 flex flex-wrap gap-1.5">
                <span
                  v-for="kw in report.profile.keywords"
                  :key="kw"
                  class="rounded-md border border-[#E7DFD2] bg-[#FAF7F2] px-2 py-0.5 text-[10px] font-medium text-[#59524A]"
                >
                  {{ kw }}
                </span>
              </div>

              <!-- 四维水墨细线光谱 -->
              <div class="mt-3.5 space-y-1.5 rounded-xl border border-[#EFE8DC] bg-[#FAF7F2] p-2.5">
                <div
                  v-for="dim in report.scores.dimensions.slice(0, 4)"
                  :key="dim.key"
                  class="flex items-center gap-2 text-[10px] text-[#59524A]"
                >
                  <span class="w-10 text-right font-semibold">{{ dim.leftCode }} {{ dim.leftPercent }}%</span>
                  <div class="h-1.5 flex-1 overflow-hidden rounded-full bg-[#E6DFD3]">
                    <div
                      class="h-full rounded-full"
                      :style="{ width: dim.leftPercent + '%', backgroundColor: theme.accentHex }"
                    />
                  </div>
                  <span class="w-10 font-semibold">{{ dim.rightPercent }}% {{ dim.rightCode }}</span>
                </div>
              </div>
            </div>

            <!-- 底部二维码落款区 -->
            <div class="mt-3 flex items-center justify-between border-t border-[#EFE8DC] pt-2.5">
              <div class="pr-2">
                <div class="font-serif-cn text-[11.5px] font-bold text-[#26231E]">
                  {{ inviteCode ? '扫码与我共启「双人合盘」' : '扫码照见你的荣格八维' }}
                </div>
                <div class="mt-0.5 text-[10px] text-[#7A7166]">
                  心镜短码：<span class="font-mono font-bold" :style="{ color: theme.posterAccent }">{{ report.shareCode }}</span>
                </div>
                <div class="mt-0.5 text-[9.5px] text-[#9C9286]">
                  认知栈：{{ report.scores.functionStack.join(' · ') }}
                </div>
              </div>
              <img
                v-if="qrDataUrl"
                :src="qrDataUrl"
                alt="QR"
                class="h-14 w-14 shrink-0 rounded-lg border border-[#EAE2D6] p-0.5"
              />
            </div>
          </div>
        </div>

        <p v-if="exportError" class="text-xs text-[#B23A43]">{{ exportError }}</p>

        <button
          type="button"
          :disabled="exporting"
          class="flex w-full max-w-[340px] items-center justify-center gap-2 rounded-xl bg-[#26231E] px-4 py-3 text-sm font-semibold tracking-wide text-[#FFFDF9] transition hover:bg-[#3A352E] disabled:opacity-60"
          @click="handleDownload"
        >
          <Check v-if="downloaded" class="h-4 w-4 text-[#7BC4B2]" />
          <Download v-else class="h-4 w-4" />
          <span>{{ exporting ? '正在研墨渲染高清签卡...' : downloaded ? '已存图！可发小红书或朋友圈' : '保存高清 PNG 人格签卡' }}</span>
        </button>
      </div>
    </div>
  </Teleport>
</template>
