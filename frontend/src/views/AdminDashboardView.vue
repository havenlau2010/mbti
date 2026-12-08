<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import {
  BarChart3,
  Lock,
  RefreshCw,
  LogOut,
  Users,
  DollarSign,
  Activity,
  TrendingUp,
  KeyRound,
  LifeBuoy,
  Copy,
  CheckCircle2
} from 'lucide-vue-next'
import {
  api,
  type AdminOverview,
  type ProductTypeCode,
  type RedeemCodeDto,
  type SupportTicketDto
} from '../api/client'
import { formatYuan } from '../utils/theme'

const ADMIN_KEY_STORAGE = 'mindprism_admin_key'

const adminKey = ref(sessionStorage.getItem(ADMIN_KEY_STORAGE) || '')
const keyInput = ref('')
const overview = ref<AdminOverview | null>(null)
const loading = ref(false)
const errorMsg = ref('')

const activeTab = ref<'overview' | 'codes' | 'tickets'>('overview')

const redeemCodes = ref<RedeemCodeDto[]>([])
const genProductType = ref<ProductTypeCode>('PersonalDeepReport')
const genCount = ref(10)
const genBatchNote = ref('')
const generating = ref(false)
const latestGeneratedCodes = ref<string[]>([])
const copiedLatest = ref(false)

const tickets = ref<SupportTicketDto[]>([])
const noteInputs = ref<Record<string, string>>({})
const resolvingId = ref<string | null>(null)

const openTicketCount = computed(() => tickets.value.filter((t) => t.status !== 'Resolved').length)
const funnelMax = computed(() => {
  const list = overview.value?.funnelStats || []
  return Math.max(1, ...list.map((x) => x.uniqueVisitors))
})

async function fetchAll(key: string) {
  loading.value = true
  errorMsg.value = ''
  try {
    const [ov, codes, tks] = await Promise.all([
      api.getAdminOverview(key),
      api.getAdminRedeemCodes(key),
      api.getAdminTickets(key)
    ])
    overview.value = ov
    redeemCodes.value = codes
    tickets.value = tks
    adminKey.value = key
    sessionStorage.setItem(ADMIN_KEY_STORAGE, key)
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '认证失败'
    overview.value = null
  } finally {
    loading.value = false
  }
}

onMounted(() => {
  if (adminKey.value) {
    fetchAll(adminKey.value)
  }
})

function handleLogin() {
  const k = keyInput.value.trim()
  if (!k) {
    errorMsg.value = '请输入管理密钥'
    return
  }
  fetchAll(k)
}

function handleLogout() {
  sessionStorage.removeItem(ADMIN_KEY_STORAGE)
  adminKey.value = ''
  overview.value = null
  keyInput.value = ''
}

function productLabel(pt: ProductTypeCode) {
  if (pt === 'AllAccessPass30Days') return '30天全享通票'
  if (pt === 'AiStrategistPack20') return '军师20次锦囊包'
  if (pt === 'AttachmentDeepReport') return '亲密依恋交叉卷'
  if (pt === 'PersonalPlusCoupleBundle') return '个人+2次合盘组合包'
  if (pt === 'PersonalDeepReport') return '个人深度长卷'
  return '双人合盘锦囊'
}

async function handleGenerateCodes() {
  if (!adminKey.value || generating.value) return
  generating.value = true
  copiedLatest.value = false
  try {
    const res = await api.generateAdminRedeemCodes(adminKey.value, {
      productType: genProductType.value,
      count: genCount.value,
      batchNote: genBatchNote.value.trim() || undefined
    })
    latestGeneratedCodes.value = res.codes
    redeemCodes.value = await api.getAdminRedeemCodes(adminKey.value)
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '生成卡密失败'
  } finally {
    generating.value = false
  }
}

async function copyLatestCodes() {
  if (latestGeneratedCodes.value.length === 0) return
  await navigator.clipboard.writeText(latestGeneratedCodes.value.join('\n'))
  copiedLatest.value = true
}

async function handleResolveTicket(id: string) {
  if (!adminKey.value || resolvingId.value) return
  resolvingId.value = id
  try {
    await api.resolveAdminTicket(adminKey.value, id, noteInputs.value[id])
    tickets.value = await api.getAdminTickets(adminKey.value)
  } finally {
    resolvingId.value = null
  }
}
</script>

<template>
  <div class="mx-auto max-w-5xl px-4 py-6 sm:py-10">
    <!-- 未登录状态（不暴露任何默认密钥） -->
    <section v-if="!overview && !loading" class="paper-card mx-auto max-w-md rounded-3xl p-6 sm:p-8">
      <div class="flex h-12 w-12 items-center justify-center rounded-2xl bg-[#26231E] text-[#F7E7CE]">
        <Lock class="h-5 w-5" />
      </div>
      <h1 class="font-serif-cn mt-4 text-xl font-bold tracking-wide text-[#26231E]">心镜 · 运营转化看板</h1>
      <p class="mt-1.5 text-xs leading-relaxed text-[#6E665C]">
        请输入服务器环境变量配置的 <code class="rounded border border-[#E4DBCD] bg-[#FAF7F2] px-1.5 py-0.5 font-mono text-[#4A433B]">Admin:AccessKey</code> 管理密钥以访问运营数据、卡密中心与售后工单。
      </p>

      <div class="mt-4 space-y-3">
        <input
          v-model="keyInput"
          type="password"
          placeholder="请输入管理密钥"
          class="w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3.5 py-2.5 text-sm text-[#26231E] outline-none focus:border-[#3B7A6B] focus:bg-[#FFFDF9]"
          @keyup.enter="handleLogin"
        />
        <p v-if="errorMsg" class="text-xs text-[#B23A43]">{{ errorMsg }}</p>
        <button
          type="button"
          class="w-full rounded-xl bg-[#26231E] py-3 text-sm font-semibold text-[#FFFDF9] hover:bg-[#3A352E]"
          @click="handleLogin"
        >
          进入运营工作台
        </button>
      </div>
    </section>

    <div v-else-if="loading && !overview" class="h-64 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <!-- 已登录工作台 -->
    <template v-else-if="overview">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="font-serif-cn flex items-center gap-2 text-xl font-bold tracking-wide text-[#26231E]">
            <BarChart3 class="h-5 w-5 text-[#3B7A6B]" />
            <span>心镜 · 商业化运营工作台</span>
          </h1>
          <p class="text-xs text-[#8C8378]">五步转化漏斗 · 渠道 ROI · 卡密发卡 · 防客诉工单</p>
        </div>

        <div class="flex items-center gap-2">
          <button
            type="button"
            :disabled="loading"
            class="inline-flex items-center gap-1.5 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-3.5 py-2 text-xs font-semibold text-[#4A433B] hover:bg-[#F5EFE6]"
            @click="fetchAll(adminKey)"
          >
            <RefreshCw class="h-3.5 w-3.5" :class="{ 'animate-spin': loading }" />
            <span>刷新数据</span>
          </button>
          <button
            type="button"
            class="inline-flex items-center gap-1.5 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-3.5 py-2 text-xs font-semibold text-[#6E665C] hover:text-[#B23A43]"
            @click="handleLogout"
          >
            <LogOut class="h-3.5 w-3.5" />
            <span>退出</span>
          </button>
        </div>
      </div>

      <!-- 顶部三栏 Tab -->
      <div class="mt-5 flex flex-wrap gap-2">
        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl px-4 py-2 text-xs font-semibold transition"
          :class="activeTab === 'overview' ? 'bg-[#26231E] text-[#FFFDF9]' : 'border border-[#DFD6C7] bg-[#FFFDF9] text-[#59524A] hover:bg-[#F5EFE6]'"
          @click="activeTab = 'overview'"
        >
          <BarChart3 class="h-3.5 w-3.5" />
          <span>大盘与渠道漏斗</span>
        </button>
        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl px-4 py-2 text-xs font-semibold transition"
          :class="activeTab === 'codes' ? 'bg-[#26231E] text-[#FFFDF9]' : 'border border-[#DFD6C7] bg-[#FFFDF9] text-[#59524A] hover:bg-[#F5EFE6]'"
          @click="activeTab = 'codes'"
        >
          <KeyRound class="h-3.5 w-3.5" />
          <span>卡密 / 兑换码中心 ({{ redeemCodes.length }})</span>
        </button>
        <button
          type="button"
          class="inline-flex items-center gap-1.5 rounded-xl px-4 py-2 text-xs font-semibold transition"
          :class="activeTab === 'tickets' ? 'bg-[#26231E] text-[#FFFDF9]' : 'border border-[#DFD6C7] bg-[#FFFDF9] text-[#59524A] hover:bg-[#F5EFE6]'"
          @click="activeTab = 'tickets'"
        >
          <LifeBuoy class="h-3.5 w-3.5" />
          <span>售后防客诉工单</span>
          <span
            v-if="openTicketCount > 0"
            class="rounded-full bg-[#B23A43] px-1.5 py-0.5 text-[10px] font-bold text-white"
          >
            {{ openTicketCount }}
          </span>
        </button>
      </div>

      <!-- Tab 1: 大盘与渠道漏斗 -->
      <template v-if="activeTab === 'overview'">
        <section class="mt-5 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          <div class="paper-card rounded-2xl p-5">
            <div class="flex items-center justify-between text-xs text-[#7A7166]">
              <span>累计测评人次</span>
              <Activity class="h-4 w-4 text-[#3B7A6B]" />
            </div>
            <div class="font-serif-cn mt-2 text-2xl font-bold text-[#26231E]">{{ overview.totalAssessments }}</div>
            <div class="mt-1 text-[11px] text-[#2D6659]">今日新增 +{{ overview.todayAssessments }}</div>
          </div>

          <div class="paper-card rounded-2xl p-5">
            <div class="flex items-center justify-between text-xs text-[#7A7166]">
              <span>完成双人合盘</span>
              <Users class="h-4 w-4 text-[#C04851]" />
            </div>
            <div class="font-serif-cn mt-2 text-2xl font-bold text-[#26231E]">{{ overview.completedCompatibilities }}</div>
            <div class="mt-1 text-[11px] text-[#8C8378]">共发起 {{ overview.totalCompatibilities }} 次邀约</div>
          </div>

          <div class="paper-card rounded-2xl p-5">
            <div class="flex items-center justify-between text-xs text-[#7A7166]">
              <span>累计实收营收</span>
              <DollarSign class="h-4 w-4 text-[#B68D40]" />
            </div>
            <div class="font-serif-cn mt-2 text-2xl font-bold text-[#B23A43]">{{ formatYuan(overview.totalRevenueCents) }}</div>
            <div class="mt-1 text-[11px] text-[#8C8378]">已付 {{ overview.paidOrders }} / 总单 {{ overview.totalOrders }}</div>
          </div>

          <div class="paper-card rounded-2xl p-5">
            <div class="flex items-center justify-between text-xs text-[#7A7166]">
              <span>个人报告转化率</span>
              <TrendingUp class="h-4 w-4 text-[#355C7D]" />
            </div>
            <div class="font-serif-cn mt-2 text-2xl font-bold text-[#26231E]">{{ overview.personalConversionRate }}%</div>
            <div class="mt-1 text-[11px] text-[#8C8378]">合盘转化率 {{ overview.compatConversionRate }}%</div>
          </div>
        </section>

        <!-- 五步漏斗 + ?ch= 渠道归因 -->
        <section class="mt-6 grid gap-5 lg:grid-cols-2">
          <div class="paper-card rounded-3xl p-6">
            <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">五步全链路转化漏斗（独立访客）</h2>
            <div class="mt-4 space-y-3">
              <div v-for="step in overview.funnelStats || []" :key="step.eventName" class="text-xs">
                <div class="flex justify-between text-[#4A433B]">
                  <span class="font-medium">{{ step.label }}</span>
                  <span>
                    <strong class="text-[#26231E]">{{ step.uniqueVisitors }}</strong> 人
                    <span class="text-[#9C9286]">({{ step.totalEvents }} 次)</span>
                  </span>
                </div>
                <div class="mt-1 h-2.5 overflow-hidden rounded-full bg-[#EDE6DA]">
                  <div
                    class="h-full rounded-full bg-gradient-to-r from-[#3B7A6B] to-[#B68D40]"
                    :style="{ width: Math.max((step.uniqueVisitors / funnelMax) * 100, step.uniqueVisitors > 0 ? 4 : 0) + '%' }"
                  />
                </div>
              </div>
            </div>
          </div>

          <div class="paper-card rounded-3xl p-6">
            <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">渠道归因榜（URL 参数 ?ch=）</h2>
            <div v-if="!overview.channelStats || overview.channelStats.length === 0" class="mt-4 text-xs text-[#9C9286]">
              暂无渠道归因数据（示例链接：/?ch=xhs_01）
            </div>
            <div v-else class="mt-4 overflow-x-auto">
              <table class="w-full text-left text-xs">
                <thead>
                  <tr class="border-b border-[#EFE8DC] text-[#8C8378]">
                    <th class="pb-2 font-medium">渠道标识</th>
                    <th class="pb-2 font-medium">完测数</th>
                    <th class="pb-2 font-medium">已付单</th>
                    <th class="pb-2 font-medium">实收</th>
                  </tr>
                </thead>
                <tbody class="divide-y divide-[#EFE8DC]">
                  <tr v-for="ch in overview.channelStats" :key="ch.channel">
                    <td class="py-2 font-mono font-semibold text-[#26231E]">{{ ch.channel }}</td>
                    <td class="py-2 text-[#59524A]">{{ ch.assessments }}</td>
                    <td class="py-2 text-[#59524A]">{{ ch.paidOrders }}</td>
                    <td class="py-2 font-bold text-[#B23A43]">{{ formatYuan(ch.revenueCents) }}</td>
                  </tr>
                </tbody>
              </table>
            </div>
          </div>
        </section>

        <!-- 分布与题库统计 -->
        <section class="mt-6 grid gap-5 lg:grid-cols-3">
          <div class="paper-card rounded-3xl p-6 lg:col-span-2">
            <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">十六型人格实测分布</h2>
            <div v-if="overview.typeDistribution.length === 0" class="mt-4 text-xs text-[#9C9286]">暂无测评数据</div>
            <div v-else class="mt-4 space-y-2.5">
              <div v-for="item in overview.typeDistribution" :key="item.typeCode" class="flex items-center gap-3 text-xs">
                <span class="w-12 font-mono font-bold text-[#26231E]">{{ item.typeCode }}</span>
                <div class="h-2.5 flex-1 overflow-hidden rounded-full bg-[#EDE6DA]">
                  <div class="h-full rounded-full bg-[#3B7A6B]" :style="{ width: Math.max(item.percentage, 3) + '%' }" />
                </div>
                <span class="w-20 text-right text-[#7A7166]">{{ item.count }} 次 ({{ item.percentage }}%)</span>
              </div>
            </div>
          </div>

          <div class="paper-card rounded-3xl p-6">
            <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">各卷使用统计</h2>
            <div class="mt-4 space-y-3">
              <div
                v-for="q in overview.questionnaireStats"
                :key="q.code"
                class="rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-3.5"
              >
                <div class="font-serif-cn text-xs font-bold text-[#26231E]">{{ q.title }}</div>
                <div class="mt-1 flex items-center justify-between text-[11px] text-[#7A7166]">
                  <span class="font-mono">{{ q.code }}</span>
                  <span class="font-semibold text-[#2D6659]">{{ q.count }} 次完测</span>
                </div>
              </div>
            </div>
          </div>
        </section>

        <!-- 最近订单流水 -->
        <section class="paper-card mt-6 rounded-3xl p-6">
          <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">最近订单流水（Top 20）</h2>
          <div v-if="overview.recentOrders.length === 0" class="mt-4 text-xs text-[#9C9286]">暂无订单数据</div>
          <div v-else class="mt-4 overflow-x-auto">
            <table class="w-full text-left text-xs">
              <thead>
                <tr class="border-b border-[#EFE8DC] text-[#8C8378]">
                  <th class="pb-2 font-medium">订单编号</th>
                  <th class="pb-2 font-medium">卷宗类型</th>
                  <th class="pb-2 font-medium">目标短码</th>
                  <th class="pb-2 font-medium">金额</th>
                  <th class="pb-2 font-medium">状态</th>
                  <th class="pb-2 font-medium">支付方式</th>
                  <th class="pb-2 font-medium">来源渠道</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-[#EFE8DC]">
                <tr v-for="o in overview.recentOrders" :key="o.orderNo">
                  <td class="py-2.5 font-mono font-semibold text-[#26231E]">{{ o.orderNo }}</td>
                  <td class="py-2.5 text-[#59524A]">{{ productLabel(o.productType) }}</td>
                  <td class="py-2.5 font-mono text-[#59524A]">{{ o.targetId }}</td>
                  <td class="py-2.5 font-bold text-[#26231E]">{{ formatYuan(o.amountCents) }}</td>
                  <td class="py-2.5">
                    <span
                      class="rounded-full px-2 py-0.5 text-[10px] font-semibold"
                      :class="o.status === 'Paid' ? 'bg-[#E7F2EE] text-[#2D6659]' : 'bg-[#EDE6DA] text-[#7A7166]'"
                    >
                      {{ o.status === 'Paid' ? '已启封' : o.status }}
                    </span>
                  </td>
                  <td class="py-2.5 text-[#7A7166]">{{ o.payChannel }}</td>
                  <td class="py-2.5 font-mono text-[#7A7166]">{{ o.channel || 'direct' }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>
      </template>

      <!-- Tab 2: 卡密 / 兑换码中心 -->
      <template v-else-if="activeTab === 'codes'">
        <section class="paper-card mt-5 rounded-3xl p-6">
          <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">批量生成站外发卡 / 活动兑换码</h2>
          <div class="mt-4 grid gap-3 sm:grid-cols-4">
            <select
              v-model="genProductType"
              class="rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none"
            >
              <option value="PersonalDeepReport">个人深度长卷</option>
              <option value="CoupleCompatibilityReport">双人合盘锦囊</option>
              <option value="PersonalPlusCoupleBundle">个人+2次合盘组合包</option>
              <option value="AttachmentDeepReport">亲密依恋交叉卷</option>
              <option value="AiStrategistPack20">军师20次锦囊包</option>
              <option value="AllAccessPass30Days">30天全享通票</option>
            </select>
            <input
              v-model.number="genCount"
              type="number"
              min="1"
              max="100"
              placeholder="生成数量 (1-100)"
              class="rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none"
            />
            <input
              v-model="genBatchNote"
              type="text"
              maxlength="40"
              placeholder="批次备注（如：小红书薯店01）"
              class="rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none"
            />
            <button
              type="button"
              :disabled="generating"
              class="rounded-xl bg-[#26231E] px-4 py-2 text-xs font-semibold text-[#FFFDF9] hover:bg-[#3A352E] disabled:opacity-60"
              @click="handleGenerateCodes"
            >
              {{ generating ? '生成中...' : '一键批量制码' }}
            </button>
          </div>

          <div v-if="latestGeneratedCodes.length > 0" class="mt-4 rounded-2xl border border-[#CBE1DA] bg-[#EEF6F3] p-4">
            <div class="flex items-center justify-between text-xs font-bold text-[#2D6659]">
              <span>本次新生成 {{ latestGeneratedCodes.length }} 个卡密（可直接导入自动发货）</span>
              <button
                type="button"
                class="inline-flex items-center gap-1 rounded-lg bg-[#2D6659] px-3 py-1 text-[11px] text-white"
                @click="copyLatestCodes"
              >
                <Copy class="h-3 w-3" />
                <span>{{ copiedLatest ? '已复制全部' : '一键复制全部' }}</span>
              </button>
            </div>
            <div class="mt-2 max-h-28 overflow-y-auto font-mono text-xs text-[#26231E]">
              {{ latestGeneratedCodes.join(' , ') }}
            </div>
          </div>
        </section>

        <section class="paper-card mt-5 rounded-3xl p-6">
          <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">最近卡密核销记录（Top 100）</h2>
          <div v-if="redeemCodes.length === 0" class="mt-4 text-xs text-[#9C9286]">暂无卡密记录</div>
          <div v-else class="mt-4 overflow-x-auto">
            <table class="w-full text-left text-xs">
              <thead>
                <tr class="border-b border-[#EFE8DC] text-[#8C8378]">
                  <th class="pb-2 font-medium">卡密</th>
                  <th class="pb-2 font-medium">权益类型</th>
                  <th class="pb-2 font-medium">批次备注</th>
                  <th class="pb-2 font-medium">状态</th>
                  <th class="pb-2 font-medium">核销目标</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-[#EFE8DC]">
                <tr v-for="c in redeemCodes" :key="c.id">
                  <td class="py-2 font-mono font-bold text-[#26231E]">{{ c.code }}</td>
                  <td class="py-2 text-[#59524A]">{{ productLabel(c.productType) }}</td>
                  <td class="py-2 text-[#7A7166]">{{ c.batchNote || '-' }}</td>
                  <td class="py-2">
                    <span
                      class="rounded-full px-2 py-0.5 text-[10px] font-semibold"
                      :class="c.isUsed ? 'bg-[#EDE6DA] text-[#7A7166]' : 'bg-[#E7F2EE] text-[#2D6659]'"
                    >
                      {{ c.isUsed ? '已核销' : '待使用' }}
                    </span>
                  </td>
                  <td class="py-2 font-mono text-[#59524A]">{{ c.usedTargetId || '-' }}</td>
                </tr>
              </tbody>
            </table>
          </div>
        </section>
      </template>

      <!-- Tab 3: 售后防客诉工单 -->
      <template v-else>
        <section class="paper-card mt-5 rounded-3xl p-6">
          <h2 class="font-serif-cn text-sm font-bold tracking-wide text-[#26231E]">站内售后工单列表（未处理优先）</h2>
          <div v-if="tickets.length === 0" class="mt-4 text-xs text-[#9C9286]">暂无用户提交的售后工单</div>
          <div v-else class="mt-4 space-y-3">
            <div
              v-for="tk in tickets"
              :key="tk.id"
              class="rounded-2xl border p-4 text-xs"
              :class="tk.status === 'Resolved' ? 'border-[#E7DFD2] bg-[#FAF7F2]/60' : 'border-[#E5C6C9] bg-[#FCF3F4]/60'"
            >
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div class="flex items-center gap-2">
                  <span
                    class="rounded-full px-2 py-0.5 text-[10px] font-bold"
                    :class="tk.status === 'Resolved' ? 'bg-[#E7F2EE] text-[#2D6659]' : 'bg-[#B23A43] text-white'"
                  >
                    {{ tk.status === 'Resolved' ? '已处理' : '待处理' }}
                  </span>
                  <strong class="text-[#26231E]">{{ tk.category }}</strong>
                  <span v-if="tk.orderNo" class="font-mono text-[#6E665C]">单号：{{ tk.orderNo }}</span>
                </div>
                <span class="text-[#7A7166]">联系方式：<strong class="text-[#26231E]">{{ tk.contact }}</strong></span>
              </div>

              <p class="mt-2 whitespace-pre-line leading-relaxed text-[#3D3730]">{{ tk.content }}</p>

              <div v-if="tk.status !== 'Resolved'" class="mt-3 flex gap-2">
                <input
                  v-model="noteInputs[tk.id]"
                  type="text"
                  placeholder="处理备注（如：已加微信重发口令）"
                  class="flex-1 rounded-lg border border-[#DFD6C7] bg-[#FFFDF9] px-3 py-1.5 text-xs outline-none"
                />
                <button
                  type="button"
                  :disabled="resolvingId === tk.id"
                  class="inline-flex items-center gap-1 rounded-lg bg-[#2D6659] px-3 py-1.5 text-xs font-semibold text-white hover:bg-[#235247] disabled:opacity-50"
                  @click="handleResolveTicket(tk.id)"
                >
                  <CheckCircle2 class="h-3.5 w-3.5" />
                  <span>{{ resolvingId === tk.id ? '处理中...' : '标记已解决' }}</span>
                </button>
              </div>
              <div v-else-if="tk.adminNote" class="mt-2 text-[11px] text-[#2D6659]">
                处理备注：{{ tk.adminNote }}
              </div>
            </div>
          </div>
        </section>
      </template>
    </template>
  </div>
</template>
