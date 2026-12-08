<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import {
  Share2,
  Users,
  Lock,
  Sparkles,
  CheckCircle2,
  Copy,
  Briefcase,
  Heart,
  Compass,
  MessageSquareHeart,
  Send,
  TrendingUp,
  AlertTriangle,
  Crown
} from 'lucide-vue-next'
import { api, type AiFollowUpStatus, type PersonalReportPreview } from '../api/client'
import { formatYuan, getGroupTheme, getTypeAvatarUrl } from '../utils/theme'
import JungianRadarChart from '../components/JungianRadarChart.vue'
import SharePosterModal from '../components/SharePosterModal.vue'
import SandboxCheckoutModal from '../components/SandboxCheckoutModal.vue'

const route = useRoute()
const router = useRouter()
const shareCode = computed(() => String(route.params.shareCode || ''))

const report = ref<PersonalReportPreview | null>(null)
const loading = ref(true)
const errorMsg = ref('')

const posterOpen = ref(false)
const checkoutOpen = ref(false)
const inviteCopied = ref(false)
const partnerCodeInput = ref('')
const pairError = ref('')
const pairing = ref(false)

const aiStatus = ref<AiFollowUpStatus | null>(null)
const aiLoading = ref(false)
const aiQuestion = ref('')
const aiAsking = ref(false)
const aiError = ref('')

const quickAiPrompts = [
  '我该如何打破自身的一三功能死循环，更快迈向高阶圆融态？',
  '面对强势领导或难缠同事，我该如何高效沟通不内耗？',
  '深夜容易反复复盘焦虑时，有什么适合我的快速止损方法？',
  '在亲密关系里，我最容易因为什么产生误解，怎么表达更好？'
]

const tierStages = [
  { code: 'Awakening', label: '一阶 · 破茧期', range: '35–54' },
  { code: 'Balanced', label: '二阶 · 持衡期', range: '55–74' },
  { code: 'Integrated', label: '三阶 · 高阶圆融', range: '75–96' }
]

const theme = computed(() => getGroupTheme(report.value?.profile.group))

async function loadAiFollowUps() {
  if (!report.value?.isUnlocked) return
  aiLoading.value = true
  aiError.value = ''
  try {
    aiStatus.value = await api.getAiFollowUps(report.value.shareCode)
  } catch (err) {
    aiError.value = err instanceof Error ? err.message : '加载定制洞察失败'
  } finally {
    aiLoading.value = false
  }
}

async function handleAskAi(preset?: string) {
  if (!report.value || aiAsking.value) return
  const q = (preset ?? aiQuestion.value).trim()
  if (!q) return
  aiAsking.value = true
  aiError.value = ''
  try {
    const res = await api.askAiFollowUp(report.value.shareCode, q)
    if (aiStatus.value) {
      aiStatus.value.history.push(res.item)
      aiStatus.value.remainingQuestions = res.remainingQuestions
    }
    if (!preset) aiQuestion.value = ''
  } catch (err) {
    aiError.value = err instanceof Error ? err.message : '提问失败，请稍后重试'
  } finally {
    aiAsking.value = false
  }
}

async function fetchReport() {
  loading.value = true
  errorMsg.value = ''
  try {
    report.value = await api.getAssessment(shareCode.value)
    if (report.value?.isUnlocked) {
      await loadAiFollowUps()
    }
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载报告失败'
  } finally {
    loading.value = false
  }
}

onMounted(fetchReport)

function openPosterWithInvite() {
  posterOpen.value = true
}

async function createAndCopyInvite() {
  if (!report.value) return
  try {
    const url = `${window.location.origin}/pair/${report.value.shareCode}`
    await navigator.clipboard.writeText(
      `邀你共启「心镜 · 双人合盘」，看看我们的性格默契指数：${url}`
    )
    inviteCopied.value = true
    setTimeout(() => (inviteCopied.value = false), 2500)
  } catch {
    // ignore
  }
}

async function handlePairPartner() {
  if (!report.value) return
  pairError.value = ''
  const target = partnerCodeInput.value.trim().toUpperCase()
  if (!target) {
    pairError.value = '请输入好友的 8 位测评短码'
    return
  }
  pairing.value = true
  try {
    const res = await api.pairCompatibility({
      initiatorShareCode: report.value.shareCode,
      partnerShareCode: target
    })
    router.push(`/compatibility/${res.inviteCode}`)
  } catch (err) {
    pairError.value = err instanceof Error ? err.message : '合盘失败'
  } finally {
    pairing.value = false
  }
}
</script>

<template>
  <div class="mx-auto max-w-3xl px-4 py-6 sm:py-10">
    <div v-if="loading" class="space-y-4">
      <div class="h-56 animate-pulse rounded-3xl bg-[#EFE9DE]" />
      <div class="h-64 animate-pulse rounded-3xl bg-[#EFE9DE]" />
    </div>

    <div v-else-if="errorMsg" class="rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-6 text-center text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <template v-else-if="report">
      <!-- 顶部传统色丝绸感人格主卷 -->
      <section
        class="relative overflow-hidden rounded-3xl bg-gradient-to-br p-6 text-[#FFFDF9] shadow-lg sm:p-8"
        :class="theme.gradient"
      >
        <!-- 东方圆月几何暗纹 -->
        <svg class="pointer-events-none absolute -right-12 -top-12 h-56 w-56 opacity-15" viewBox="0 0 220 220">
          <circle cx="110" cy="110" r="92" fill="none" stroke="white" stroke-width="1.4" />
          <circle cx="110" cy="110" r="64" fill="none" stroke="white" stroke-width="1" stroke-dasharray="4 6" />
        </svg>

        <div class="relative z-10 flex flex-wrap items-center justify-between gap-2 text-xs text-white/80">
          <span>
            {{ report.nickname ? `${report.nickname} 的心镜卷宗` : '心镜人格卷宗' }} · 短码
            <strong class="font-mono text-white">{{ report.shareCode }}</strong>
          </span>
          <span class="rounded-full border border-white/25 bg-white/12 px-3 py-0.5 text-[11px] tracking-wide backdrop-blur">
            {{ theme.cnName }} · 稀有度 {{ report.profile.rarity }}
          </span>
        </div>

        <div class="relative z-10 mt-5 flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div class="flex items-center gap-4">
            <div class="flex h-20 w-20 shrink-0 items-center justify-center rounded-2xl border border-white/25 bg-white/15 p-2 backdrop-blur-sm sm:h-24 sm:w-24">
              <img
                :src="getTypeAvatarUrl(report.profile.typeCode)"
                :alt="report.profile.typeCode"
                class="h-full w-full object-contain drop-shadow"
              />
            </div>
            <div>
              <div class="flex flex-wrap items-baseline gap-2.5">
                <h1 class="font-serif-cn text-3xl font-bold tracking-wide sm:text-5xl">{{ report.profile.fullTypeCode }}</h1>
                <span class="font-serif-cn text-lg font-semibold text-white/95 sm:text-xl">{{ report.profile.title }}</span>
                <span
                  v-if="report.scores.tier"
                  class="inline-flex items-center gap-1 rounded-full border border-white/35 bg-white/18 px-2.5 py-0.5 text-[11px] font-semibold tracking-wide text-[#FFFDF9] backdrop-blur"
                >
                  <Crown class="h-3 w-3 text-[#F7DC88]" />
                  <span>{{ report.scores.tier.tierBadge }} · {{ report.scores.tier.integrationIndex }}分</span>
                </span>
              </div>
              <p class="font-serif-cn mt-2 text-xs tracking-wide text-white/90 sm:text-sm">
                「{{ report.profile.motto }}」
              </p>
            </div>
          </div>

          <button
            type="button"
            class="inline-flex shrink-0 items-center justify-center gap-2 rounded-2xl border border-white/40 bg-[#FFFDF9] px-4 py-2.5 text-xs font-bold text-[#26231E] shadow-sm transition hover:-translate-y-0.5"
            @click="openPosterWithInvite"
          >
            <Share2 class="h-4 w-4 text-[#B23A43]" />
            <span>生成国风分享签卡</span>
          </button>
        </div>

        <p class="relative z-10 mt-4 text-sm leading-relaxed text-white/90">{{ report.profile.overview }}</p>

        <div class="relative z-10 mt-4 flex flex-wrap gap-2">
          <span
            v-for="kw in report.profile.keywords"
            :key="kw"
            class="rounded-full border border-white/20 bg-white/12 px-3 py-1 text-xs font-medium tracking-wide backdrop-blur"
          >
            {{ kw }}
          </span>
        </div>
      </section>

      <!-- 五维光谱 + 荣格八维雷达图 -->
      <section class="mt-6 grid gap-5 sm:grid-cols-2">
        <div class="paper-card rounded-3xl p-5 sm:p-6">
          <div class="flex items-center gap-2">
            <span class="h-3.5 w-1 rounded-full" :style="{ backgroundColor: theme.accentHex }" />
            <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">五维人格倾向光谱</h2>
          </div>
          <div class="mt-4 space-y-4">
            <div v-for="dim in report.scores.dimensions" :key="dim.key">
              <div class="flex items-center justify-between text-xs font-semibold">
                <span :class="dim.leftPercent >= 50 ? theme.text : 'text-[#9C9286]'">
                  {{ dim.leftLabel }} {{ dim.leftPercent }}%
                </span>
                <span
                  v-if="dim.isBorderline"
                  class="rounded-full border border-[#DFC9A3] bg-[#FBF4E6] px-2 py-0.5 text-[10px] font-medium text-[#8C6223]"
                >
                  中庸摇摆态
                </span>
                <span :class="dim.rightPercent > 50 ? theme.text : 'text-[#9C9286]'">
                  {{ dim.rightPercent }}% {{ dim.rightLabel }}
                </span>
              </div>
              <div class="mt-1.5 flex h-2 overflow-hidden rounded-full bg-[#EDE6DA]">
                <div
                  class="h-full rounded-full transition-all"
                  :style="{ width: dim.leftPercent + '%', backgroundColor: theme.accentHex }"
                />
              </div>
            </div>
          </div>
        </div>

        <div class="paper-card rounded-3xl p-5 sm:p-6">
          <div class="flex items-center justify-between">
            <div class="flex items-center gap-2">
              <span class="h-3.5 w-1 rounded-full" :style="{ backgroundColor: theme.accentHex }" />
              <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">荣格八维认知图谱</h2>
            </div>
            <span class="text-[11px] font-medium text-[#8C8378]">
              {{ report.scores.functionStack.join(' · ') }}
            </span>
          </div>
          <JungianRadarChart
            class="mt-2"
            :functions="report.scores.jungianFunctions"
            :accent-hex="theme.accentHex"
          />
          <div
            v-if="report.questionnaireCode === 'quick_28'"
            class="mt-2 flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#EAE0CE] bg-[#FAF6ED] px-3 py-2 text-[11px] text-[#7A5B21]"
          >
            <span>当前为四维原型理论功能栈推演，未独立测量阴影功能</span>
            <button
              type="button"
              class="font-semibold text-[#B23A43] underline underline-offset-2 hover:text-[#8E2B33]"
              @click="router.push('/quiz/pro_72')"
            >
              免费测 72 问荣格专业版 →
            </button>
          </div>
        </div>
      </section>

      <!-- 人格高低阶演化与当前心镜阶位（MVP 核心模块） -->
      <section v-if="report.scores.tier" class="paper-card mt-6 rounded-3xl p-6">
        <div class="flex flex-wrap items-start justify-between gap-3">
          <div>
            <div class="flex flex-wrap items-center gap-2">
              <TrendingUp class="h-4 w-4 text-[#B68D40]" />
              <h2 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">
                观境 · 人格高低阶光谱与心镜阶位
              </h2>
              <span
                v-if="report.scores.tier.hasLoopRisk"
                class="inline-flex items-center gap-1 rounded-full border border-[#E7C697] bg-[#FDF5E8] px-2.5 py-0.5 text-[11px] font-semibold text-[#9A5B1A]"
              >
                <AlertTriangle class="h-3 w-3" />
                <span>警惕「{{ report.scores.tier.loopCode }}」</span>
              </span>
            </div>
            <p class="mt-1 text-xs text-[#7A7166]">{{ report.scores.tier.tierSubtitle }}</p>
          </div>

          <div class="flex items-center gap-2 rounded-2xl border border-[#DFC9A3] bg-[#FBF6EC] px-3.5 py-2">
            <Crown class="h-4 w-4 text-[#B68D40]" />
            <div>
              <div class="font-serif-cn text-xs font-bold text-[#26231E]">{{ report.scores.tier.tierBadge }}</div>
              <div class="text-[10px] font-medium text-[#8C6223]">
                高阶整合指数 <strong>{{ report.scores.tier.integrationIndex }}</strong> / 100
              </div>
            </div>
          </div>
        </div>

        <!-- 三阶进度条与里程碑 -->
        <div class="mt-4 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4">
          <div class="grid grid-cols-3 gap-2 text-center">
            <div
              v-for="st in tierStages"
              :key="st.code"
              class="rounded-xl border px-2 py-2 transition"
              :class="
                report.scores.tier.tierCode === st.code
                  ? 'border-[#CBB489] bg-[#FFFDF9] text-[#26231E] shadow-2xs'
                  : 'border-transparent text-[#9C9286]'
              "
            >
              <div class="font-serif-cn text-xs font-bold">{{ st.label }}</div>
              <div class="mt-0.5 text-[10px]">指数 {{ st.range }}</div>
            </div>
          </div>

          <div class="mt-3 h-2 w-full overflow-hidden rounded-full bg-[#E8E0D2]">
            <div
              class="h-full rounded-full transition-all duration-500"
              :style="{ width: report.scores.tier.integrationIndex + '%', backgroundColor: theme.accentHex }"
            />
          </div>

          <div class="mt-3 grid grid-cols-3 gap-2 border-t border-[#ECE4D7] pt-3 text-center text-[11px]">
            <div>
              <span class="text-[#8C8378]">主副协同度</span>
              <div class="mt-0.5 font-mono text-xs font-bold text-[#26231E]">{{ report.scores.tier.auxiliaryStrength }}</div>
            </div>
            <div>
              <span class="text-[#8C8378]">劣势整合度</span>
              <div class="mt-0.5 font-mono text-xs font-bold text-[#26231E]">{{ report.scores.tier.inferiorBalance }}</div>
            </div>
            <div>
              <span class="text-[#8C8378]">情绪稳态值</span>
              <div class="mt-0.5 font-mono text-xs font-bold text-[#26231E]">{{ report.scores.tier.emotionalAnchor }}</div>
            </div>
          </div>
        </div>

        <!-- 当前阶位解读 -->
        <p class="mt-4 text-sm leading-relaxed text-[#3D3730]">
          {{ report.scores.tier.currentPortrait }}
        </p>

        <!-- 本类型低阶失衡 vs 高阶觉醒镜像对照 -->
        <div class="mt-4 grid gap-3 sm:grid-cols-2">
          <div class="rounded-2xl border border-[#E8D2C5] bg-[#FCF6F2] p-3.5">
            <div class="flex items-center justify-between text-xs font-bold text-[#9A4B31]">
              <span>低阶失衡警戒 · {{ report.profile.typeCode }}</span>
              <span class="rounded bg-[#F3E3D8] px-1.5 py-0.5 text-[10px] font-medium">内耗/防御态</span>
            </div>
            <p class="mt-1.5 text-xs leading-relaxed text-[#5E4A41]">
              {{ report.scores.tier.lowTierSnapshot }}
            </p>
          </div>

          <div class="rounded-2xl border border-[#C9DFD7] bg-[#F2F8F5] p-3.5">
            <div class="flex items-center justify-between text-xs font-bold text-[#265E50]">
              <span>高阶圆融灯塔 · {{ report.profile.typeCode }}</span>
              <span class="rounded bg-[#DFEFE9] px-1.5 py-0.5 text-[10px] font-medium">四维觉醒态</span>
            </div>
            <p class="mt-1.5 text-xs leading-relaxed text-[#38524B]">
              {{ report.scores.tier.highTierSnapshot }}
            </p>
          </div>
        </div>

        <!-- 付费修行处方引导钩子 / 图鉴跳转 -->
        <div class="mt-4 flex flex-col justify-between gap-3 rounded-2xl border border-[#E6DAC5] bg-[#FBF7EE] px-4 py-3 sm:flex-row sm:items-center">
          <p class="text-xs leading-relaxed text-[#6E5628]">
            {{ report.isUnlocked ? '已为你启封下方深度长卷第三章《人格阶位跃迁与破循环处方》。' : report.scores.tier.nextStageHint }}
          </p>
          <div class="flex shrink-0 items-center gap-2">
            <button
              type="button"
              class="rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-1.5 text-xs font-semibold text-[#4A433B] transition hover:bg-[#F3ECE0]"
              @click="router.push(`/types/${report.profile.typeCode}`)"
            >
              高低阶图鉴
            </button>
            <button
              v-if="!report.isUnlocked"
              type="button"
              class="rounded-xl bg-[#26231E] px-3.5 py-1.5 text-xs font-semibold text-[#F7E7CE] transition hover:bg-[#3A352E]"
              @click="checkoutOpen = true"
            >
              解锁跃迁处方 →
            </button>
          </div>
        </div>
      </section>

      <!-- 免费核心洞察 -->
      <section class="paper-card mt-6 rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <Sparkles class="h-4 w-4 text-[#B68D40]" />
          <span>观己 · 本真性情速览</span>
        </h2>
        <ul class="mt-3.5 space-y-2.5">
          <li
            v-for="(item, i) in report.freeHighlights"
            :key="i"
            class="flex items-start gap-2.5 text-sm leading-relaxed text-[#4A433B]"
          >
            <CheckCircle2 class="mt-0.5 h-4 w-4 shrink-0 text-[#3B7A6B]" />
            <span>{{ item }}</span>
          </li>
        </ul>
        <div class="mt-4 flex flex-wrap items-center gap-2 border-t border-[#EFE8DC] pt-3.5 text-xs text-[#8C8378]">
          <span>同频人物参照：</span>
          <span
            v-for="c in report.profile.celebrityMatches"
            :key="c"
            class="rounded-lg border border-[#E7DFD2] bg-[#FAF7F2] px-2.5 py-0.5 font-medium text-[#59524A]"
          >
            {{ c }}
          </span>
        </div>
      </section>

      <!-- 双人合盘红线结缘卡片 -->
      <section class="mt-6 rounded-3xl border border-[#EAD4D6] bg-gradient-to-r from-[#FDF6F6] to-[#FAF3EB] p-6">
        <div class="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
          <div>
            <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
              <Users class="h-4 w-4 text-[#C04851]" />
              <span>知人 · 邀 TA 共启双人合盘</span>
            </h2>
            <p class="mt-1 text-xs text-[#6E665C]">
              生成专属合盘帖发给伴侣或挚友，或直接填入对方 8 位短码推演相处之道
            </p>
          </div>
          <button
            type="button"
            class="inline-flex shrink-0 items-center justify-center gap-1.5 rounded-xl border border-[#DFC0C3] bg-[#FFFDF9] px-4 py-2.5 text-xs font-semibold text-[#B23A43] shadow-2xs transition hover:bg-[#FCF0F1]"
            @click="createAndCopyInvite"
          >
            <Copy class="h-3.5 w-3.5" />
            <span>{{ inviteCopied ? '已复制合盘邀约链接' : '复制合盘邀约链接' }}</span>
          </button>
        </div>

        <div class="mt-4 flex gap-2">
          <input
            v-model="partnerCodeInput"
            type="text"
            maxlength="12"
            placeholder="输入好友的 8 位测评短码直接合盘"
            class="flex-1 rounded-xl border border-[#E2CED0] bg-[#FFFDF9] px-3.5 py-2.5 text-xs font-mono uppercase text-[#26231E] placeholder-[#ACA397] outline-none focus:border-[#C04851]"
            @keyup.enter="handlePairPartner"
          />
          <button
            type="button"
            :disabled="pairing"
            class="rounded-xl bg-[#B23A43] px-4 py-2.5 text-xs font-semibold text-[#FFFDF9] transition hover:bg-[#992F37] disabled:opacity-60"
            @click="handlePairPartner"
          >
            {{ pairing ? '合盘中...' : '即刻合盘' }}
          </button>
        </div>
        <p v-if="pairError" class="mt-1.5 text-xs text-[#B23A43]">{{ pairError }}</p>
      </section>

      <!-- 付费墙：鎏金秘卷待启封 -->
      <section v-if="!report.isUnlocked" class="gold-card mt-6 rounded-3xl p-6 sm:p-7">
        <div class="flex flex-wrap items-center justify-between gap-2">
          <div>
            <span class="inline-flex items-center gap-1 rounded-full border border-[#DFC9A3] bg-[#F5EBD8] px-3 py-0.5 text-[11px] font-semibold text-[#8C6223]">
              <Lock class="h-3 w-3" />
              心镜深度长卷 · 待启封
            </span>
            <h2 class="font-serif-cn mt-2 text-lg font-bold tracking-wide text-[#26231E] sm:text-xl">
              {{ report.profile.fullTypeCode }} 个人荣格八维与高阶跃迁长卷（约 4,600 字）
            </h2>
          </div>
          <div class="text-right">
            <div class="text-xs text-[#9C9286] line-through">原价 ¥49</div>
            <div class="font-serif-cn text-2xl font-bold text-[#B23A43]">{{ formatYuan(report.unlockPriceCents) }}</div>
          </div>
        </div>

        <div class="mt-5 space-y-3">
          <div
            v-for="ch in report.lockedChapters"
            :key="ch.key"
            class="rounded-2xl border border-[#EAE0CE] bg-[#FFFDF9]/90 p-4"
          >
            <div class="flex items-center justify-between gap-2 text-sm font-bold text-[#26231E]">
              <span class="font-serif-cn">{{ ch.title }}</span>
              <span class="shrink-0 text-xs font-normal text-[#9C9286]">约 {{ ch.estimatedWords }} 字</span>
            </div>
            <p class="mt-1.5 text-xs leading-relaxed text-[#6E665C]">{{ ch.teaser }}</p>
          </div>
        </div>

        <button
          type="button"
          class="mt-6 flex w-full items-center justify-center gap-2 rounded-2xl bg-[#26231E] py-4 text-sm font-semibold tracking-wider text-[#F7E7CE] shadow-md transition hover:bg-[#38332E]"
          @click="checkoutOpen = true"
        >
          <Lock class="h-4 w-4 text-[#D4AF37]" />
          <span>启封完整深度长卷（{{ formatYuan(report.unlockPriceCents) }} 起 · 可选 {{ formatYuan(report.bundlePriceCents || 1690) }} 赠 2 次合盘券）</span>
        </button>
      </section>

      <!-- 已解锁：完整深度长卷书页阅读器 -->
      <section v-else-if="report.fullReport" class="mt-6 space-y-5">
        <div class="rounded-3xl border border-[#CBE1DA] bg-[#EEF6F3] p-5 sm:p-6">
          <div class="text-xs font-semibold text-[#2D6659]">心镜深度长卷 · 已启封</div>
          <h2 class="font-serif-cn mt-1 text-lg font-bold text-[#26231E]">{{ report.fullReport.subtypeHeadline }}</h2>
          <div class="mt-3 flex flex-wrap gap-4 text-xs text-[#4A433B]">
            <span class="flex items-center gap-1.5">
              <Briefcase class="h-3.5 w-3.5 text-[#2D6659]" />
              契合事业：{{ report.fullReport.recommendedCareers.join(' / ') }}
            </span>
            <span class="flex items-center gap-1.5">
              <Heart class="h-3.5 w-3.5 text-[#C04851]" />
              良缘参照：{{ report.fullReport.idealPartnerTypes.join(' / ') }}
            </span>
          </div>
        </div>

        <article
          v-for="ch in report.fullReport.chapters"
          :key="ch.key"
          class="paper-card rounded-3xl p-6 sm:p-7"
        >
          <div class="flex items-center gap-2">
            <span class="h-4 w-1 rounded-full" :style="{ backgroundColor: theme.accentHex }" />
            <h3 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">{{ ch.title }}</h3>
          </div>
          <p class="mt-1.5 text-xs font-medium" :class="theme.text">{{ ch.summary }}</p>

          <div class="mt-4 space-y-3.5 text-sm leading-loose text-[#3D3730]">
            <p v-for="(p, idx) in ch.paragraphs" :key="idx">{{ p }}</p>
          </div>

          <div class="mt-5 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4">
            <div class="flex items-center gap-1.5 text-xs font-bold text-[#4A433B]">
              <Compass class="h-3.5 w-3.5 text-[#B68D40]" />
              <span class="font-serif-cn tracking-wide">知行处方笺</span>
            </div>
            <ul class="mt-2 space-y-1.5 text-xs leading-relaxed text-[#59524A]">
              <li v-for="(tip, idx) in ch.actionTips" :key="idx">• {{ tip }}</li>
            </ul>
          </div>
        </article>

        <!-- 心镜 AI 参谋：专属洞察信与 3 次场景追问 -->
        <section class="gold-card rounded-3xl p-6 sm:p-7">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div class="flex items-center gap-2">
              <MessageSquareHeart class="h-5 w-5 text-[#B23A43]" />
              <h3 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">
                心镜参谋 · 致你的定制洞察信与场景追问
              </h3>
            </div>
            <span
              v-if="aiStatus"
              class="rounded-full border border-[#DFC9A3] bg-[#FFFDF9] px-3 py-0.5 text-[11px] font-semibold text-[#8C6223]"
            >
              剩余 {{ aiStatus.remainingQuestions }} / {{ aiStatus.maxQuestions }} 次专属追问
            </span>
          </div>

          <div v-if="aiLoading" class="mt-4 h-28 animate-pulse rounded-2xl bg-[#EFE9DE]" />

          <template v-else-if="aiStatus">
            <div class="mt-4 whitespace-pre-line rounded-2xl border border-[#EAE0CE] bg-[#FFFDF9]/90 p-5 text-sm leading-loose text-[#3D3730]">
              {{ aiStatus.customLetter }}
            </div>

            <!-- 追问历史 -->
            <div v-if="aiStatus.history.length > 0" class="mt-5 space-y-3">
              <div
                v-for="item in aiStatus.history"
                :key="item.id"
                class="rounded-2xl border border-[#E7DFD2] bg-[#FFFDF9] p-4"
              >
                <div class="text-xs font-bold text-[#B23A43]">问：{{ item.question }}</div>
                <div class="mt-2 whitespace-pre-line text-sm leading-relaxed text-[#3D3730]">{{ item.answer }}</div>
              </div>
            </div>

            <!-- 提问区 -->
            <div v-if="aiStatus.remainingQuestions > 0" class="mt-5 border-t border-[#E6DAC5] pt-4">
              <div class="text-xs font-medium text-[#6E665C]">点击快捷问题或输入你的真实困惑（还剩 {{ aiStatus.remainingQuestions }} 次）：</div>
              <div class="mt-2 flex flex-wrap gap-2">
                <button
                  v-for="(qp, idx) in quickAiPrompts"
                  :key="idx"
                  type="button"
                  :disabled="aiAsking"
                  class="rounded-full border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-1.5 text-[11px] text-[#4A433B] transition hover:border-[#B23A43] hover:text-[#B23A43] disabled:opacity-50"
                  @click="handleAskAi(qp)"
                >
                  {{ qp }}
                </button>
              </div>

              <div class="mt-3 flex gap-2">
                <input
                  v-model="aiQuestion"
                  type="text"
                  maxlength="200"
                  placeholder="例如：我是 INFP-T，怎么和 ESTJ 男友聊未来规划？"
                  class="flex-1 rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3.5 py-2.5 text-xs text-[#26231E] outline-none focus:border-[#B23A43]"
                  @keyup.enter="handleAskAi()"
                />
                <button
                  type="button"
                  :disabled="aiAsking || !aiQuestion.trim()"
                  class="inline-flex items-center gap-1.5 rounded-xl bg-[#26231E] px-4 py-2.5 text-xs font-semibold text-[#F7E7CE] transition hover:bg-[#3A352E] disabled:opacity-50"
                  @click="handleAskAi()"
                >
                  <Send class="h-3.5 w-3.5" />
                  <span>{{ aiAsking ? '推演中...' : '提问' }}</span>
                </button>
              </div>
            </div>
            <p v-else class="mt-4 text-center text-xs text-[#8C8378]">
              本卷宗附赠的 {{ aiStatus.maxQuestions }} 次专属场景追问已全部使用完毕。
            </p>
          </template>

          <p v-if="aiError" class="mt-2 text-xs text-[#B23A43]">{{ aiError }}</p>
        </section>
      </section>
    </template>

    <SharePosterModal
      v-if="report"
      :open="posterOpen"
      :report="report"
      @close="posterOpen = false"
    />

    <SandboxCheckoutModal
      v-if="report"
      :open="checkoutOpen"
      product-type="PersonalDeepReport"
      :target-id="report.shareCode"
      :amount-cents="report.unlockPriceCents"
      :bundle-amount-cents="report.bundlePriceCents"
      :title="`${report.profile.fullTypeCode} 个人荣格八维精解长卷`"
      @close="checkoutOpen = false"
      @unlocked="fetchReport"
    />
  </div>
</template>
