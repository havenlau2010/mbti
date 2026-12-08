<script setup lang="ts">
import { computed, nextTick, ref, watch } from 'vue'
import { toPng } from 'html-to-image'
import QRCode from 'qrcode'
import { Download, X, Sparkles, Check } from 'lucide-vue-next'

const props = defineProps<{
  open: boolean
  primaryShareCode: string
  ownerLabel: string
  litTypes: { typeCode: string; count: number }[]
  missingRecommended: string[]
}>()

const emit = defineEmits<{
  (e: 'close'): void
}>()

const all16Types = [
  'INTJ', 'INTP', 'ENTJ', 'ENTP',
  'INFJ', 'INFP', 'ENFJ', 'ENFP',
  'ISTJ', 'ISFJ', 'ESTJ', 'ESFJ',
  'ISTP', 'ISFP', 'ESTP', 'ESFP'
]

const posterRef = ref<HTMLElement | null>(null)
const qrDataUrl = ref('')
const renderedDataUrl = ref('')
const exporting = ref(false)
const downloaded = ref(false)

const litMap = computed(() => {
  const m = new Map<string, number>()
  for (const item of props.litTypes) {
    m.set(item.typeCode.toUpperCase(), item.count)
  }
  return m
})

async function renderPoster() {
  if (!posterRef.value) return
  try {
    await nextTick()
    await new Promise((r) => setTimeout(r, 120))
    if (!posterRef.value) return
    renderedDataUrl.value = await toPng(posterRef.value, { pixelRatio: 2.5, cacheBust: true })
  } catch {
    // fallback to DOM
  }
}

watch(
  () => [props.open, props.primaryShareCode],
  async ([isOpen]) => {
    if (!isOpen) return
    downloaded.value = false
    renderedDataUrl.value = ''
    const url = props.primaryShareCode
      ? `${window.location.origin}/pair/${props.primaryShareCode}`
      : window.location.origin
    try {
      qrDataUrl.value = await QRCode.toDataURL(url, {
        width: 140,
        margin: 1,
        color: { dark: '#26231E', light: '#FFFDF9' }
      })
    } catch {
      qrDataUrl.value = ''
    }
    await renderPoster()
  },
  { immediate: true }
)

async function handleDownload() {
  if (exporting.value) return
  exporting.value = true
  try {
    let dataUrl = renderedDataUrl.value
    if (!dataUrl && posterRef.value) {
      dataUrl = await toPng(posterRef.value, { pixelRatio: 2.5, cacheBust: true })
      renderedDataUrl.value = dataUrl
    }
    if (!dataUrl) return
    const link = document.createElement('a')
    link.download = `心镜好友星图-${props.litTypes.length}of16.png`
    link.href = dataUrl
    link.click()
    downloaded.value = true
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
            <span class="font-serif-cn tracking-wide">朋友圈 16 型灵魂收集星图</span>
          </div>
          <button
            type="button"
            class="rounded-full p-1.5 text-[#8C8378] hover:bg-[#EDE6DA] hover:text-[#26231E]"
            @click="emit('close')"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <img
          v-if="renderedDataUrl"
          :src="renderedDataUrl"
          alt="16型灵魂收集星图"
          class="w-full max-w-[340px] rounded-[18px] shadow-xl"
        />

        <div
          ref="posterRef"
          :class="renderedDataUrl ? 'pointer-events-none fixed -left-[9999px] top-0 w-[340px]' : 'relative flex w-full max-w-[340px]'"
          class="flex-col p-3.5 shadow-xl"
          style="background: linear-gradient(155deg, #274A43 0%, #3B7A6B 55%, #1E3631 100%); aspect-ratio: 3 / 4; border-radius: 18px;"
        >
          <div class="relative flex flex-1 flex-col justify-between overflow-hidden rounded-xl border border-[#E5DBC9] bg-[#FFFDF9] p-4 text-[#26231E]">
            <div>
              <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-2">
                <span class="text-[10.5px] tracking-widest text-[#8C8378]">心镜 · 好友灵魂星图</span>
                <span class="rounded border border-[#C04851]/55 bg-[#FCF2F3] px-1.5 py-0.5 font-serif-cn text-[10px] font-bold text-[#B23A43]">
                  已点亮 {{ litTypes.length }} / 16
                </span>
              </div>

              <div class="mt-2.5 text-center">
                <div class="font-serif-cn text-base font-bold text-[#26231E]">{{ ownerLabel }} 的朋友圈图鉴</div>
                <div class="mt-0.5 text-[10px] text-[#7A7166]">
                  {{ missingRecommended.length > 0 ? `还缺 ${missingRecommended.join(' · ')}，快来入座点亮！` : '已集齐十六型全图鉴传奇！' }}
                </div>
              </div>

              <!-- 4x4 十六型格阵 -->
              <div class="mt-3 grid grid-cols-4 gap-1.5">
                <div
                  v-for="t in all16Types"
                  :key="t"
                  class="flex flex-col items-center justify-center rounded-lg border py-2 text-center"
                  :class="litMap.has(t) ? 'border-[#3B7A6B] bg-[#EEF6F3] text-[#235347]' : 'border-dashed border-[#DFD6C7] bg-[#FAF7F2] text-[#ACA397]'"
                >
                  <span class="font-mono text-[11px] font-bold">{{ t }}</span>
                  <span class="text-[9px]">{{ litMap.has(t) ? `×${litMap.get(t)}` : '虚席' }}</span>
                </div>
              </div>
            </div>

            <div class="mt-3 flex items-center justify-between border-t border-[#EFE8DC] pt-2.5">
              <div class="pr-2">
                <div class="font-serif-cn text-[11px] font-bold text-[#26231E]">扫码测完自动点亮星图</div>
                <div class="mt-0.5 text-[9.5px] text-[#7A7166]">看看你在我朋友圈属于哪一型</div>
              </div>
              <img
                v-if="qrDataUrl"
                :src="qrDataUrl"
                alt="QR"
                class="h-13 w-13 shrink-0 rounded-lg border border-[#EAE2D6] p-0.5"
              />
            </div>
          </div>
        </div>

        <p v-if="renderedDataUrl" class="text-[11px] text-[#7A7166]">
          📱 手机 / 微信端请<strong>长按上方星图</strong>保存至相册发朋友圈寻人
        </p>

        <button
          type="button"
          :disabled="exporting"
          class="flex w-full max-w-[340px] items-center justify-center gap-2 rounded-xl bg-[#26231E] px-4 py-3 text-sm font-semibold text-[#FFFDF9] hover:bg-[#3A352E] disabled:opacity-60"
          @click="handleDownload"
        >
          <Check v-if="downloaded" class="h-4 w-4 text-[#7BC4B2]" />
          <Download v-else class="h-4 w-4" />
          <span>{{ exporting ? '正在生成星图...' : downloaded ? '已存图！快去朋友圈寻人' : '保存高清 16 型寻人星图' }}</span>
        </button>
      </div>
    </div>
  </Teleport>
</template>
