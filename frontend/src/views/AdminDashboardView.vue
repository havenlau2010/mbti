<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { BarChart3, Lock, RefreshCw, LogOut, Users, DollarSign, Activity, TrendingUp } from 'lucide-vue-next'
import { api, type AdminOverview } from '../api/client'
import { formatYuan } from '../utils/theme'

const ADMIN_KEY_STORAGE = 'mindprism_admin_key'

const adminKey = ref(sessionStorage.getItem(ADMIN_KEY_STORAGE) || '')
const keyInput = ref('')
const overview = ref<AdminOverview | null>(null)
const loading = ref(false)
const errorMsg = ref('')

async function fetchOverview(key: string) {
  loading.value = true
  errorMsg.value = ''
  try {
    overview.value = await api.getAdminOverview(key)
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
    fetchOverview(adminKey.value)
  }
})

function handleLogin() {
  const k = keyInput.value.trim()
  if (!k) {
    errorMsg.value = '请输入管理密钥'
    return
  }
  fetchOverview(k)
}

function handleLogout() {
  sessionStorage.removeItem(ADMIN_KEY_STORAGE)
  adminKey.value = ''
  overview.value = null
  keyInput.value = ''
}
</script>

<template>
  <div class="mx-auto max-w-5xl px-4 py-6 sm:py-10">
    <!-- 未登录状态 -->
    <section v-if="!overview && !loading" class="paper-card mx-auto max-w-md rounded-3xl p-6 sm:p-8">
      <div class="flex h-12 w-12 items-center justify-center rounded-2xl bg-[#26231E] text-[#F7E7CE]">
        <Lock class="h-5 w-5" />
      </div>
      <h1 class="font-serif-cn mt-4 text-xl font-bold tracking-wide text-[#26231E]">心镜 · 运营转化看板</h1>
      <p class="mt-1.5 text-xs leading-relaxed text-[#6E665C]">
        请输入管理密钥（默认演示密钥：<code class="rounded border border-[#E4DBCD] bg-[#FAF7F2] px-1.5 py-0.5 font-mono text-[#4A433B]">mindprism-admin-2026</code>）查阅实时转化数据。
      </p>

      <div class="mt-4 space-y-3">
        <input
          v-model="keyInput"
          type="password"
          placeholder="请输入 X-Admin-Key"
          class="w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3.5 py-2.5 text-sm text-[#26231E] outline-none focus:border-[#3B7A6B] focus:bg-[#FFFDF9]"
          @keyup.enter="handleLogin"
        />
        <p v-if="errorMsg" class="text-xs text-[#B23A43]">{{ errorMsg }}</p>
        <button
          type="button"
          class="w-full rounded-xl bg-[#26231E] py-3 text-sm font-semibold text-[#FFFDF9] hover:bg-[#3A352E]"
          @click="handleLogin"
        >
          进入运营看板
        </button>
      </div>
    </section>

    <div v-else-if="loading && !overview" class="h-64 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <!-- 已登录看板 -->
    <template v-else-if="overview">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="font-serif-cn flex items-center gap-2 text-xl font-bold tracking-wide text-[#26231E]">
            <BarChart3 class="h-5 w-5 text-[#3B7A6B]" />
            <span>心镜 · 实时运营转化看板</span>
          </h1>
          <p class="text-xs text-[#8C8378]">基于当前业务库实时汇总</p>
        </div>

        <div class="flex items-center gap-2">
          <button
            type="button"
            :disabled="loading"
            class="inline-flex items-center gap-1.5 rounded-xl border border-[#DFD6C7] bg-[#FFFDF9] px-3.5 py-2 text-xs font-semibold text-[#4A433B] hover:bg-[#F5EFE6]"
            @click="fetchOverview(adminKey)"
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

      <!-- 4 张核心 KPI -->
      <section class="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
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
            <span>累计营收（沙盒）</span>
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
                <th class="pb-2 font-medium">渠道</th>
              </tr>
            </thead>
            <tbody class="divide-y divide-[#EFE8DC]">
              <tr v-for="o in overview.recentOrders" :key="o.orderNo">
                <td class="py-2.5 font-mono font-semibold text-[#26231E]">{{ o.orderNo }}</td>
                <td class="py-2.5 text-[#59524A]">
                  {{
                    o.productType === 'PersonalPlusCoupleBundle'
                      ? '个人+双人组合包'
                      : o.productType === 'PersonalDeepReport'
                        ? '个人深度长卷'
                        : '双人合盘锦囊'
                  }}
                </td>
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
              </tr>
            </tbody>
          </table>
        </div>
      </section>
    </template>
  </div>
</template>
