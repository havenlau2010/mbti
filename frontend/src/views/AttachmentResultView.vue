<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { HeartHandshake, Sparkles, Lock, CheckCircle2, Compass, ArrowRight, Crown } from 'lucide-vue-next'
import { api, type AttachmentReportPreview, type ProductTypeCode } from '../api/client'
import { formatYuan } from '../utils/theme'
import SandboxCheckoutModal from '../components/SandboxCheckoutModal.vue'

const route = useRoute()
const router = useRouter()
const shareCode = computed(() => String(route.params.shareCode || ''))

const report = ref<AttachmentReportPreview | null>(null)
const loading = ref(true)
const errorMsg = ref('')

const checkoutOpen = ref(false)
const checkoutProductType = ref<ProductTypeCode>('AttachmentDeepReport')
const checkoutAmountCents = ref(990)
const checkoutTitle = ref('亲密依恋 × 爱的五种语言深度长卷')

async function fetchReport() {
  loading.value = true
  errorMsg.value = ''
  try {
    report.value = await api.getAttachmentReport(shareCode.value)
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载依恋报告失败'
  } finally {
    loading.value = false
  }
}

onMounted(fetchReport)

function openCheckout(mode: 'single' | 'pass') {
  if (!report.value) return
  if (mode === 'pass') {
    checkoutProductType.value = 'AllAccessPass30Days'
    checkoutAmountCents.value = report.value.passPriceCents || 2490
    checkoutTitle.value = '30 天心镜全享通票（含双卷+3次合盘+60次军师）'
  } else {
    checkoutProductType.value = 'AttachmentDeepReport'
    checkoutAmountCents.value = report.value.unlockPriceCents || 990
    checkoutTitle.value = `${report.value.scores.styleName} · 亲密依恋深度长卷`
  }
  checkoutOpen.value = true
}
</script>

<template>
  <div class="mx-auto max-w-3xl px-4 py-6 sm:py-10">
    <div v-if="loading" class="space-y-4">
      <div class="h-52 animate-pulse rounded-3xl bg-[#EFE9DE]" />
      <div class="h-64 animate-pulse rounded-3xl bg-[#EFE9DE]" />
    </div>

    <div v-else-if="errorMsg" class="rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-6 text-center text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <template v-else-if="report">
      <!-- 顶部丝绸主卡 -->
      <section
        class="relative overflow-hidden rounded-3xl p-6 text-[#FFFDF9] shadow-lg sm:p-8"
        style="background: linear-gradient(155deg, #6E2D38 0%, #8C3B47 52%, #48283A 100%);"
      >
        <div class="flex flex-wrap items-center justify-between gap-2 text-xs text-white/80">
          <span>
            {{ report.nickname ? `${report.nickname} 的亲密依恋档案` : '亲密依恋 × 爱的五种语言档案' }} · 短码
            <strong class="font-mono text-white">{{ report.shareCode }}</strong>
          </span>
          <span
            v-if="report.linkedMbtiCode"
            class="rounded-full border border-white/30 bg-white/15 px-3 py-0.5 text-[11px] font-semibold text-white"
          >
            已联动 {{ report.linkedMbtiCode }}
          </span>
        </div>

        <h1 class="font-serif-cn mt-4 text-3xl font-bold tracking-wide sm:text-4xl">
          {{ report.scores.styleName }}
        </h1>
        <p class="font-serif-cn mt-2 text-sm text-white/90">「{{ report.scores.styleSubtitle }}」</p>

        <div class="mt-6 grid gap-3 sm:grid-cols-2">
          <div class="rounded-2xl border border-white/15 bg-black/15 p-3.5">
            <div class="flex justify-between text-xs text-white/85">
              <span>亲密焦虑度</span>
              <strong class="font-mono">{{ report.scores.anxietyScore }}%</strong>
            </div>
            <div class="mt-2 h-2 overflow-hidden rounded-full bg-white/20">
              <div class="h-full rounded-full bg-[#F5D6B8]" :style="{ width: report.scores.anxietyScore + '%' }" />
            </div>
          </div>
          <div class="rounded-2xl border border-white/15 bg-black/15 p-3.5">
            <div class="flex justify-between text-xs text-white/85">
              <span>亲密回避度</span>
              <strong class="font-mono">{{ report.scores.avoidanceScore }}%</strong>
            </div>
            <div class="mt-2 h-2 overflow-hidden rounded-full bg-white/20">
              <div class="h-full rounded-full bg-[#A8D8C9]" :style="{ width: report.scores.avoidanceScore + '%' }" />
            </div>
          </div>
        </div>
      </section>

      <!-- 爱的五种语言光谱 -->
      <section class="paper-card mt-6 rounded-3xl p-6">
        <div class="flex items-center gap-2">
          <HeartHandshake class="h-4 w-4 text-[#B23A43]" />
          <h2 class="font-serif-cn text-base font-bold text-[#26231E]">爱的五种语言接收频道排序</h2>
        </div>

        <div class="mt-4 space-y-3">
          <div v-for="(lang, idx) in report.scores.loveLanguages" :key="lang.code">
            <div class="flex items-center justify-between text-xs">
              <span class="font-semibold text-[#26231E]">
                {{ idx === 0 ? '★ 主爱语 · ' : `${idx + 1}. ` }}{{ lang.name }}
              </span>
              <span class="font-mono font-bold text-[#B23A43]">{{ lang.percent }}%</span>
            </div>
            <div class="mt-1 h-2 overflow-hidden rounded-full bg-[#EDE6DA]">
              <div
                class="h-full rounded-full"
                :class="idx === 0 ? 'bg-[#B23A43]' : 'bg-[#3B7A6B]'"
                :style="{ width: lang.percent + '%' }"
              />
            </div>
            <p v-if="idx === 0" class="mt-1.5 text-xs text-[#6E665C]">{{ lang.description }}</p>
          </div>
        </div>
      </section>

      <!-- 免费核心洞察 + 联动 MBTI 彩蛋引导 -->
      <section class="paper-card mt-6 rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold text-[#26231E]">
          <Sparkles class="h-4 w-4 text-[#B68D40]" />
          <span>亲密内核速览</span>
        </h2>
        <ul class="mt-3 space-y-2 text-sm text-[#4A433B]">
          <li v-for="(h, i) in report.freeHighlights" :key="i" class="flex items-start gap-2">
            <CheckCircle2 class="mt-0.5 h-4 w-4 shrink-0 text-[#3B7A6B]" />
            <span>{{ h }}</span>
          </li>
        </ul>

        <div
          v-if="!report.linkedMbtiCode"
          class="mt-4 flex flex-wrap items-center justify-between gap-2 rounded-2xl border border-[#DFC9A3] bg-[#FAF5EB] p-3.5 text-xs text-[#7A5B21]"
        >
          <span>补测 3 分钟 MBTI，即可自动激活「MBTI × 依恋交叉深度剖析」</span>
          <button
            type="button"
            class="inline-flex items-center gap-1 rounded-lg bg-[#26231E] px-3 py-1.5 font-semibold text-[#FFFDF9]"
            @click="router.push('/quiz/quick_28')"
          >
            <span>去测 MBTI</span>
            <ArrowRight class="h-3.5 w-3.5" />
          </button>
        </div>
      </section>

      <!-- 付费墙 -->
      <section v-if="!report.isUnlocked" class="gold-card mt-6 rounded-3xl p-6 sm:p-7">
        <div class="flex flex-wrap items-center justify-between gap-2">
          <div>
            <span class="inline-flex items-center gap-1 rounded-full border border-[#DFC9A3] bg-[#F5EBD8] px-3 py-0.5 text-[11px] font-semibold text-[#8C6223]">
              <Lock class="h-3 w-3" />
              亲密依恋深度长卷 · 待启封
            </span>
            <h2 class="font-serif-cn mt-2 text-lg font-bold text-[#26231E]">
              {{ report.linkedMbtiCode ? `${report.linkedMbtiCode} × ${report.scores.styleName}` : report.scores.styleName }} 交叉剖析与破局处方
            </h2>
          </div>
          <div class="text-right">
            <div class="font-serif-cn text-2xl font-bold text-[#B23A43]">{{ formatYuan(report.unlockPriceCents) }}</div>
          </div>
        </div>

        <div class="mt-4 space-y-3">
          <div
            v-for="ch in report.lockedChapters"
            :key="ch.key"
            class="rounded-2xl border border-[#EAE0CE] bg-[#FFFDF9]/90 p-4"
          >
            <div class="flex items-center justify-between text-sm font-bold text-[#26231E]">
              <span class="font-serif-cn">{{ ch.title }}</span>
              <span class="shrink-0 text-xs font-normal text-[#9C9286]">约 {{ ch.estimatedWords }} 字</span>
            </div>
            <p class="mt-1 text-xs text-[#6E665C]">{{ ch.teaser }}</p>
          </div>
        </div>

        <div class="mt-5 grid gap-3 sm:grid-cols-2">
          <button
            type="button"
            class="flex items-center justify-center gap-2 rounded-2xl border border-[#26231E] bg-[#FFFDF9] py-3.5 text-sm font-semibold text-[#26231E] hover:bg-[#FAF7F2]"
            @click="openCheckout('single')"
          >
            <Lock class="h-4 w-4 text-[#B68D40]" />
            <span>单买本卷 {{ formatYuan(report.unlockPriceCents) }}</span>
          </button>
          <button
            type="button"
            class="flex items-center justify-center gap-2 rounded-2xl bg-[#B23A43] py-3.5 text-sm font-semibold text-white shadow-md hover:bg-[#992F37]"
            @click="openCheckout('pass')"
          >
            <Crown class="h-4 w-4 text-[#FCE6C9]" />
            <span>30天全享通票 {{ formatYuan(report.passPriceCents) }}</span>
          </button>
        </div>
        <p class="mt-2 text-center text-[11px] text-[#7A5B21]">
          通票 30 天内畅享 MBTI + 依恋双卷 + 3 张合盘券 + 60 次 AI 军师（一次买断不自动续费）
        </p>
      </section>

      <!-- 已解锁完整报告 -->
      <section v-else-if="report.fullReport" class="mt-6 space-y-5">
        <div class="rounded-3xl border border-[#CBE1DA] bg-[#EEF6F3] p-5">
          <div class="text-xs font-semibold text-[#2D6659]">亲密依恋深度长卷 · 已启封</div>
          <h2 class="font-serif-cn mt-1 text-lg font-bold text-[#26231E]">{{ report.fullReport.crossHeadline }}</h2>
        </div>

        <article
          v-for="ch in report.fullReport.chapters"
          :key="ch.key"
          class="paper-card rounded-3xl p-6 sm:p-7"
        >
          <div class="flex items-center gap-2">
            <span class="h-4 w-1 rounded-full bg-[#B23A43]" />
            <h3 class="font-serif-cn text-base font-bold text-[#26231E]">{{ ch.title }}</h3>
          </div>
          <p class="mt-1.5 text-xs font-medium text-[#A3333C]">{{ ch.summary }}</p>
          <div class="mt-4 space-y-3.5 text-sm leading-loose text-[#3D3730]">
            <p v-for="(p, idx) in ch.paragraphs" :key="idx">{{ p }}</p>
          </div>
          <div class="mt-5 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4">
            <div class="flex items-center gap-1.5 text-xs font-bold text-[#4A433B]">
              <Compass class="h-3.5 w-3.5 text-[#B68D40]" />
              <span class="font-serif-cn">安全感修习处方</span>
            </div>
            <ul class="mt-2 space-y-1.5 text-xs text-[#59524A]">
              <li v-for="(tip, idx) in ch.actionTips" :key="idx">• {{ tip }}</li>
            </ul>
          </div>
        </article>
      </section>
    </template>

    <SandboxCheckoutModal
      v-if="report"
      :open="checkoutOpen"
      :product-type="checkoutProductType"
      :target-id="checkoutProductType === 'AllAccessPass30Days' ? 'ACCOUNT' : report.shareCode"
      :amount-cents="checkoutAmountCents"
      :title="checkoutTitle"
      @close="checkoutOpen = false"
      @unlocked="fetchReport"
    />
  </div>
</template>
