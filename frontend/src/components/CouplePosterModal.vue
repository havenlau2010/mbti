<script setup lang="ts">
import { nextTick, ref, watch } from 'vue'
import { toPng } from 'html-to-image'
import QRCode from 'qrcode'
import { Download, X, HeartHandshake, Check } from 'lucide-vue-next'
import type { CompatibilityPreview } from '../api/client'
import { getGroupTheme } from '../utils/theme'

const props = defineProps<{
  open: boolean
  data: CompatibilityPreview
}>()

const emit = defineEmits<{
  (e: 'close'): void
}>()

const posterRef = ref<HTMLElement | null>(null)
const qrDataUrl = ref('')
const renderedDataUrl = ref('')
const exporting = ref(false)
const downloaded = ref(false)
const exportError = ref('')

async function renderPosterImage() {
  if (!posterRef.value) return
  try {
    await nextTick()
    await new Promise((r) => setTimeout(r, 120))
    if (!posterRef.value) return
    renderedDataUrl.value = await toPng(posterRef.value, {
      pixelRatio: 2.5,
      cacheBust: true
    })
  } catch {
    // 回退显示 DOM
  }
}

watch(
  () => [props.open, props.data.inviteCode],
  async ([isOpen]) => {
    if (!isOpen) return
    downloaded.value = false
    exportError.value = ''
    renderedDataUrl.value = ''
    const targetUrl = `${window.location.origin}/compatibility/${props.data.inviteCode}`
    try {
      qrDataUrl.value = await QRCode.toDataURL(targetUrl, {
        width: 150,
        margin: 1,
        color: { dark: '#26231E', light: '#FFFDF9' }
      })
    } catch {
      qrDataUrl.value = ''
    }
    await renderPosterImage()
  },
  { immediate: true }
)

async function handleDownload() {
  if (exporting.value) return
  exporting.value = true
  exportError.value = ''
  try {
    let dataUrl = renderedDataUrl.value
    if (!dataUrl && posterRef.value) {
      dataUrl = await toPng(posterRef.value, {
        pixelRatio: 2.5,
        cacheBust: true
      })
      renderedDataUrl.value = dataUrl
    }
    if (!dataUrl) throw new Error('empty')
    const link = document.createElement('a')
    link.download = `心镜良缘合盘签-${props.data.initiator.fullTypeCode}x${props.data.partner?.fullTypeCode || ''}.png`
    link.href = dataUrl
    link.click()
    downloaded.value = true
  } catch {
    exportError.value = '直接下载受限，请长按上方签卡图片保存至相册'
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
            <HeartHandshake class="h-4 w-4 text-[#C04851]" />
            <span class="font-serif-cn tracking-wide">双人良缘合盘签</span>
          </div>
          <button
            type="button"
            class="rounded-full p-1.5 text-[#8C8378] transition hover:bg-[#EDE6DA] hover:text-[#26231E]"
            @click="emit('close')"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <!-- 渲染完成的真实 PNG 签卡：微信/小红书内直接长按保存相册或转发 -->
        <img
          v-if="renderedDataUrl"
          :src="renderedDataUrl"
          alt="心镜良缘合盘签卡"
          class="w-full max-w-[340px] rounded-[18px] shadow-xl"
        />

        <!-- 3:4 国风姻缘绛红丝绸衬底 + 宣纸内框 -->
        <div
          ref="posterRef"
          :class="renderedDataUrl ? 'pointer-events-none fixed -left-[9999px] top-0 w-[340px]' : 'relative flex w-full max-w-[340px]'"
          class="flex-col p-3.5 shadow-xl"
          style="background: linear-gradient(160deg, #6E2D38 0%, #8C3B47 50%, #4D273B 100%); aspect-ratio: 3 / 4; border-radius: 18px;"
        >
          <div class="relative flex flex-1 flex-col justify-between overflow-hidden rounded-xl border border-[#E8D5D7] bg-[#FFFDF9] p-4 text-[#26231E]">
            <!-- 双环同心结意象暗纹 -->
            <svg class="pointer-events-none absolute -right-8 -top-8 h-32 w-32 opacity-12" viewBox="0 0 160 160">
              <circle cx="68" cy="80" r="46" fill="none" stroke="#C04851" stroke-width="1.5" />
              <circle cx="96" cy="80" r="46" fill="none" stroke="#B68D40" stroke-width="1.5" />
            </svg>

            <div>
              <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-2.5">
                <span class="text-[10.5px] tracking-widest text-[#8C8378]">心镜 · 双人合盘卷</span>
                <span class="rounded border border-[#C04851]/55 bg-[#FCF2F3] px-1.5 py-0.5 font-serif-cn text-[10px] font-bold text-[#B23A43]">
                  良缘合盘
                </span>
              </div>

              <!-- 双方人物卡与契合圆印 -->
              <div class="mt-3.5 flex items-center justify-between gap-1.5 rounded-2xl border border-[#EFE6DC] bg-[#FAF6F0] p-3">
                <div class="w-23 text-center">
                  <span class="inline-block rounded-md px-2 py-0.5 text-[10.5px] font-bold" :class="getGroupTheme(data.initiator.group).badgeBg">
                    {{ data.initiator.fullTypeCode }}
                  </span>
                  <div class="font-serif-cn mt-1.5 truncate text-xs font-bold text-[#26231E]">{{ data.initiator.nickname }}</div>
                  <div class="text-[10px] text-[#8C8378]">{{ data.initiator.title }}</div>
                </div>

                <div class="flex flex-col items-center">
                  <div class="flex h-15 w-15 flex-col items-center justify-center rounded-full border-2 border-[#C04851]/60 bg-[#FFFDF9] shadow-2xs">
                    <span class="font-serif-cn text-lg font-bold text-[#B23A43]">{{ data.overallScore }}<span class="text-[10px]">%</span></span>
                    <span class="text-[9px] text-[#8C8378]">默契指数</span>
                  </div>
                </div>

                <div v-if="data.partner" class="w-23 text-center">
                  <span class="inline-block rounded-md px-2 py-0.5 text-[10.5px] font-bold" :class="getGroupTheme(data.partner.group).badgeBg">
                    {{ data.partner.fullTypeCode }}
                  </span>
                  <div class="font-serif-cn mt-1.5 truncate text-xs font-bold text-[#26231E]">{{ data.partner.nickname }}</div>
                  <div class="text-[10px] text-[#8C8378]">{{ data.partner.title }}</div>
                </div>
              </div>

              <div class="mt-3 text-center">
                <span class="inline-block rounded-full border border-[#E5C6C9] bg-[#FCF3F4] px-3.5 py-0.5 font-serif-cn text-xs font-bold text-[#A3333C]">
                  「{{ data.relationArchetype }}」
                </span>
              </div>

              <!-- 2 条核心默契判词 -->
              <div class="mt-3 space-y-2 rounded-xl border border-[#EFE8DC] bg-[#FAF7F2] p-3 text-[10.5px] leading-relaxed text-[#4A433B]">
                <div v-for="(pt, i) in data.freeSparkPoints.slice(0, 2)" :key="i" class="line-clamp-3">
                  · {{ pt }}
                </div>
              </div>
            </div>

            <!-- 底部二维码 -->
            <div class="mt-3 flex items-center justify-between border-t border-[#EFE8DC] pt-2.5">
              <div class="pr-2">
                <div class="font-serif-cn text-[11.5px] font-bold text-[#26231E]">扫码查阅双人相处说明书</div>
                <div class="mt-0.5 text-[10px] text-[#7A7166]">合盘码：<span class="font-mono font-bold text-[#B23A43]">{{ data.inviteCode }}</span></div>
                <div class="mt-0.5 text-[9.5px] text-[#9C9286]">心镜 · 照见彼此相处之道</div>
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

        <p v-if="renderedDataUrl" class="text-[11px] text-[#7A7166]">
          📱 手机 / 微信端请<strong>长按上方签卡图片</strong>保存至相册或直接转发好友
        </p>
        <p v-if="exportError" class="text-xs text-[#B23A43]">{{ exportError }}</p>

        <button
          type="button"
          :disabled="exporting"
          class="flex w-full max-w-[340px] items-center justify-center gap-2 rounded-xl bg-[#26231E] px-4 py-3 text-sm font-semibold tracking-wide text-[#FFFDF9] transition hover:bg-[#3A352E] disabled:opacity-60"
          @click="handleDownload"
        >
          <Check v-if="downloaded" class="h-4 w-4 text-[#7BC4B2]" />
          <Download v-else class="h-4 w-4" />
          <span>{{ exporting ? '正在研墨渲染合盘签...' : downloaded ? '已存图！快去分享你们的默契' : '保存高清 PNG 合盘签卡' }}</span>
        </button>
      </div>
    </div>
  </Teleport>
</template>
