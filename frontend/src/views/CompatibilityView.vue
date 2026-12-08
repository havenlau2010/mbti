<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Users, Sparkles, Lock, HeartHandshake, AlertTriangle, MessageSquareHeart, ArrowRight, Share2, Send } from 'lucide-vue-next'
import { api, type AiFollowUpStatus, type CompatibilityPreview } from '../api/client'
import { formatYuan, getGroupTheme } from '../utils/theme'
import SandboxCheckoutModal from '../components/SandboxCheckoutModal.vue'
import CouplePosterModal from '../components/CouplePosterModal.vue'

const route = useRoute()
const router = useRouter()
const inviteCode = computed(() => String(route.params.inviteCode || ''))

const data = ref<CompatibilityPreview | null>(null)
const loading = ref(true)
const errorMsg = ref('')
const partnerCodeInput = ref('')
const pairing = ref(false)
const pairError = ref('')
const checkoutOpen = ref(false)
const posterOpen = ref(false)

const aiStatus = ref<AiFollowUpStatus | null>(null)
const aiLoading = ref(false)
const aiQuestion = ref('')
const aiAsking = ref(false)
const aiError = ref('')

const coupleQuickPrompts = [
  '我们吵架或冷战时，怎么快速破冰不伤感情？',
  '平时约会或规划周末旅行，怎样分工最舒服？',
  '如何用对方最能听进去的方式表达我的委屈？'
]

async function loadCoupleAiFollowUps() {
  if (!data.value?.isUnlocked) return
  aiLoading.value = true
  aiError.value = ''
  try {
    aiStatus.value = await api.getCoupleAiFollowUps(data.value.inviteCode)
  } catch (err) {
    aiError.value = err instanceof Error ? err.message : '加载双人关系参谋失败'
  } finally {
    aiLoading.value = false
  }
}

async function handleAskCoupleAi(preset?: string) {
  if (!data.value || aiAsking.value) return
  const q = (preset ?? aiQuestion.value).trim()
  if (!q) return
  aiAsking.value = true
  aiError.value = ''
  try {
    const res = await api.askCoupleAiFollowUp(data.value.inviteCode, q)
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

async function fetchCompat() {
  loading.value = true
  errorMsg.value = ''
  try {
    data.value = await api.getCompatibility(inviteCode.value)
    if (data.value?.isUnlocked) {
      await loadCoupleAiFollowUps()
    }
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载合盘失败'
  } finally {
    loading.value = false
  }
}

onMounted(fetchCompat)

async function handlePairWithExistingCode() {
  pairError.value = ''
  const code = partnerCodeInput.value.trim().toUpperCase()
  if (!code) {
    pairError.value = '请输入你自己的 8 位测评短码'
    return
  }
  pairing.value = true
  try {
    data.value = await api.pairCompatibility({
      inviteCode: inviteCode.value,
      partnerShareCode: code
    })
  } catch (err) {
    pairError.value = err instanceof Error ? err.message : '配对失败'
  } finally {
    pairing.value = false
  }
}
</script>

<template>
  <div class="mx-auto max-w-3xl px-4 py-6 sm:py-10">
    <div v-if="loading" class="h-64 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <div v-else-if="errorMsg" class="rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-6 text-center text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <!-- 状态一：虚席以待好友赴约 -->
    <template v-else-if="data && !data.isCompleted">
      <section class="mist-hero rounded-3xl p-6 text-center sm:p-10">
        <div class="mx-auto flex h-14 w-14 items-center justify-center rounded-full border border-[#E5C6C9] bg-[#FCF3F4] text-[#B23A43]">
          <Users class="h-6 w-6" />
        </div>
        <h1 class="font-serif-cn mt-4 text-2xl font-bold tracking-wide text-[#26231E]">
          {{ data.initiator.nickname }} 邀你共启「心镜 · 双人合盘」
        </h1>
        <p class="mx-auto mt-2.5 max-w-lg text-sm leading-relaxed text-[#59524A]">
          对方的人格底色为
          <strong class="font-semibold text-[#B23A43]">{{ data.initiator.fullTypeCode }} · {{ data.initiator.title }}</strong>。
          静心完成下方测评后，即刻推演你们的灵魂契合指数与相处之道。
        </p>

        <div class="mt-7 flex flex-col gap-3 sm:flex-row sm:justify-center">
          <button
            type="button"
            class="inline-flex items-center justify-center gap-2 rounded-2xl bg-[#B23A43] px-6 py-3.5 text-sm font-semibold tracking-wide text-[#FFFDF9] shadow-sm transition hover:bg-[#992F37]"
            @click="router.push(`/quiz/quick_28?invite=${data.inviteCode}`)"
          >
            <span>3 分钟极速观心并自动合盘</span>
            <ArrowRight class="h-4 w-4" />
          </button>
          <button
            type="button"
            class="inline-flex items-center justify-center gap-2 rounded-2xl border border-[#DFD6C7] bg-[#FFFDF9] px-6 py-3.5 text-sm font-semibold text-[#3D3730] transition hover:bg-[#F5EFE6]"
            @click="router.push(`/quiz/pro_72?invite=${data.inviteCode}`)"
          >
            <span>选做 72 问专业荣格八维版</span>
          </button>
        </div>

        <div class="mx-auto mt-8 max-w-md border-t border-[#E6DDD0] pt-6">
          <div class="text-xs font-medium text-[#7A7166]">若你此前已在心镜测过，直接填入你的 8 位短码即可合盘：</div>
          <div class="mt-2.5 flex gap-2">
            <input
              v-model="partnerCodeInput"
              type="text"
              maxlength="12"
              placeholder="输入你的 8 位测评短码"
              class="flex-1 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-3.5 py-2.5 text-xs font-mono uppercase text-[#26231E] outline-none focus:border-[#C04851]"
            />
            <button
              type="button"
              :disabled="pairing"
              class="rounded-xl bg-[#26231E] px-4 py-2.5 text-xs font-semibold text-[#FFFDF9] hover:bg-[#3A352E] disabled:opacity-60"
              @click="handlePairWithExistingCode"
            >
              {{ pairing ? '推演中...' : '立即合盘' }}
            </button>
          </div>
          <p v-if="pairError" class="mt-1.5 text-xs text-[#B23A43]">{{ pairError }}</p>
        </div>
      </section>
    </template>

    <!-- 状态二：已完成双人合盘 -->
    <template v-else-if="data && data.isCompleted && data.partner">
      <section
        class="relative overflow-hidden rounded-3xl p-6 text-[#FFFDF9] shadow-lg sm:p-8"
        style="background: linear-gradient(155deg, #6E2D38 0%, #863946 52%, #48283A 100%);"
      >
        <svg class="pointer-events-none absolute -right-12 -top-12 h-52 w-52 opacity-12" viewBox="0 0 200 200">
          <circle cx="85" cy="100" r="62" fill="none" stroke="white" stroke-width="1.5" />
          <circle cx="120" cy="100" r="62" fill="none" stroke="white" stroke-width="1.2" stroke-dasharray="4 5" />
        </svg>

        <div class="relative z-10 flex items-center justify-between text-xs text-white/80">
          <span>心镜双人合盘卷 · 编号 {{ data.inviteCode }}</span>
          <button
            type="button"
            class="inline-flex items-center gap-1.5 rounded-full border border-white/35 bg-[#FFFDF9] px-3.5 py-1.5 text-xs font-bold text-[#26231E] shadow-xs transition hover:-translate-y-0.5"
            @click="posterOpen = true"
          >
            <Share2 class="h-3.5 w-3.5 text-[#B23A43]" />
            <span>生成良缘合盘签</span>
          </button>
        </div>

        <div class="relative z-10 mt-6 flex items-center justify-between gap-2 sm:justify-around">
          <div class="text-center">
            <div class="inline-block rounded-xl px-3 py-1 text-xs font-bold" :class="getGroupTheme(data.initiator.group).badgeBg">
              {{ data.initiator.fullTypeCode }}
            </div>
            <div class="font-serif-cn mt-2 text-base font-bold">{{ data.initiator.nickname }}</div>
            <div class="text-[11px] text-white/75">{{ data.initiator.title }}</div>
          </div>

          <div class="flex flex-col items-center">
            <div class="flex h-20 w-20 flex-col items-center justify-center rounded-full border-2 border-[#F5D6B8]/70 bg-white/10 backdrop-blur">
              <span class="font-serif-cn text-2xl font-bold text-white">{{ data.overallScore }}<span class="text-xs">%</span></span>
              <span class="text-[10px] text-[#F5D6B8]">默契指数</span>
            </div>
            <span class="font-serif-cn mt-2 rounded-full border border-[#F5D6B8]/35 bg-white/12 px-3 py-0.5 text-xs font-semibold text-[#FCE6C9]">
              「{{ data.relationArchetype }}」
            </span>
          </div>

          <div class="text-center">
            <div class="inline-block rounded-xl px-3 py-1 text-xs font-bold" :class="getGroupTheme(data.partner.group).badgeBg">
              {{ data.partner.fullTypeCode }}
            </div>
            <div class="font-serif-cn mt-2 text-base font-bold">{{ data.partner.nickname }}</div>
            <div class="text-[11px] text-white/75">{{ data.partner.title }}</div>
          </div>
        </div>

        <p class="relative z-10 mt-6 rounded-2xl border border-white/15 bg-black/15 p-4 text-sm leading-relaxed text-white/95 backdrop-blur-xs">
          {{ data.freeSummary }}
        </p>
      </section>

      <!-- 二级裂变接力：跳转查看个人完整卷宗并开启自己的合盘 -->
      <section class="mt-5 flex flex-col justify-between gap-3 rounded-2xl border border-[#DFD6C7] bg-[#FAF7F2] p-4 sm:flex-row sm:items-center">
        <div class="text-xs text-[#59524A]">
          <div class="font-serif-cn font-bold text-[#26231E]">还没看自己的详细八维解析？或想邀其他朋友一起测？</div>
          <div class="mt-0.5 text-[11px] text-[#7A7166]">进入个人心镜卷宗，即可保存专属签卡并发起你的 1 对 N 合盘</div>
        </div>
        <div class="flex shrink-0 flex-wrap gap-2">
          <button
            type="button"
            class="inline-flex items-center gap-1 rounded-xl bg-[#26231E] px-3.5 py-2 text-xs font-semibold text-[#FFFDF9] transition hover:bg-[#3A352E]"
            @click="router.push(`/result/${data.partner.shareCode}`)"
          >
            <span>{{ data.partner.nickname }} 的个人卷宗</span>
            <ArrowRight class="h-3.5 w-3.5" />
          </button>
          <button
            type="button"
            class="inline-flex items-center gap-1 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-3 py-2 text-xs font-semibold text-[#4A433B] transition hover:bg-[#F5EFE6]"
            @click="router.push(`/result/${data.initiator.shareCode}`)"
          >
            <span>{{ data.initiator.nickname }} 的卷宗</span>
          </button>
        </div>
      </section>

      <!-- 免费默契火花 -->
      <section class="paper-card mt-6 rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <Sparkles class="h-4 w-4 text-[#B68D40]" />
          <span>同频共振 · 默契亮点速览</span>
        </h2>
        <ul class="mt-3.5 space-y-2.5">
          <li
            v-for="(pt, i) in data.freeSparkPoints"
            :key="i"
            class="flex items-start gap-2.5 text-sm leading-relaxed text-[#4A433B]"
          >
            <HeartHandshake class="mt-0.5 h-4 w-4 shrink-0 text-[#C04851]" />
            <span>{{ pt }}</span>
          </li>
        </ul>
      </section>

      <!-- 付费墙：鎏金合盘锦囊 -->
      <section v-if="!data.isUnlocked" class="gold-card mt-6 rounded-3xl p-6 sm:p-7">
        <div class="flex flex-wrap items-center justify-between gap-2">
          <div>
            <span class="inline-flex items-center gap-1 rounded-full border border-[#DFC9A3] bg-[#F5EBD8] px-3 py-0.5 text-[11px] font-semibold text-[#8C6223]">
              <Lock class="h-3 w-3" />
              双人相处锦囊 · 待启封
            </span>
            <h2 class="font-serif-cn mt-2 text-lg font-bold tracking-wide text-[#26231E] sm:text-xl">
              {{ data.initiator.fullTypeCode }} × {{ data.partner.fullTypeCode }} 专属沟通翻译与避坑指南
            </h2>
          </div>
          <div class="text-right">
            <div class="text-xs text-[#9C9286] line-through">原价 ¥29.9</div>
            <div class="font-serif-cn text-2xl font-bold text-[#B23A43]">{{ formatYuan(data.unlockPriceCents) }}</div>
          </div>
        </div>

        <div class="mt-4 space-y-3">
          <div
            v-for="ch in data.lockedChapters"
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
          class="mt-6 flex w-full items-center justify-center gap-2 rounded-2xl bg-[#B23A43] py-4 text-sm font-semibold tracking-wider text-[#FFFDF9] shadow-md transition hover:bg-[#992F37]"
          @click="checkoutOpen = true"
        >
          <Lock class="h-4 w-4 text-[#FCE6C9]" />
          <span>启封双人相处说明书（{{ formatYuan(data.unlockPriceCents) }} 一次买断）</span>
        </button>
      </section>

      <!-- 已解锁完整合盘长卷 -->
      <section v-else-if="data.fullReport" class="mt-6 space-y-5">
        <div class="rounded-3xl border border-[#E5C6C9] bg-[#FCF3F4] p-5">
          <div class="flex items-center gap-2 text-xs font-bold text-[#A3333C]">
            <AlertTriangle class="h-4 w-4" />
            <span class="font-serif-cn tracking-wide">相处暗礁 · 高频摩擦预警</span>
          </div>
          <ul class="mt-2 space-y-1.5 text-xs leading-relaxed text-[#59524A]">
            <li v-for="(t, i) in data.fullReport.conflictTriggers" :key="i">• {{ t }}</li>
          </ul>
        </div>

        <article
          v-for="ch in data.fullReport.chapters"
          :key="ch.key"
          class="paper-card rounded-3xl p-6 sm:p-7"
        >
          <div class="flex items-center gap-2">
            <span class="h-4 w-1 rounded-full bg-[#B23A43]" />
            <h3 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">{{ ch.title }}</h3>
          </div>
          <p class="mt-1.5 text-xs font-medium text-[#A3333C]">{{ ch.summary }}</p>
          <div class="mt-4 space-y-3.5 text-sm leading-loose text-[#3D3730]">
            <p v-for="(p, i) in ch.paragraphs" :key="i">{{ p }}</p>
          </div>
          <div class="mt-5 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4">
            <div class="flex items-center gap-1.5 text-xs font-bold text-[#8C6223]">
              <MessageSquareHeart class="h-3.5 w-3.5 text-[#C04851]" />
              <span class="font-serif-cn tracking-wide">温言良方 · 建议话术</span>
            </div>
            <ul class="mt-2 space-y-1.5 text-xs leading-relaxed text-[#59524A]">
              <li v-for="(tip, i) in ch.actionTips" :key="i">• {{ tip }}</li>
            </ul>
          </div>
        </article>

        <!-- 双人关系 AI 参谋：3 次专属相处追问 -->
        <section class="gold-card rounded-3xl p-6 sm:p-7">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div class="flex items-center gap-2">
              <MessageSquareHeart class="h-5 w-5 text-[#B23A43]" />
              <h3 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">
                心镜双人参谋 · 专属相处追问
              </h3>
            </div>
            <span
              v-if="aiStatus"
              class="rounded-full border border-[#DFC9A3] bg-[#FFFDF9] px-3 py-0.5 text-[11px] font-semibold text-[#8C6223]"
            >
              剩余 {{ aiStatus.remainingQuestions }} / {{ aiStatus.maxQuestions }} 次追问
            </span>
          </div>

          <div v-if="aiLoading" class="mt-4 h-24 animate-pulse rounded-2xl bg-[#EFE9DE]" />

          <template v-else-if="aiStatus">
            <p class="mt-3 rounded-2xl border border-[#EAE0CE] bg-[#FFFDF9]/90 p-4 text-xs leading-relaxed text-[#59524A]">
              {{ aiStatus.customLetter }}
            </p>

            <div v-if="aiStatus.history.length > 0" class="mt-4 space-y-3">
              <div
                v-for="item in aiStatus.history"
                :key="item.id"
                class="rounded-2xl border border-[#E7DFD2] bg-[#FFFDF9] p-4"
              >
                <div class="text-xs font-bold text-[#B23A43]">问：{{ item.question }}</div>
                <div class="mt-2 whitespace-pre-line text-sm leading-relaxed text-[#3D3730]">{{ item.answer }}</div>
              </div>
            </div>

            <div v-if="aiStatus.remainingQuestions > 0" class="mt-4 border-t border-[#E6DAC5] pt-4">
              <div class="text-xs font-medium text-[#6E665C]">点击快捷问题或输入你们的真实困扰：</div>
              <div class="mt-2 flex flex-wrap gap-2">
                <button
                  v-for="(qp, idx) in coupleQuickPrompts"
                  :key="idx"
                  type="button"
                  :disabled="aiAsking"
                  class="rounded-full border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-1.5 text-[11px] text-[#4A433B] transition hover:border-[#B23A43] hover:text-[#B23A43] disabled:opacity-50"
                  @click="handleAskCoupleAi(qp)"
                >
                  {{ qp }}
                </button>
              </div>

              <div class="mt-3 flex gap-2">
                <input
                  v-model="aiQuestion"
                  type="text"
                  maxlength="200"
                  placeholder="例如：冷战两天了，怎么开口既不丢面子又能和好？"
                  class="flex-1 rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3.5 py-2.5 text-xs text-[#26231E] outline-none focus:border-[#B23A43]"
                  @keyup.enter="handleAskCoupleAi()"
                />
                <button
                  type="button"
                  :disabled="aiAsking || !aiQuestion.trim()"
                  class="inline-flex items-center gap-1.5 rounded-xl bg-[#26231E] px-4 py-2.5 text-xs font-semibold text-[#F7E7CE] transition hover:bg-[#3A352E] disabled:opacity-50"
                  @click="handleAskCoupleAi()"
                >
                  <Send class="h-3.5 w-3.5" />
                  <span>{{ aiAsking ? '推演中...' : '提问' }}</span>
                </button>
              </div>
            </div>
            <p v-else class="mt-4 text-center text-xs text-[#8C8378]">
              本合盘附赠的 {{ aiStatus.maxQuestions }} 次专属关系追问已全部使用完毕。
            </p>
          </template>

          <p v-if="aiError" class="mt-2 text-xs text-[#B23A43]">{{ aiError }}</p>
        </section>
      </section>
    </template>

    <SandboxCheckoutModal
      v-if="data && data.partner"
      :open="checkoutOpen"
      product-type="CoupleCompatibilityReport"
      :target-id="data.inviteCode"
      :amount-cents="data.unlockPriceCents"
      :title="`${data.initiator.fullTypeCode} × ${data.partner.fullTypeCode} 双人相处说明书`"
      @close="checkoutOpen = false"
      @unlocked="fetchCompat"
    />

    <CouplePosterModal
      v-if="data && data.partner"
      :open="posterOpen"
      :data="data"
      @close="posterOpen = false"
    />
  </div>
</template>
