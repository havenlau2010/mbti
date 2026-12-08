<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { MessageCircleHeart, Sparkles, Copy, Crown, Zap, Send, Check } from 'lucide-vue-next'
import { api, type ProductTypeCode, type StrategistState } from '../api/client'
import { formatYuan } from '../utils/theme'
import SandboxCheckoutModal from '../components/SandboxCheckoutModal.vue'

const state = ref<StrategistState | null>(null)
const loading = ref(true)
const analyzing = ref(false)
const errorMsg = ref('')

const opponentLabel = ref('伴侣 / 心动对象')
const opponentMbti = ref('')
const scenario = ref('')
const copiedKey = ref('')

const checkoutOpen = ref(false)
const checkoutProductType = ref<ProductTypeCode>('AiStrategistPack20')
const checkoutAmountCents = ref(690)
const checkoutTitle = ref('心镜军师 · 20 次永久锦囊包')

const mbtiList = ['INTJ', 'INTP', 'ENTJ', 'ENTP', 'INFJ', 'INFP', 'ENFJ', 'ENFP', 'ISTJ', 'ISFJ', 'ESTJ', 'ESFJ', 'ISTP', 'ISFP', 'ESTP', 'ESFP']

const quickScenarios = [
  '对方刚才发了一句「算了，随你便吧，我先睡了」，我该怎么回不冷战？',
  '暧昧期对方已读两小时没回消息，我想自然接话不显得太粘人',
  '领导周五下班前突然在群里甩来一个周末急活，怎么高情商守住边界？'
]

async function loadState() {
  loading.value = true
  try {
    state.value = await api.getStrategistState()
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载军师工作台失败'
  } finally {
    loading.value = false
  }
}

onMounted(loadState)

function pickFriend(f: { label: string; mbti: string; relationTag: string }) {
  opponentLabel.value = `${f.label}（${f.relationTag}）`
  opponentMbti.value = f.mbti
}

async function handleAnalyze(preset?: string) {
  if (analyzing.value) return
  const text = (preset ?? scenario.value).trim()
  if (!text) return
  analyzing.value = true
  errorMsg.value = ''
  try {
    const res = await api.analyzeChatScenario({
      scenario: text,
      opponentLabel: opponentLabel.value.trim() || undefined,
      opponentMbti: opponentMbti.value.trim() || undefined
    })
    if (state.value) {
      state.value.history.unshift(res.item)
      state.value.quotaRemaining = res.quotaRemaining
    }
    if (!preset) scenario.value = ''
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '推演失败，请稍后重试'
  } finally {
    analyzing.value = false
  }
}

async function copyReply(key: string, text: string) {
  await navigator.clipboard.writeText(text)
  copiedKey.value = key
  setTimeout(() => (copiedKey.value = ''), 2000)
}

function openBuy(mode: 'pack20' | 'pass30') {
  if (!state.value) return
  if (mode === 'pass30') {
    checkoutProductType.value = 'AllAccessPass30Days'
    checkoutAmountCents.value = state.value.passPriceCents || 2490
    checkoutTitle.value = '30 天心镜全享通票（含 60 次军师+双卷+3合盘券）'
  } else {
    checkoutProductType.value = 'AiStrategistPack20'
    checkoutAmountCents.value = state.value.packPriceCents || 690
    checkoutTitle.value = '心镜军师 · 20 次永久锦囊包'
  }
  checkoutOpen.value = true
}
</script>

<template>
  <div class="mx-auto max-w-3xl px-4 py-6 sm:py-10">
    <!-- 顶部名片与额度栏 -->
    <section class="mist-hero rounded-3xl p-6 sm:p-8">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <span class="seal-badge rounded-full px-3 py-1 text-[11px] font-semibold">
            <MessageCircleHeart class="h-3.5 w-3.5 text-[#B23A43]" />
            <span>AI 潜台词翻译 & 高情商回话器</span>
          </span>
          <h1 class="font-serif-cn mt-3 text-2xl font-bold tracking-wide text-[#26231E] sm:text-3xl">
            心镜军师 · 对话破局参谋
          </h1>
          <p v-if="state" class="mt-1.5 text-xs text-[#59524A]">
            当前挂载我方画像：<strong class="text-[#2D6659]">{{ state.myProfileSummary }}</strong>
          </p>
        </div>

        <div v-if="state" class="rounded-2xl border border-[#DFD6C7] bg-[#FFFDF9] px-4 py-3 text-right shadow-2xs">
          <div class="text-[11px] text-[#7A7166]">可用军师次数</div>
          <div class="font-serif-cn text-2xl font-bold text-[#B23A43]">{{ state.quotaRemaining }} <span class="text-xs font-normal text-[#7A7166]">次</span></div>
          <div v-if="state.hasActivePass" class="text-[10px] font-semibold text-[#2D6659]">30天全享通票生效中</div>
        </div>
      </div>

      <!-- 快捷买额度入口 -->
      <div v-if="state" class="mt-4 flex flex-wrap gap-2">
        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl border border-[#DFC9A3] bg-[#FFFDF9] px-3.5 py-2 text-xs font-semibold text-[#7A5B21] hover:bg-[#FAF5EB]"
          @click="openBuy('pack20')"
        >
          <Zap class="h-3.5 w-3.5 text-[#B68D40]" />
          <span>加购 20 次锦囊包 {{ formatYuan(state.packPriceCents) }}</span>
        </button>
        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl bg-[#26231E] px-3.5 py-2 text-xs font-semibold text-[#F7E7CE] hover:bg-[#3A352E]"
          @click="openBuy('pass30')"
        >
          <Crown class="h-3.5 w-3.5 text-[#D4AF37]" />
          <span>30天全享通票 {{ formatYuan(state.passPriceCents) }}（含60次+双卷）</span>
        </button>
      </div>
    </section>

    <div v-if="loading" class="mt-6 h-56 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <template v-else-if="state">
      <!-- 场景输入工作台 -->
      <section class="paper-card mt-6 rounded-3xl p-6">
        <div v-if="state.friends.length > 0" class="mb-4">
          <div class="text-xs font-medium text-[#7A7166]">从你的星图好友一键带入对象画像：</div>
          <div class="mt-2 flex flex-wrap gap-2">
            <button
              v-for="f in state.friends"
              :key="f.inviteCode"
              type="button"
              class="rounded-full border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-1 text-xs font-medium text-[#3D3730] hover:border-[#B23A43] hover:text-[#B23A43]"
              @click="pickFriend(f)"
            >
              {{ f.label }} · {{ f.mbti }}
            </button>
          </div>
        </div>

        <div class="grid gap-3 sm:grid-cols-2">
          <div>
            <label class="block text-xs font-medium text-[#59524A]">对方身份 / 称呼</label>
            <input
              v-model="opponentLabel"
              type="text"
              maxlength="24"
              placeholder="如：伴侣、暧昧对象、直属领导"
              class="mt-1 w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs outline-none focus:border-[#B23A43]"
            />
          </div>
          <div>
            <label class="block text-xs font-medium text-[#59524A]">对方 MBTI（选填，填了更准）</label>
            <select
              v-model="opponentMbti"
              class="mt-1 w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs outline-none focus:border-[#B23A43]"
            >
              <option value="">不确定 / 暂不指定</option>
              <option v-for="m in mbtiList" :key="m" :value="m">{{ m }}</option>
            </select>
          </div>
        </div>

        <div class="mt-4">
          <label class="block text-xs font-medium text-[#59524A]">粘贴微信聊天原话或描述僵局场景（每次消耗 1 次额度）</label>
          <textarea
            v-model="scenario"
            rows="3"
            maxlength="500"
            placeholder="例如：对方说「我觉得你最近好像不太开心，但我也没法一直猜你在想什么」，我该如何回？"
            class="mt-1.5 w-full rounded-2xl border border-[#DFD6C7] bg-[#FAF7F2] p-3.5 text-sm outline-none focus:border-[#B23A43]"
          />
          <div class="mt-2 flex flex-wrap gap-1.5">
            <button
              v-for="(qs, i) in quickScenarios"
              :key="i"
              type="button"
              class="rounded-full border border-[#E7DFD2] bg-[#FFFDF9] px-2.5 py-1 text-[11px] text-[#6E665C] hover:border-[#B23A43] hover:text-[#B23A43]"
              @click="scenario = qs"
            >
              示例 {{ i + 1 }}：{{ qs.slice(0, 18) }}...
            </button>
          </div>
        </div>

        <p v-if="errorMsg" class="mt-2 text-xs text-[#B23A43]">{{ errorMsg }}</p>

        <button
          type="button"
          :disabled="analyzing || !scenario.trim()"
          class="mt-4 flex w-full items-center justify-center gap-2 rounded-2xl bg-[#B23A43] py-3.5 text-sm font-semibold text-white shadow-sm hover:bg-[#992F37] disabled:opacity-50"
          @click="handleAnalyze()"
        >
          <Send class="h-4 w-4" />
          <span>{{ analyzing ? '军师正在拆解潜台词与生成三套话术...' : '拆解潜台词 & 生成 3 种风格回复' }}</span>
        </button>
      </section>

      <!-- 历史推演结果流 -->
      <section v-if="state.history.length > 0" class="mt-6 space-y-4">
        <h2 class="font-serif-cn text-base font-bold text-[#26231E]">军师锦囊推演记录</h2>

        <article
          v-for="item in state.history"
          :key="item.id"
          class="paper-card rounded-3xl p-6"
        >
          <div class="flex flex-wrap items-center justify-between gap-2 border-b border-[#EFE8DC] pb-2.5 text-xs">
            <span class="font-semibold text-[#26231E]">
              对象：{{ item.opponentLabel || '沟通对象' }}
              <span v-if="item.opponentMbti" class="ml-1 rounded bg-[#FCF3F4] px-1.5 py-0.5 font-mono text-[#B23A43]">{{ item.opponentMbti }}</span>
            </span>
            <span class="text-[#9C9286]">{{ new Date(item.createdAt).toLocaleString() }}</span>
          </div>

          <p class="mt-3 rounded-xl bg-[#FAF7F2] p-3 text-xs text-[#59524A]">原话/场景：{{ item.scenario }}</p>

          <template v-if="item.analysis">
            <div class="mt-3 rounded-2xl border border-[#DFC9A3] bg-[#FAF5EB] p-3.5 text-xs leading-relaxed text-[#7A5B21]">
              <strong class="flex items-center gap-1 text-[#8C6223]">
                <Sparkles class="h-3.5 w-3.5" /> 潜台词心理拆解：
              </strong>
              <p class="mt-1">{{ item.analysis.subtext }}</p>
            </div>

            <div class="mt-3 grid gap-2.5 sm:grid-cols-3">
              <div class="rounded-2xl border border-[#CBE1DA] bg-[#EEF6F3] p-3 text-xs">
                <div class="flex items-center justify-between font-bold text-[#2D6659]">
                  <span>温柔共情版</span>
                  <button type="button" @click="copyReply(`${item.id}_g`, item.analysis.gentleReply)">
                    <Check v-if="copiedKey === `${item.id}_g`" class="h-3.5 w-3.5" />
                    <Copy v-else class="h-3.5 w-3.5" />
                  </button>
                </div>
                <p class="mt-1.5 leading-relaxed text-[#26231E]">{{ item.analysis.gentleReply }}</p>
              </div>

              <div class="rounded-2xl border border-[#CBDCE9] bg-[#E8F0F6] p-3 text-xs">
                <div class="flex items-center justify-between font-bold text-[#2C4E6B]">
                  <span>清醒边界版</span>
                  <button type="button" @click="copyReply(`${item.id}_b`, item.analysis.boundaryReply)">
                    <Check v-if="copiedKey === `${item.id}_b`" class="h-3.5 w-3.5" />
                    <Copy v-else class="h-3.5 w-3.5" />
                  </button>
                </div>
                <p class="mt-1.5 leading-relaxed text-[#26231E]">{{ item.analysis.boundaryReply }}</p>
              </div>

              <div class="rounded-2xl border border-[#E5C6C9] bg-[#FCF3F4] p-3 text-xs">
                <div class="flex items-center justify-between font-bold text-[#A3333C]">
                  <span>松弛拉扯版</span>
                  <button type="button" @click="copyReply(`${item.id}_p`, item.analysis.playfulReply)">
                    <Check v-if="copiedKey === `${item.id}_p`" class="h-3.5 w-3.5" />
                    <Copy v-else class="h-3.5 w-3.5" />
                  </button>
                </div>
                <p class="mt-1.5 leading-relaxed text-[#26231E]">{{ item.analysis.playfulReply }}</p>
              </div>
            </div>

            <p class="mt-2.5 text-[11px] text-[#7A7166]">💡 行动建议：{{ item.analysis.actionTip }}</p>
          </template>
        </article>
      </section>
    </template>

    <SandboxCheckoutModal
      :open="checkoutOpen"
      :product-type="checkoutProductType"
      target-id="ACCOUNT"
      :amount-cents="checkoutAmountCents"
      :title="checkoutTitle"
      @close="checkoutOpen = false"
      @unlocked="loadState"
    />
  </div>
</template>
