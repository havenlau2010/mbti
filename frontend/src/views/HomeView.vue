<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ArrowRight, Clock, Users, Compass, HeartHandshake, MessageCircleHeart } from 'lucide-vue-next'
import { api, type DailyMindCard, type QuestionnaireSummary } from '../api/client'
import { trackFunnelEvent } from '../utils/tracking'
import DailyCardWidget from '../components/DailyCardWidget.vue'

const router = useRouter()
const questionnaires = ref<QuestionnaireSummary[]>([])
const loading = ref(true)
const errorMsg = ref('')

const lookupCode = ref('')
const quickPairA = ref('')
const quickPairB = ref('')
const pairLoading = ref(false)
const pairError = ref('')
const dailyCard = ref<DailyMindCard | null>(null)

const showcaseTypes = [
  { code: 'INFJ', title: '灵魂引路人', style: 'bg-[#E7F2EE] text-[#2D6659] border-[#CBE1DA]' },
  { code: 'INTJ', title: '战略建筑师', style: 'bg-[#EFEBF6] text-[#56467A] border-[#DCD4EA]' },
  { code: 'ENFP', title: '星火追梦家', style: 'bg-[#E7F2EE] text-[#2D6659] border-[#CBE1DA]' },
  { code: 'ENTP', title: '灵感辩手', style: 'bg-[#EFEBF6] text-[#56467A] border-[#DCD4EA]' },
  { code: 'ISFP', title: '感官艺术家', style: 'bg-[#F8EAE5] text-[#A64B32] border-[#EBD0C6]' },
  { code: 'ISTJ', title: '秩序守护者', style: 'bg-[#E8F0F6] text-[#2C4E6B] border-[#CBDCE9]' }
]

onMounted(async () => {
  trackFunnelEvent('HomeView')
  try {
    questionnaires.value = await api.getQuestionnaires()
    api.getMyRecords()
      .then((res) => {
        if (res.assessments.length > 0 || (res.attachmentSessions && res.attachmentSessions.length > 0)) {
          dailyCard.value = res.dailyCard || null
        }
      })
      .catch(() => {})
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '无法连接后端服务'
  } finally {
    loading.value = false
  }
})

function handleLookup() {
  const code = lookupCode.value.trim().toUpperCase()
  if (!code) return
  router.push(`/result/${code}`)
}

async function handleDirectPair() {
  pairError.value = ''
  const a = quickPairA.value.trim().toUpperCase()
  const b = quickPairB.value.trim().toUpperCase()
  if (!a || !b) {
    pairError.value = '请输入双方的 8 位测评短码'
    return
  }
  pairLoading.value = true
  try {
    const res = await api.pairCompatibility({ initiatorShareCode: a, partnerShareCode: b })
    router.push(`/compatibility/${res.inviteCode}`)
  } catch (err) {
    pairError.value = err instanceof Error ? err.message : '合盘配对失败'
  } finally {
    pairLoading.value = false
  }
}
</script>

<template>
  <div class="mx-auto max-w-4xl px-4 py-7 sm:py-11">
    <!-- 东方水墨留白意境首屏 -->
    <section class="mist-hero relative overflow-hidden rounded-3xl p-6 sm:p-10">
      <!-- 东方同心圆镜星轨暗纹 SVG -->
      <svg
        class="pointer-events-none absolute -right-16 -top-16 h-72 w-72 opacity-35"
        viewBox="0 0 260 260"
      >
        <circle cx="130" cy="130" r="112" fill="none" stroke="#D5C7B2" stroke-width="1" />
        <circle cx="130" cy="130" r="82" fill="none" stroke="#D5C7B2" stroke-width="1" stroke-dasharray="4 6" />
        <circle cx="130" cy="130" r="52" fill="none" stroke="#3B7A6B" stroke-opacity="0.25" stroke-width="1.2" />
      </svg>

      <div class="relative z-10 grid items-center gap-8 md:grid-cols-12">
        <div class="md:col-span-7">
          <div class="seal-badge rounded-full px-3 py-1 text-[11px] font-semibold tracking-wider">
            <span class="inline-block h-1.5 w-1.5 rounded-full bg-[#C04851]" />
            <span>东方心理美学 · 五维光谱 × 荣格八维 × 双人合盘</span>
          </div>

          <h1 class="font-serif-cn mt-4 text-3xl font-bold leading-snug tracking-wide text-[#26231E] sm:text-4xl">
            不止四个字母，<br />照见你灵魂深处的底色
          </h1>

          <p class="mt-3.5 text-sm leading-relaxed text-[#59524A]">
            无需繁琐注册，静心答完即可免费生成五维倾向光谱、荣格八维认知图谱与国风分享签卡；亦可邀心上人或挚友同测，推演专属《双人相处说明书》。
          </p>

          <div class="mt-5 flex flex-wrap gap-2">
            <button
              v-for="t in showcaseTypes"
              :key="t.code"
              type="button"
              class="rounded-full border px-2.5 py-1 text-[11px] font-medium transition hover:-translate-y-0.5"
              :class="t.style"
              @click="router.push(`/types/${t.code}`)"
            >
              {{ t.code }} · {{ t.title }}
            </button>
          </div>
        </div>

        <!-- 右侧装饰性国风人物签卡预览（PC 端展示） -->
        <div class="hidden md:col-span-5 md:flex md:justify-end">
          <div class="relative w-64 rotate-1 rounded-2xl border border-[#DFD4C3] bg-[#FFFDF9] p-4 shadow-md transition hover:rotate-0">
            <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-2.5 text-[10px] text-[#8C8378]">
              <span>心镜人物签 · 样张</span>
              <span class="rounded border border-[#C04851]/40 px-1.5 py-0.5 font-serif-cn text-[10px] text-[#B23A43]">稀有 1.5%</span>
            </div>
            <div class="mt-3 flex items-start justify-between gap-2">
              <div>
                <div class="text-[11px] font-medium text-[#2D6659]">天青竹 · 理想共情者</div>
                <div class="mt-1 flex items-baseline gap-1.5">
                  <span class="font-serif-cn text-2xl font-bold text-[#26231E]">INFJ-T</span>
                </div>
                <div class="font-serif-cn text-xs font-semibold text-[#4A433B]">灵魂引路人</div>
              </div>
              <img src="/avatars/infj.svg" alt="INFJ" class="h-16 w-16 shrink-0 object-contain" />
            </div>
            <p class="mt-2 text-[11px] leading-relaxed text-[#6E665C]">
              「我安静地看着世界，却早已看穿每段情绪背后的故事。」
            </p>
            <div class="mt-2.5 text-[10px] text-[#8C8378]">
              代表：曼德拉 · IU · 宇智波鼬
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- 题库选择：卷壹 / 卷贰 -->
    <section class="mt-9">
      <div class="flex items-baseline justify-between">
        <div class="flex items-center gap-2">
          <span class="h-4 w-1 rounded-full bg-[#3B7A6B]" />
          <h2 class="font-serif-cn text-lg font-bold tracking-wide text-[#26231E]">择卷开测</h2>
        </div>
        <span class="text-xs text-[#8C8378]">答题进度本地自动留存，中途离开亦不丢失</span>
      </div>

      <div v-if="loading" class="mt-4 grid gap-5 sm:grid-cols-2">
        <div v-for="n in 2" :key="n" class="h-52 animate-pulse rounded-2xl bg-[#EFE9DE]" />
      </div>

      <div v-else-if="errorMsg" class="mt-4 rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-4 text-sm text-[#A8383B]">
        {{ errorMsg }}
      </div>

      <div v-else class="mt-4 grid gap-5 sm:grid-cols-2">
        <div
          v-for="(q, index) in questionnaires"
          :key="q.code"
          class="group relative flex flex-col justify-between rounded-2xl p-6 transition hover:-translate-y-0.5"
          :class="q.includesJungianFunctions ? 'gold-card' : 'paper-card'"
        >
          <div>
            <div class="flex items-center justify-between">
              <span
                class="inline-flex items-center gap-1.5 rounded-full px-3 py-0.5 text-[11px] font-semibold tracking-wide"
                :class="q.includesJungianFunctions
                  ? 'bg-[#EFE6D5] text-[#8C6223] border border-[#DFC9A3]'
                  : 'bg-[#E7F2EE] text-[#2D6659] border border-[#CBE1DA]'"
              >
                <span>{{ index === 0 ? '卷壹 · 极速观心' : '卷贰 · 八维入微（推荐）' }}</span>
              </span>
              <span class="flex items-center gap-1 text-xs text-[#8C8378]">
                <Clock class="h-3.5 w-3.5" />
                约 {{ q.estimatedMinutes }} 分钟
              </span>
            </div>

            <h3 class="font-serif-cn mt-3.5 text-xl font-bold tracking-wide text-[#26231E]">
              {{ q.title }}
            </h3>
            <p class="mt-1 text-xs font-medium" :class="q.includesJungianFunctions ? 'text-[#8C6223]' : 'text-[#2D6659]'">
              {{ q.subtitle }}
            </p>
            <p class="mt-2.5 text-xs leading-relaxed text-[#6E665C]">
              {{ q.description }}
            </p>
          </div>

          <button
            type="button"
            class="mt-6 flex w-full items-center justify-center gap-2 rounded-xl px-4 py-3 text-sm font-semibold tracking-wide text-[#FFFDF9] transition"
            :class="q.includesJungianFunctions
              ? 'bg-[#2D6659] hover:bg-[#245348] shadow-sm'
              : 'bg-[#38332E] hover:bg-[#26231E]'"
            @click="router.push(`/quiz/${q.code}`)"
          >
            <span>展卷开测（共 {{ q.questionCount }} 问）</span>
            <ArrowRight class="h-4 w-4 transition group-hover:translate-x-0.5" />
          </button>
        </div>
      </div>
    </section>

    <!-- 东方每日心镜签（有历史测评时展示） -->
    <section v-if="dailyCard" class="mt-7">
      <DailyCardWidget :card="dailyCard" />
    </section>

    <!-- V1.5 进阶矩阵：亲密依恋 × 爱的五种语言 & 心镜军师 -->
    <section class="mt-7 grid gap-5 sm:grid-cols-2">
      <div class="rounded-2xl border border-[#EAD4D6] bg-gradient-to-br from-[#FDF6F6] to-[#FFFDF9] p-5 sm:p-6">
        <div class="flex items-center justify-between text-xs">
          <span class="font-semibold text-[#B23A43]">卷叁 · 情感深度量表</span>
          <span class="rounded-full border border-[#E5C6C9] bg-[#FCF3F4] px-2.5 py-0.5 text-[10px] font-bold text-[#A3333C]">可联动 MBTI</span>
        </div>
        <h3 class="font-serif-cn mt-2 flex items-center gap-2 text-base font-bold text-[#26231E]">
          <HeartHandshake class="h-4 w-4 text-[#B23A43]" />
          <span>亲密依恋类型 × 爱的五种语言</span>
        </h3>
        <p class="mt-1.5 text-xs leading-relaxed text-[#6E665C]">
          24 问看清你在关系里的焦虑/回避本能与核心被爱频道，自动交叉 MBTI 人格生成爱情说明书。
        </p>
        <button
          type="button"
          class="mt-4 inline-flex w-full items-center justify-center gap-1.5 rounded-xl bg-[#B23A43] py-2.5 text-xs font-semibold text-white hover:bg-[#992F37]"
          @click="router.push('/attachment/quiz')"
        >
          <span>开始 24 问依恋测试</span>
          <ArrowRight class="h-3.5 w-3.5" />
        </button>
      </div>

      <div class="gold-card rounded-2xl p-5 sm:p-6">
        <div class="flex items-center justify-between text-xs">
          <span class="font-semibold text-[#8C6223]">高频实用工具 · 赠 2 次免费</span>
          <span class="rounded-full border border-[#DFC9A3] bg-[#FFFDF9] px-2.5 py-0.5 text-[10px] font-bold text-[#8C6223]">潜台词翻译</span>
        </div>
        <h3 class="font-serif-cn mt-2 flex items-center gap-2 text-base font-bold text-[#26231E]">
          <MessageCircleHeart class="h-4 w-4 text-[#B68D40]" />
          <span>心镜军师 · AI 高情商回话器</span>
        </h3>
        <p class="mt-1.5 text-xs leading-relaxed text-[#6E665C]">
          粘贴微信聊天记录或冷战僵局，结合双方人格底色一键拆解潜台词，给出温柔/边界/拉扯 3 套现成回复。
        </p>
        <button
          type="button"
          class="mt-4 inline-flex w-full items-center justify-center gap-1.5 rounded-xl bg-[#26231E] py-2.5 text-xs font-semibold text-[#F7E7CE] hover:bg-[#3A352E]"
          @click="router.push('/strategist')"
        >
          <span>打开心镜军师</span>
          <ArrowRight class="h-3.5 w-3.5" />
        </button>
      </div>
    </section>

    <!-- 快捷工具区：双人合盘 & 短码寻踪 -->
    <section class="mt-8 grid gap-5 sm:grid-cols-2">
      <div class="paper-card rounded-2xl p-5 sm:p-6">
        <div class="flex items-center gap-2 text-sm font-bold text-[#26231E]">
          <Users class="h-4 w-4 text-[#C04851]" />
          <span class="font-serif-cn tracking-wide">双人合盘 · 推演默契</span>
        </div>
        <p class="mt-1.5 text-xs leading-relaxed text-[#7A7166]">
          已有你与伴侣/挚友的 8 位测评短码？直接填入即可合盘推演契合度与相处之道。
        </p>
        <div class="mt-3.5 flex gap-2.5">
          <input
            v-model="quickPairA"
            type="text"
            maxlength="12"
            placeholder="你的短码"
            class="w-1/2 rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs font-mono uppercase text-[#26231E] placeholder-[#ACA397] outline-none transition focus:border-[#C04851] focus:bg-[#FFFDF9]"
          />
          <input
            v-model="quickPairB"
            type="text"
            maxlength="12"
            placeholder="对方短码"
            class="w-1/2 rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs font-mono uppercase text-[#26231E] placeholder-[#ACA397] outline-none transition focus:border-[#C04851] focus:bg-[#FFFDF9]"
          />
        </div>
        <p v-if="pairError" class="mt-1.5 text-xs text-[#B23A43]">{{ pairError }}</p>
        <button
          type="button"
          :disabled="pairLoading"
          class="mt-3.5 w-full rounded-xl border border-[#E5C6C9] bg-[#FCF3F4] py-2.5 text-xs font-semibold tracking-wide text-[#B23A43] transition hover:bg-[#F9E6E8] disabled:opacity-60"
          @click="handleDirectPair"
        >
          {{ pairLoading ? '正在推演合盘...' : '开启双人合盘推演' }}
        </button>
      </div>

      <div class="paper-card rounded-2xl p-5 sm:p-6">
        <div class="flex items-center gap-2 text-sm font-bold text-[#26231E]">
          <Compass class="h-4 w-4 text-[#3B7A6B]" />
          <span class="font-serif-cn tracking-wide">心镜寻踪 · 短码直达</span>
        </div>
        <p class="mt-1.5 text-xs leading-relaxed text-[#7A7166]">
          输入海报右下角的 8 位测评短码直接查阅人格长卷，或前往右上角「我的卷宗」找回订单。
        </p>
        <div class="mt-3.5 flex gap-2">
          <input
            v-model="lookupCode"
            type="text"
            maxlength="12"
            placeholder="例如：A7K9P2QX"
            class="flex-1 rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs font-mono uppercase text-[#26231E] placeholder-[#ACA397] outline-none transition focus:border-[#3B7A6B] focus:bg-[#FFFDF9]"
            @keyup.enter="handleLookup"
          />
          <button
            type="button"
            class="rounded-xl bg-[#38332E] px-4 py-2 text-xs font-semibold text-[#FFFDF9] transition hover:bg-[#26231E]"
            @click="handleLookup"
          >
            查阅
          </button>
        </div>
        <div class="mt-3.5 text-[11px] text-[#9C9286]">
          温情提示：电脑端作答可轻按数字键
          <kbd class="rounded border border-[#DFD6C7] bg-[#F5EFE6] px-1.5 py-0.5 font-mono text-[#59524A]">1</kbd>–<kbd class="rounded border border-[#DFD6C7] bg-[#F5EFE6] px-1.5 py-0.5 font-mono text-[#59524A]">5</kbd>
          行云流水般完成
        </div>
      </div>
    </section>
  </div>
</template>
