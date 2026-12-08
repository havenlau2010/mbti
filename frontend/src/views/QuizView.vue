<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ChevronLeft, ChevronRight, Sparkles, Users } from 'lucide-vue-next'
import { api, type QuestionnaireDetail } from '../api/client'
import { getChannel, trackFunnelEvent } from '../utils/tracking'

const route = useRoute()
const router = useRouter()

const code = computed(() => String(route.params.code || 'quick_28'))
const inviteCode = computed(() => (route.query.invite ? String(route.query.invite) : undefined))
const pairShareCode = computed(() => (route.query.pair ? String(route.query.pair).trim().toUpperCase() : undefined))

const questionnaire = ref<QuestionnaireDetail | null>(null)
const loading = ref(true)
const errorMsg = ref('')
const currentIndex = ref(0)
const answers = ref<Record<number, number>>({})
const nickname = ref('')
const submitting = ref(false)

/**
 * 符合国人心理测评阅读习惯的纵向 5 档温润选项（从最符合到最不符合，热区充裕，指尖易点）
 */
const scaleOptions = [
  {
    value: 5,
    label: '非常契合我的真实状态',
    sub: '几乎每次都是如此',
    activeClass: 'border-[#3B7A6B] bg-[#EEF6F3] text-[#235347]',
    dotClass: 'border-[#3B7A6B] bg-[#3B7A6B]'
  },
  {
    value: 4,
    label: '多数时候比较符合',
    sub: '通常倾向于这样做',
    activeClass: 'border-[#578E7E] bg-[#F3F8F6] text-[#2D6659]',
    dotClass: 'border-[#578E7E] bg-[#578E7E]'
  },
  {
    value: 3,
    label: '视具体情境而定 · 中立',
    sub: '两种状态在我身上差不多',
    activeClass: 'border-[#B68D40] bg-[#FBF6EB] text-[#7A5B21]',
    dotClass: 'border-[#B68D40] bg-[#B68D40]'
  },
  {
    value: 2,
    label: '不太符合我的习惯',
    sub: '偶尔如此，并非本能反应',
    activeClass: 'border-[#C87D65] bg-[#FCF3EF] text-[#964B35]',
    dotClass: 'border-[#C87D65] bg-[#C87D65]'
  },
  {
    value: 1,
    label: '完全不像我',
    sub: '与我的日常表现截然相反',
    activeClass: 'border-[#C04851] bg-[#FDF1F2] text-[#A3333C]',
    dotClass: 'border-[#C04851] bg-[#C04851]'
  }
]

const draftKey = computed(() => `mindprism_draft_${code.value}`)

const currentQuestion = computed(() => questionnaire.value?.questions[currentIndex.value] || null)
const totalCount = computed(() => questionnaire.value?.questions.length || 0)
const answeredCount = computed(() => Object.keys(answers.value).length)
const progressPercent = computed(() =>
  totalCount.value === 0 ? 0 : Math.round((answeredCount.value / totalCount.value) * 100)
)
const isLastStep = computed(() => totalCount.value > 0 && currentIndex.value === totalCount.value - 1)
const allAnswered = computed(() => totalCount.value > 0 && answeredCount.value >= totalCount.value)

function padNum(n: number): string {
  return String(n).padStart(2, '0')
}

onMounted(async () => {
  trackFunnelEvent('QuizStart', code.value)
  try {
    questionnaire.value = await api.getQuestionnaire(code.value)
    const saved = localStorage.getItem(draftKey.value)
    if (saved) {
      const parsed = JSON.parse(saved) as { answers?: Record<number, number>; index?: number }
      if (parsed.answers) answers.value = parsed.answers
      if (typeof parsed.index === 'number' && parsed.index < (questionnaire.value?.questions.length || 0)) {
        currentIndex.value = parsed.index
      }
    }
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载题库失败'
  } finally {
    loading.value = false
  }
  window.addEventListener('keydown', handleKeydown)
})

onUnmounted(() => {
  window.removeEventListener('keydown', handleKeydown)
})

watch(
  [answers, currentIndex],
  () => {
    localStorage.setItem(
      draftKey.value,
      JSON.stringify({ answers: answers.value, index: currentIndex.value })
    )
  },
  { deep: true }
)

function selectOption(val: number) {
  if (!currentQuestion.value) return
  answers.value[currentQuestion.value.id] = val
  if (currentIndex.value < totalCount.value - 1) {
    setTimeout(() => {
      if (currentIndex.value < totalCount.value - 1) {
        currentIndex.value++
      }
    }, 160)
  }
}

function handleKeydown(e: KeyboardEvent) {
  if (e.target instanceof HTMLInputElement || e.target instanceof HTMLTextAreaElement) return
  if (['1', '2', '3', '4', '5'].includes(e.key)) {
    selectOption(Number(e.key))
  } else if (e.key === 'ArrowLeft' && currentIndex.value > 0) {
    currentIndex.value--
  } else if (e.key === 'ArrowRight' && currentIndex.value < totalCount.value - 1) {
    currentIndex.value++
  }
}

async function handleSubmit() {
  if (!questionnaire.value || !allAnswered.value || submitting.value) return
  submitting.value = true
  errorMsg.value = ''
  try {
    const payload = {
      questionnaireCode: questionnaire.value.code,
      nickname: nickname.value.trim() || undefined,
      inviteCode: inviteCode.value,
      pairInitiatorShareCode: pairShareCode.value,
      channel: getChannel(),
      answers: questionnaire.value.questions.map((q) => ({
        questionId: q.id,
        value: answers.value[q.id] ?? 3
      }))
    }
    const res = await api.submitAssessment(payload)
    localStorage.removeItem(draftKey.value)

    if (res.completedInviteCode) {
      router.replace(`/compatibility/${res.completedInviteCode}`)
    } else {
      router.replace(`/result/${res.shareCode}`)
    }
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '提交测评失败'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="mx-auto max-w-2xl px-4 py-6 sm:py-10">
    <!-- 合盘邀请提示条 -->
    <div
      v-if="pairShareCode || inviteCode"
      class="mb-4 flex items-center gap-2.5 rounded-2xl border border-[#E5C6C9] bg-[#FCF3F4] px-4 py-3 text-xs font-medium text-[#9E333C]"
    >
      <Users class="h-4 w-4 shrink-0 text-[#C04851]" />
      <span>
        正在赴约好友的双人合盘（{{ pairShareCode ? `好友短码 ${pairShareCode}` : `邀请码 ${inviteCode}` }}），答完即刻揭晓你们的默契度！
      </span>
    </div>

    <div v-if="loading" class="h-80 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <div v-else-if="errorMsg && !questionnaire" class="rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-5 text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <div v-else-if="questionnaire && currentQuestion" class="paper-card rounded-3xl p-5 sm:p-8">
      <!-- 顶部书卷进度条 -->
      <div class="flex items-center justify-between text-xs text-[#7A7166]">
        <span class="font-medium">{{ questionnaire.title }}</span>
        <span class="font-serif-cn tracking-wide">
          第 <strong class="text-sm text-[#26231E]">{{ padNum(currentIndex + 1) }}</strong> / {{ padNum(totalCount) }} 问
          <span class="ml-1 text-[11px] text-[#9C9286]">（{{ progressPercent }}%）</span>
        </span>
      </div>
      <div class="mt-2.5 h-1.5 w-full overflow-hidden rounded-full bg-[#EDE6DA]">
        <div
          class="h-full rounded-full bg-gradient-to-r from-[#3B7A6B] to-[#65548C] transition-all duration-300"
          :style="{ width: progressPercent + '%' }"
        />
      </div>

      <!-- 题目卡片 -->
      <Transition name="fade-slide" mode="out-in">
        <div :key="currentQuestion.id" class="mt-7 min-h-[108px]">
          <span
            v-if="currentQuestion.scenarioTag"
            class="inline-block rounded-full border border-[#E4DBCD] bg-[#F6F1E8] px-3 py-0.5 text-[11px] font-medium text-[#6E665C]"
          >
            {{ currentQuestion.scenarioTag }}
          </span>
          <h2 class="font-serif-cn mt-3.5 text-lg font-bold leading-relaxed tracking-wide text-[#26231E] sm:text-xl">
            {{ currentQuestion.prompt }}
          </h2>
        </div>
      </Transition>

      <!-- 纵向 5 档宣纸胶囊选项（贴合第一直觉即可，无需反复纠结） -->
      <div class="mt-5 space-y-2.5">
        <button
          v-for="opt in scaleOptions"
          :key="opt.value"
          type="button"
          class="flex w-full items-center justify-between rounded-2xl border px-4 py-3 text-left transition-all"
          :class="
            answers[currentQuestion.id] === opt.value
              ? opt.activeClass + ' shadow-xs'
              : 'border-[#E7DFD2] bg-[#FAF7F2]/65 text-[#3D3831] hover:border-[#D2C5B2] hover:bg-[#FFFDF9]'
          "
          @click="selectOption(opt.value)"
        >
          <div class="flex items-center gap-3">
            <span
              class="flex h-4 w-4 shrink-0 items-center justify-center rounded-full border transition-all"
              :class="
                answers[currentQuestion.id] === opt.value
                  ? opt.dotClass
                  : 'border-[#C8BCAE] bg-[#FFFDF9]'
              "
            >
              <span
                v-if="answers[currentQuestion.id] === opt.value"
                class="h-1.5 w-1.5 rounded-full bg-white"
              />
            </span>
            <div>
              <div class="text-sm font-semibold">{{ opt.label }}</div>
              <div class="text-[11px] opacity-70">{{ opt.sub }}</div>
            </div>
          </div>

          <span class="hidden rounded-md border border-[#E4DBCD] bg-[#FFFDF9]/80 px-1.5 py-0.5 font-mono text-[10px] text-[#9C9286] sm:inline-block">
            {{ opt.value }}
          </span>
        </button>
      </div>

      <!-- 最后一题署名与揭晓区 -->
      <div v-if="isLastStep || allAnswered" class="gold-card mt-7 rounded-2xl p-4 sm:p-5">
        <label class="block text-xs font-semibold text-[#4A433B]">
          为你的专属人格签卡落款署名（选填）
        </label>
        <input
          v-model="nickname"
          type="text"
          maxlength="20"
          placeholder="例如：林夕 / 听雨客 / 阿禾"
          class="mt-2 w-full rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3.5 py-2.5 text-sm text-[#26231E] placeholder-[#ACA397] outline-none focus:border-[#3B7A6B]"
        />
        <p v-if="errorMsg" class="mt-2 text-xs text-[#B23A43]">{{ errorMsg }}</p>
        <button
          type="button"
          :disabled="!allAnswered || submitting"
          class="mt-3.5 flex w-full items-center justify-center gap-2 rounded-xl bg-[#2D6659] py-3.5 text-sm font-semibold tracking-wider text-[#FFFDF9] shadow-sm transition hover:bg-[#235247] disabled:opacity-50"
          @click="handleSubmit"
        >
          <Sparkles class="h-4 w-4" />
          <span>{{ submitting ? '正在研墨推演人格图谱...' : allAnswered ? '启封我的人格长卷' : `尚余 ${totalCount - answeredCount} 问待答` }}</span>
        </button>
      </div>

      <!-- 底部翻页 -->
      <div class="mt-6 flex items-center justify-between border-t border-[#EFE8DC] pt-4 text-xs text-[#7A7166]">
        <button
          type="button"
          :disabled="currentIndex === 0"
          class="flex items-center gap-1 rounded-lg px-3 py-2 font-medium transition hover:bg-[#F5EFE6] disabled:opacity-30"
          @click="currentIndex--"
        >
          <ChevronLeft class="h-4 w-4" />
          <span>上一问</span>
        </button>

        <span class="text-[#9C9286]">凭第一直觉作答最准 · 已成 {{ answeredCount }} / {{ totalCount }}</span>

        <button
          type="button"
          :disabled="currentIndex >= totalCount - 1"
          class="flex items-center gap-1 rounded-lg px-3 py-2 font-medium transition hover:bg-[#F5EFE6] disabled:opacity-30"
          @click="currentIndex++"
        >
          <span>下一问</span>
          <ChevronRight class="h-4 w-4" />
        </button>
      </div>
    </div>
  </div>
</template>
