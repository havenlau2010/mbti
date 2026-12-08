<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import {
  KeyRound,
  CheckCircle2,
  Lock,
  Users,
  ScrollText,
  Sparkles,
  Crown,
  HeartHandshake,
  ShieldCheck,
  BellRing,
  Share2
} from 'lucide-vue-next'
import { api, setVisitorToken, type MyRecordsResponse, type ProductTypeCode } from '../api/client'
import { formatYuan, getGroupTheme } from '../utils/theme'
import DailyCardWidget from '../components/DailyCardWidget.vue'
import ConstellationPosterModal from '../components/ConstellationPosterModal.vue'

const router = useRouter()
const records = ref<MyRecordsResponse | null>(null)
const loading = ref(true)

const KNOWN_FRIENDS_KEY = 'mindprism_known_friends_count'
const newFriendsDelta = ref(0)

// 心镜通行令
const passkeyAccount = ref('')
const passkeyPin = ref('')
const passkeyLoading = ref(false)
const passkeyMsg = ref('')
const passkeyErr = ref('')

// 订单找回
const orderNoInput = ref('')
const pinInput = ref('')
const recovering = ref(false)
const recoverMsg = ref('')
const recoverError = ref('')

// 16型星图海报
const constellationPosterOpen = ref(false)
const all16Types = [
  'INTJ', 'INTP', 'ENTJ', 'ENTP',
  'INFJ', 'INFP', 'ENFJ', 'ENFP',
  'ISTJ', 'ISFJ', 'ESTJ', 'ESFJ',
  'ISTP', 'ISFP', 'ESTP', 'ESFP'
]

const relationTagOptions = ['伴侣/心动', '挚友/闺蜜', '职场/搭子', '家人']

const litMap = computed(() => {
  const m = new Map<string, number>()
  for (const item of records.value?.constellation?.litTypes || []) {
    m.set(item.typeCode.toUpperCase(), item.count)
  }
  return m
})

const primaryShareCode = computed(() => records.value?.assessments[0]?.shareCode || '')
const ownerLabel = computed(() => records.value?.assessments[0]?.nickname || '我')

async function loadRecords() {
  loading.value = true
  try {
    const res = await api.getMyRecords()
    records.value = res
    const completedCount = res.constellation?.completedFriendsCount || 0
    const prevRaw = localStorage.getItem(KNOWN_FRIENDS_KEY)
    if (prevRaw !== null) {
      const prev = Number(prevRaw)
      if (!Number.isNaN(prev) && completedCount > prev) {
        newFriendsDelta.value = completedCount - prev
      }
    }
    localStorage.setItem(KNOWN_FRIENDS_KEY, String(completedCount))
  } finally {
    loading.value = false
  }
}

onMounted(loadRecords)

async function handlePasskeyAction(mode: 'bind' | 'login') {
  passkeyMsg.value = ''
  passkeyErr.value = ''
  if (!passkeyAccount.value.trim() || passkeyPin.value.trim().length !== 6) {
    passkeyErr.value = '请输入 3–32 位账号与 6 位数字口令'
    return
  }
  passkeyLoading.value = true
  try {
    const res = mode === 'bind'
      ? await api.bindPasskey(passkeyAccount.value.trim(), passkeyPin.value.trim())
      : await api.loginPasskey(passkeyAccount.value.trim(), passkeyPin.value.trim())

    setVisitorToken(res.primaryVisitorToken)
    passkeyMsg.value = res.message
    passkeyPin.value = ''
    await loadRecords()
  } catch (err) {
    passkeyErr.value = err instanceof Error ? err.message : '操作失败'
  } finally {
    passkeyLoading.value = false
  }
}

async function handleTagChange(inviteCode: string, tag: string) {
  try {
    await api.updateRelationTag(inviteCode, tag || null)
    const target = records.value?.compatibilities.find((c) => c.inviteCode === inviteCode)
    if (target) target.relationTag = tag || null
  } catch {
    // ignore
  }
}

async function handleRecover() {
  recoverMsg.value = ''
  recoverError.value = ''
  if (!orderNoInput.value.trim() || !pinInput.value.trim()) {
    recoverError.value = '请填写完整订单号与 6 位找回口令'
    return
  }
  recovering.value = true
  try {
    const res = await api.recoverOrder(orderNoInput.value.trim(), pinInput.value.trim())
    recoverMsg.value = res.message
    await loadRecords()
  } catch (err) {
    recoverError.value = err instanceof Error ? err.message : '找回失败'
  } finally {
    recovering.value = false
  }
}

function productLabel(pt: ProductTypeCode) {
  if (pt === 'AllAccessPass30Days') return '30天全享通票'
  if (pt === 'AiStrategistPack20') return '军师20次锦囊包'
  if (pt === 'AttachmentDeepReport') return '亲密依恋交叉卷'
  if (pt === 'PersonalPlusCoupleBundle') return '个人+2次合盘组合包'
  if (pt === 'PersonalDeepReport') return '个人深度长卷'
  return '双人合盘锦囊'
}
</script>

<template>
  <div class="mx-auto max-w-3xl space-y-6 px-4 py-6 sm:py-10">
    <!-- 新好友入座星图提醒横幅 -->
    <div
      v-if="newFriendsDelta > 0"
      class="flex items-center justify-between gap-3 rounded-2xl border border-[#E5C6C9] bg-[#FCF3F4] px-4 py-3 text-xs font-medium text-[#9E333C]"
    >
      <div class="flex items-center gap-2">
        <BellRing class="h-4 w-4 shrink-0 text-[#B23A43]" />
        <span>你离开期间，新增 <strong>{{ newFriendsDelta }}</strong> 位好友扫码入座了你的灵魂星图！</span>
      </div>
      <button type="button" class="text-[11px] underline" @click="newFriendsDelta = 0">知道了</button>
    </div>

    <div v-if="loading" class="h-48 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <template v-else-if="records">
      <!-- 我的权益状态栏 -->
      <section v-if="records.entitlements" class="grid gap-3 sm:grid-cols-3">
        <div class="gold-card rounded-2xl p-4">
          <div class="flex items-center gap-1.5 text-xs font-semibold text-[#8C6223]">
            <Crown class="h-4 w-4 text-[#B68D40]" />
            <span>全享通票状态</span>
          </div>
          <div class="font-serif-cn mt-1 text-base font-bold text-[#26231E]">
            {{ records.entitlements.hasActivePass ? '30天通票生效中' : '按需单点解锁' }}
          </div>
          <div v-if="records.entitlements.passExpiresAt" class="text-[10px] text-[#7A5B21]">
            有效期至 {{ new Date(records.entitlements.passExpiresAt).toLocaleDateString() }}
          </div>
        </div>

        <div class="paper-card rounded-2xl p-4">
          <div class="text-xs text-[#7A7166]">剩余免费合盘券</div>
          <div class="font-serif-cn mt-1 text-xl font-bold text-[#B23A43]">
            {{ records.entitlements.remainingCoupleVouchers }} <span class="text-xs font-normal text-[#7A7166]">张</span>
          </div>
        </div>

        <div
          class="paper-card cursor-pointer rounded-2xl p-4 transition hover:border-[#B23A43]/40"
          @click="router.push('/strategist')"
        >
          <div class="text-xs text-[#7A7166]">心镜军师可用次数</div>
          <div class="font-serif-cn mt-1 text-xl font-bold text-[#2D6659]">
            {{ records.entitlements.strategistRemaining }} <span class="text-xs font-normal text-[#7A7166]">次 → 去使用</span>
          </div>
        </div>
      </section>

      <!-- 东方每日心镜签 -->
      <DailyCardWidget v-if="records.dailyCard" :card="records.dailyCard" />

      <!-- 心镜通行令：跨端同步资产 -->
      <section class="paper-card rounded-3xl p-6">
        <div class="flex flex-wrap items-center justify-between gap-2">
          <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold text-[#26231E]">
            <ShieldCheck class="h-4 w-4 text-[#3B7A6B]" />
            <span>心镜通行令 · 跨设备同步星图与权益</span>
          </h2>
          <span
            v-if="records.entitlements?.boundAccountKey"
            class="rounded-full bg-[#EEF6F3] px-3 py-0.5 text-[11px] font-semibold text-[#2D6659]"
          >
            已绑定：{{ records.entitlements.boundAccountKey }}
          </span>
        </div>
        <p class="mt-1 text-xs text-[#6E665C]">
          零短信费，自设「手机号/自定义账号 + 6位数字口令」即可永久留存本设备全部测评、星图与通票，换手机随时同步。
        </p>

        <div class="mt-3.5 grid gap-2.5 sm:grid-cols-4">
          <input
            v-model="passkeyAccount"
            type="text"
            maxlength="32"
            placeholder="手机号或自定义账号"
            class="rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs outline-none focus:border-[#3B7A6B] sm:col-span-2"
          />
          <input
            v-model="passkeyPin"
            type="password"
            maxlength="6"
            placeholder="6位数字口令"
            class="rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs font-mono outline-none focus:border-[#3B7A6B]"
          />
          <div class="flex gap-1.5">
            <button
              type="button"
              :disabled="passkeyLoading"
              class="flex-1 rounded-xl bg-[#2D6659] px-2.5 py-2 text-xs font-semibold text-white hover:bg-[#235247] disabled:opacity-50"
              @click="handlePasskeyAction('bind')"
            >
              绑定
            </button>
            <button
              type="button"
              :disabled="passkeyLoading"
              class="flex-1 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-2.5 py-2 text-xs font-semibold text-[#26231E] hover:bg-[#F5EFE6] disabled:opacity-50"
              @click="handlePasskeyAction('login')"
            >
              登录
            </button>
          </div>
        </div>
        <p v-if="passkeyMsg" class="mt-2 text-xs font-semibold text-[#2D6659]">{{ passkeyMsg }}</p>
        <p v-if="passkeyErr" class="mt-2 text-xs text-[#B23A43]">{{ passkeyErr }}</p>
      </section>

      <!-- 16 型好友收集星图 -->
      <section v-if="records.constellation" class="paper-card rounded-3xl p-6">
        <div class="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold text-[#26231E]">
              <Sparkles class="h-4 w-4 text-[#B68D40]" />
              <span>十六型好友收集星图（已点亮 {{ records.constellation.litCount }} / 16）</span>
            </h2>
            <p class="mt-0.5 text-xs text-[#7A7166]">
              {{
                records.constellation.missingRecommended.length > 0
                  ? `朋友圈还缺 ${records.constellation.missingRecommended.join(' · ')}，发张寻人星图试试？`
                  : '恭喜集齐十六型全图鉴！'
              }}
            </p>
          </div>
          <button
            v-if="primaryShareCode"
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl bg-[#26231E] px-3.5 py-2 text-xs font-semibold text-[#F7E7CE] hover:bg-[#3A352E]"
            @click="constellationPosterOpen = true"
          >
            <Share2 class="h-3.5 w-3.5" />
            <span>生成寻人收集海报</span>
          </button>
        </div>

        <div class="mt-4 grid grid-cols-4 gap-2 sm:grid-cols-8">
          <div
            v-for="t in all16Types"
            :key="t"
            class="flex flex-col items-center justify-center rounded-xl border py-2 text-center transition"
            :class="litMap.has(t) ? 'border-[#3B7A6B] bg-[#EEF6F3] text-[#235347]' : 'border-dashed border-[#DFD6C7] bg-[#FAF7F2] text-[#ACA397]'"
          >
            <span class="font-mono text-xs font-bold">{{ t }}</span>
            <span class="text-[10px]">{{ litMap.has(t) ? `×${litMap.get(t)}` : '未入座' }}</span>
          </div>
        </div>
      </section>

      <!-- 我的个人 MBTI 测评 -->
      <section class="paper-card rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <ScrollText class="h-4 w-4 text-[#3B7A6B]" />
          <span>我的 MBTI 人格卷宗（{{ records.assessments.length }}）</span>
        </h2>

        <div v-if="records.assessments.length === 0" class="mt-4 text-xs text-[#9C9286]">
          尚无卷宗留存，不妨回首页展卷一测。
        </div>

        <div v-else class="mt-4 space-y-3">
          <div
            v-for="item in records.assessments"
            :key="item.shareCode"
            class="flex cursor-pointer items-center justify-between rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4 transition hover:border-[#CBBBA2] hover:bg-[#FFFDF9]"
            @click="router.push(`/result/${item.shareCode}`)"
          >
            <div class="flex items-center gap-3">
              <span class="rounded-lg px-2.5 py-1 text-xs font-bold" :class="getGroupTheme(item.group).badgeBg">
                {{ item.fullTypeCode }}
              </span>
              <div>
                <div class="font-serif-cn text-sm font-bold text-[#26231E]">
                  {{ item.title }}
                  <span v-if="item.nickname" class="font-sans text-xs font-normal text-[#7A7166]">· {{ item.nickname }}</span>
                </div>
                <div class="flex flex-wrap items-center gap-1.5 text-[11px] text-[#9C9286]">
                  <span>短码 {{ item.shareCode }}</span>
                  <span
                    v-if="item.tierBadge"
                    class="rounded-full border border-[#DFC9A3] bg-[#FBF6EC] px-2 py-0.2 text-[10px] font-semibold text-[#8C6223]"
                  >
                    {{ item.tierBadge }}{{ item.integrationIndex ? ` · ${item.integrationIndex}分` : '' }}
                  </span>
                </div>
              </div>
            </div>

            <span
              class="inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-[11px] font-semibold"
              :class="item.isUnlocked ? 'bg-[#E7F2EE] text-[#2D6659]' : 'bg-[#EDE6DA] text-[#6E665C]'"
            >
              <CheckCircle2 v-if="item.isUnlocked" class="h-3 w-3" />
              <Lock v-else class="h-3 w-3" />
              {{ item.isUnlocked ? '已启封' : '基础版' }}
            </span>
          </div>
        </div>
      </section>

      <!-- 我的亲密依恋记录 -->
      <section class="paper-card rounded-3xl p-6">
        <div class="flex items-center justify-between">
          <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold text-[#26231E]">
            <HeartHandshake class="h-4 w-4 text-[#B23A43]" />
            <span>我的亲密依恋与爱语档案（{{ records.attachmentSessions?.length || 0 }}）</span>
          </h2>
          <button
            type="button"
            class="text-xs font-semibold text-[#B23A43] hover:underline"
            @click="router.push('/attachment/quiz')"
          >
            去测一卷 →
          </button>
        </div>

        <div v-if="!records.attachmentSessions || records.attachmentSessions.length === 0" class="mt-4 text-xs text-[#9C9286]">
          暂未做过《亲密依恋 × 爱的五种语言》24 问测试。
        </div>

        <div v-else class="mt-4 space-y-3">
          <div
            v-for="att in records.attachmentSessions"
            :key="att.shareCode"
            class="flex cursor-pointer items-center justify-between rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4 transition hover:bg-[#FFFDF9]"
            @click="router.push(`/attachment/result/${att.shareCode}`)"
          >
            <div>
              <div class="font-serif-cn text-sm font-bold text-[#26231E]">
                {{ att.styleName }} · 主爱语「{{ att.primaryLoveLanguage }}」
              </div>
              <div class="text-[11px] text-[#7A7166]">
                焦虑 {{ att.anxietyScore }}% · 回避 {{ att.avoidanceScore }}% · 短码 {{ att.shareCode }}
              </div>
            </div>
            <span
              class="inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-[11px] font-semibold"
              :class="att.isUnlocked ? 'bg-[#E7F2EE] text-[#2D6659]' : 'bg-[#EDE6DA] text-[#6E665C]'"
            >
              {{ att.isUnlocked ? '已启封' : '基础版' }}
            </span>
          </div>
        </div>
      </section>

      <!-- 我的双人合盘（含关系标签切换） -->
      <section class="paper-card rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <Users class="h-4 w-4 text-[#C04851]" />
          <span>我的良缘合盘档案（{{ records.compatibilities.length }}）</span>
        </h2>

        <div v-if="records.compatibilities.length === 0" class="mt-4 text-xs text-[#9C9286]">
          暂无双人合盘记录，可在结果页邀好友共测。
        </div>

        <div v-else class="mt-4 space-y-3">
          <div
            v-for="c in records.compatibilities"
            :key="c.inviteCode"
            class="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4 transition hover:border-[#CBBBA2] hover:bg-[#FFFDF9]"
          >
            <div class="min-w-0 flex-1 cursor-pointer" @click="router.push(`/compatibility/${c.inviteCode}`)">
              <div class="font-serif-cn text-sm font-bold text-[#26231E]">
                {{ c.initiatorLabel }} × {{ c.partnerLabel || '虚席以待' }}
              </div>
              <div class="mt-0.5 text-[11px] text-[#7A7166]">
                合盘码 {{ c.inviteCode }} · {{ c.isCompleted ? `契合 ${c.overallScore}% · ${c.relationArchetype}` : '待好友应邀' }}
              </div>
            </div>

            <div class="flex items-center gap-2">
              <select
                :value="c.relationTag || ''"
                class="rounded-lg border border-[#DFD6C7] bg-[#FFFDF9] px-2 py-1 text-[11px] text-[#4A433B] outline-none"
                @change="handleTagChange(c.inviteCode, ($event.target as HTMLSelectElement).value)"
              >
                <option value="">标注关系</option>
                <option v-for="t in relationTagOptions" :key="t" :value="t">{{ t }}</option>
              </select>
              <span
                class="cursor-pointer rounded-full px-2.5 py-1 text-[11px] font-semibold"
                :class="c.isUnlocked ? 'bg-[#FCF3F4] text-[#B23A43]' : 'bg-[#EDE6DA] text-[#6E665C]'"
                @click="router.push(`/compatibility/${c.inviteCode}`)"
              >
                {{ c.isUnlocked ? '已启封' : c.isCompleted ? '待启封' : '待配对' }}
              </span>
            </div>
          </div>
        </div>
      </section>

      <!-- 跨设备订单找回 + 订单信物凭证 -->
      <section class="gold-card rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <KeyRound class="h-4 w-4 text-[#8C6223]" />
          <span>凭订单号 + 口令 · 找回单份报告</span>
        </h2>
        <div class="mt-3 grid gap-3 sm:grid-cols-3">
          <input
            v-model="orderNoInput"
            type="text"
            placeholder="订单号 (如 MP2026...)"
            class="rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-2 text-xs font-mono outline-none"
          />
          <input
            v-model="pinInput"
            type="text"
            maxlength="6"
            placeholder="6 位找回口令"
            class="rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-2 text-xs font-mono outline-none"
          />
          <button
            type="button"
            :disabled="recovering"
            class="rounded-xl bg-[#26231E] px-4 py-2 text-xs font-semibold text-[#FFFDF9] disabled:opacity-60"
            @click="handleRecover"
          >
            {{ recovering ? '核验中...' : '寻回卷宗' }}
          </button>
        </div>
        <p v-if="recoverMsg" class="mt-2 text-xs font-semibold text-[#2D6659]">{{ recoverMsg }}</p>
        <p v-if="recoverError" class="mt-2 text-xs text-[#B23A43]">{{ recoverError }}</p>
      </section>

      <section v-if="records.orders.length > 0" class="paper-card rounded-3xl p-6">
        <h2 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">我的订单与信物口令</h2>
        <div class="mt-4 space-y-2.5 text-xs">
          <div
            v-for="o in records.orders"
            :key="o.orderNo"
            class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#EAE2D6] bg-[#FAF7F2] p-3.5"
          >
            <div>
              <div class="font-semibold text-[#26231E]">
                {{ productLabel(o.productType) }} · 编号 {{ o.targetId }}
              </div>
              <div class="font-mono text-[11px] text-[#7A7166]">
                订单号 {{ o.orderNo }} · 口令 <strong class="text-[#B23A43]">{{ o.recoveryPin }}</strong>
              </div>
            </div>
            <div class="text-right">
              <div class="font-bold text-[#26231E]">{{ formatYuan(o.amountCents) }}</div>
              <div :class="o.status === 'Paid' ? 'text-[#2D6659]' : 'text-[#8C6223]'">
                {{ o.status === 'Paid' ? '已启封' : '待支付' }}
              </div>
            </div>
          </div>
        </div>
      </section>
    </template>

    <ConstellationPosterModal
      v-if="records?.constellation"
      :open="constellationPosterOpen"
      :primary-share-code="primaryShareCode"
      :owner-label="ownerLabel"
      :lit-types="records.constellation.litTypes"
      :missing-recommended="records.constellation.missingRecommended"
      @close="constellationPosterOpen = false"
    />
  </div>
</template>
