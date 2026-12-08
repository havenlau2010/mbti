<script setup lang="ts">
import { nextTick, ref } from 'vue'
import { toPng } from 'html-to-image'
import { Sun, Share2, X, Download, Check } from 'lucide-vue-next'
import type { DailyMindCard } from '../api/client'

const props = defineProps<{
  card: DailyMindCard
}>()

const modalOpen = ref(false)
const posterRef = ref<HTMLElement | null>(null)
const renderedDataUrl = ref('')
const downloaded = ref(false)

async function openDailyPoster() {
  modalOpen.value = true
  downloaded.value = false
  renderedDataUrl.value = ''
  await nextTick()
  await new Promise((r) => setTimeout(r, 100))
  if (posterRef.value) {
    try {
      renderedDataUrl.value = await toPng(posterRef.value, { pixelRatio: 2.5, cacheBust: true })
    } catch {
      // ignore
    }
  }
}

function handleDownload() {
  if (!renderedDataUrl.value) return
  const link = document.createElement('a')
  link.download = `心镜日签-${props.card.typeBadge}-${props.card.dateLabel}.png`
  link.href = renderedDataUrl.value
  link.click()
  downloaded.value = true
}
</script>

<template>
  <div class="paper-card rounded-3xl p-5 sm:p-6">
    <div class="flex flex-wrap items-center justify-between gap-2">
      <div class="flex items-center gap-2">
        <Sun class="h-4 w-4 text-[#B68D40]" />
        <span class="font-serif-cn text-sm font-bold text-[#26231E]">东方每日心镜签</span>
        <span class="rounded-full border border-[#DFC9A3] bg-[#FAF5EB] px-2.5 py-0.5 font-mono text-[10px] font-bold text-[#8C6223]">
          {{ card.dateLabel }} · {{ card.typeBadge }}
        </span>
      </div>

      <button
        type="button"
        class="inline-flex items-center gap-1 rounded-full border border-[#DFD6C7] bg-[#FFFDF9] px-3 py-1 text-[11px] font-semibold text-[#4A433B] hover:border-[#B23A43] hover:text-[#B23A43]"
        @click="openDailyPoster"
      >
        <Share2 class="h-3 w-3" />
        <span>生成早安日签</span>
      </button>
    </div>

    <div class="font-serif-cn mt-3 text-base font-bold text-[#26231E]">{{ card.headline }}</div>
    <div class="mt-2.5 grid gap-2 text-xs sm:grid-cols-2">
      <div class="rounded-xl bg-[#EEF6F3] px-3 py-2 text-[#2D6659]">
        <strong>宜：</strong>{{ card.suitable }}
      </div>
      <div class="rounded-xl bg-[#FCF3F4] px-3 py-2 text-[#A3333C]">
        <strong>忌：</strong>{{ card.avoid }}
      </div>
    </div>
    <p class="mt-2.5 text-xs leading-relaxed text-[#59524A]">{{ card.prescription }}</p>
    <p class="font-serif-cn mt-2 text-right text-[11px] text-[#8C8378]">{{ card.quote }}</p>

    <Teleport to="body">
      <div
        v-if="modalOpen"
        class="fixed inset-0 z-50 flex items-center justify-center bg-[#1F1C18]/65 p-4 backdrop-blur-sm"
        @click.self="modalOpen = false"
      >
        <div class="relative flex w-full max-w-sm flex-col items-center gap-4 rounded-3xl border border-[#EAE2D6] bg-[#FAF7F2] p-5 shadow-2xl">
          <div class="flex w-full items-center justify-between">
            <span class="font-serif-cn text-sm font-bold text-[#26231E]">今日心镜早安签</span>
            <button type="button" class="rounded-full p-1 text-[#8C8378]" @click="modalOpen = false">
              <X class="h-5 w-5" />
            </button>
          </div>

          <img v-if="renderedDataUrl" :src="renderedDataUrl" alt="今日心镜日签" class="w-full max-w-[300px] rounded-2xl shadow-lg" />

          <div
            ref="posterRef"
            :class="renderedDataUrl ? 'pointer-events-none fixed -left-[9999px] top-0 w-[300px]' : 'w-full max-w-[300px]'"
            class="rounded-2xl p-4 shadow-lg"
            style="background: linear-gradient(155deg, #2D5A50 0%, #1F3D37 100%);"
          >
            <div class="rounded-xl border border-[#DFC9A3]/60 bg-[#FFFDF9] p-4 text-[#26231E]">
              <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-2 text-[10px] text-[#8C8378]">
                <span>心镜 · 每日处方</span>
                <span class="font-mono font-bold text-[#B23A43]">{{ card.dateLabel }}</span>
              </div>
              <div class="mt-3 text-center">
                <span class="rounded-full bg-[#EEF6F3] px-2.5 py-0.5 font-mono text-[10px] font-bold text-[#2D6659]">
                  {{ card.typeBadge }}
                </span>
                <div class="font-serif-cn mt-2 text-base font-bold">{{ card.headline }}</div>
              </div>
              <div class="mt-3 space-y-1.5 text-[11px]">
                <div class="rounded-lg bg-[#EEF6F3] p-2 text-[#2D6659]"><strong>宜：</strong>{{ card.suitable }}</div>
                <div class="rounded-lg bg-[#FCF3F4] p-2 text-[#A3333C]"><strong>忌：</strong>{{ card.avoid }}</div>
              </div>
              <p class="mt-3 text-[11px] leading-relaxed text-[#4A433B]">{{ card.prescription }}</p>
              <p class="font-serif-cn mt-3 border-t border-[#EFE8DC] pt-2 text-center text-[10.5px] text-[#8C8378]">
                {{ card.quote }}
              </p>
            </div>
          </div>

          <p v-if="renderedDataUrl" class="text-[11px] text-[#7A7166]">📱 长按上方日签可保存至相册</p>
          <button
            v-if="renderedDataUrl"
            type="button"
            class="flex w-full items-center justify-center gap-1.5 rounded-xl bg-[#26231E] py-2.5 text-xs font-semibold text-white"
            @click="handleDownload"
          >
            <Check v-if="downloaded" class="h-4 w-4 text-[#7BC4B2]" />
            <Download v-else class="h-4 w-4" />
            <span>{{ downloaded ? '已存图' : '下载高清日签 PNG' }}</span>
          </button>
        </div>
      </div>
    </Teleport>
  </div>
</template>
