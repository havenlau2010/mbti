<script setup lang="ts">
import { computed, onMounted, onUnmounted, ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { ChevronLeft, ChevronRight, HeartHandshake, Sparkles } from 'lucide-vue-next'
import { api } from '../api/client'
import { getChannel, trackFunnelEvent } from '../utils/tracking'

const router = useRouter()

const loading = ref(true)
const errorMsg = ref('')
const title = ref('亲密依恋类型 × 爱的五种语言 · 24 问')
const questions = ref<{ id: number; tag: string; prompt: string }[]>([])
const currentIndex = ref(0)
const answers = ref<Record<number, number>>({})
const nickname = ref('')
const submitting = ref(false)

const DRAFT_KEY = 'mindprism_draft_attachment_24'

const scaleOptions = [
  { value: 5, label: '非常契合我的真实状态', sub: '几乎每次都是如此', activeClass: 'border-[#B23A43] bg-[#FDF1F2] text-[#9E333C]', dotClass: 'border-[#B23A43] bg-[#B23A43]' },
  { value: 4, label: '多数时候比较符合', sub: '通常倾向于这样做', activeClass: 'border-[#C87D65] bg-[#FCF3EF] text-[#964B35]', dotClass: 'border-[#C87D65] bg-[#C87D65]' },
  { value: 3, label: '视具体情境而定 · 中立', sub: '两种状态差不多', activeClass: 'border-[#B68D40] bg-[#FBF6EB] text-[#7A5B21]', dotClass: 'border-[#B68D40] bg-[#B68D40]' },
  { value: 2, label: '不太符合我的习惯', sub: '偶尔如此', activeClass: 'border-[#578E7E] bg-[#F3F8F6] text-[#2D6659]', dotClass: 'border-[#578E7E] bg-[#578E7E]' },
  { value: 1, label: '完全不像我', sub: '与我表现截然相反', activeClass: 'border-[#3B7A6B] bg-[#EEF6F3] text-[#235347]', dotClass: 'border-[#3B7A6B] bg-[#3B7A6B]' }
]

const currentQuestion = computed(() => questions.value[currentIndex.value] || null)
const totalCount = computed(() => questions.value.length)
const answeredCount = computed(() => Object.keys(answers.value).length)
const progressPercent = computed(() => (totalCount.value === 0 ? 0 : Math.round((answeredCount.value / totalCount.value) * 100)))
const isLastStep = computed(() => totalCount.value > 0 && currentIndex.value === totalCount.value - 1)
const allAnswered = computed(() => totalCount.value > 0 && answeredCount.value >= totalCount.value)

onMounted(async () => {
  trackFunnelEvent('QuizStart', 'attachment_24')
  try {
    const res = await api.getAttachmentQuestions()
    title.value = res.title
    questions.value = res.questions
    const saved = localStorage.getItem(DRAFT_KEY)
    if (saved) {
      const parsed = JSON.parse(saved) as { answers?: Record<number, number>; index?: number }
      if (parsed.answers) answers.value = parsed.answers
      if (typeof parsed.index === 'number' && parsed.index < res.questions.length) {
        currentIndex.value = parsed.index
      }
    }
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载亲密依恋题库失败'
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
    localStorage.setItem(DRAFT_KEY, JSON.stringify({ answers: answers.value, index: currentIndex.value }))
  },
  { deep: true }
)

function selectOption(val: number) {
  if (!currentQuestion.value) return
  answers.value[currentQuestion.value.id] = val
  if (currentIndex.value < totalCount.value - 1) {
    setTimeout(() => {
      if (currentIndex.value < totalCount.value - 1) currentIndex.value++
    }, 150)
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
  if (!allAnswered.value || submitting.value) return
  submitting.value = true
  errorMsg.value = ''
  try {
    const res = await api.submitAttachment({
      nickname: nickname.value.trim() || undefined,
      channel: getChannel(),
      answers: questions.value.map((q) => ({
        questionId: q.id,
        value: answers.value[q.id] ?? 3
      }))
    })
    localStorage.removeItem(DRAFT_KEY)
    router.replace(`/attachment/result/${res.shareCode}`)
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '提交失败，请重试'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <div class="mx-auto max-w-2xl px-4 py-6 sm:py-10">
    <div v-if="loading" class="h-80 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <div v-else-if="errorMsg && questions.length === 0" class="rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-5 text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <div v-else-if="currentQuestion" class="paper-card rounded-3xl p-5 sm:p-8">
      <div class="flex items-center justify-between text-xs text-[#7A7166]">
        <span class="inline-flex items-center gap-1.5 font-medium text-[#B23A43]">
          <HeartHandshake class="h-4 w-4" />
          <span>{{ title }}</span>
        </span>
        <span class="font-serif-cn tracking-wide">
          第 <strong class="text-sm text-[#26231E]">{{ String(currentIndex + 1).padStart(2, '0') }}</strong> / {{ totalCount }} 问
          <span class="ml-1 text-[11px] text-[#9C9286]">（{{ progressPercent }}%）</span>
        </span>
      </div>

      <div class="mt-2.5 h-1.5 w-full overflow-hidden rounded-full bg-[#EDE6DA]">
        <div
          class="h-full rounded-full bg-gradient-to-r from-[#B23A43] to-[#B68D40] transition-all duration-300"
          :style="{ width: progressPercent + '%' }"
        />
      </div>

      <div class="mt-6">
        <span class="inline-block rounded-full border border-[#E5C6C9] bg-[#FCF3F4] px-2.5 py-0.5 text-[11px] font-medium text-[#A3333C]">
          {{ currentQuestion.tag }}
        </span>
        <h2 class="font-serif-cn mt-3 text-lg font-bold leading-relaxed text-[#26231E] sm:text-xl">
          {{ currentQuestion.prompt }}
        </h2>
      </div>

      <div class="mt-6 space-y-2.5">
        <button
          v-for="opt in scaleOptions"
          :key="opt.value"
          type="button"
          class="flex w-full items-center justify-between rounded-2xl border p-3.5 text-left transition"
          :class="answers[currentQuestion.id] === opt.value ? opt.activeClass : 'border-[#E7DFD2] bg-[#FAF7F2]/70 hover:bg-[#FFFDF9]'"
          @click="selectOption(opt.value)"
        >
          <div>
            <div class="text-sm font-semibold">{{ opt.label }}</div>
            <div class="text-[11px] opacity-80">{{ opt.sub }}</div>
          </div>
          <span
            class="h-4 w-4 shrink-0 rounded-full border-2"
            :class="answers[currentQuestion.id] === opt.value ? opt.dotClass : 'border-[#D5CBBF]'"
          />
        </button>
      </div>

      <div v-if="isLastStep" class="mt-6 rounded-2xl border border-[#EAE0CE] bg-[#FAF5EB] p-4">
        <label class="block text-xs font-medium text-[#7A5B21]">你的昵称或称呼（选填，用于生成专属依恋报告）</label>
        <input
          v-model="nickname"
          type="text"
          maxlength="24"
          placeholder="例如：晚风、小橘"
          class="mt-2 w-full rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3.5 py-2 text-xs text-[#26231E] outline-none focus:border-[#B23A43]"
        />
      </div>

      <p v-if="errorMsg" class="mt-3 text-xs text-[#B23A43]">{{ errorMsg }}</p>

      <div class="mt-7 flex items-center justify-between gap-3 border-t border-[#EFE8DC] pt-4">
        <button
          type="button"
          :disabled="currentIndex === 0"
          class="inline-flex items-center gap-1 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-4 py-2.5 text-xs font-semibold text-[#4A433B] disabled:opacity-40"
          @click="currentIndex--"
        >
          <ChevronLeft class="h-4 w-4" />
          <span>上一问</span>
        </button>

        <button
          v-if="!isLastStep"
          type="button"
          class="inline-flex items-center gap-1 rounded-xl bg-[#26231E] px-5 py-2.5 text-xs font-semibold text-[#FFFDF9]"
          @click="currentIndex++"
        >
          <span>下一问</span>
          <ChevronRight class="h-4 w-4" />
        </button>

        <button
          v-else
          type="button"
          :disabled="!allAnswered || submitting"
          class="inline-flex items-center gap-1.5 rounded-xl bg-[#B23A43] px-6 py-2.5 text-xs font-semibold text-white shadow-sm hover:bg-[#992F37] disabled:opacity-50"
          @click="handleSubmit"
        >
          <Sparkles class="h-4 w-4" />
          <span>{{ submitting ? '正在推演依恋画像...' : '交卷揭晓依恋与爱语' }}</span>
        </button>
      </div>
    </div>
  </div>
</template>
