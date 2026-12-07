<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { KeyRound, CheckCircle2, Lock, Users, ScrollText } from 'lucide-vue-next'
import { api, type MyRecordsResponse } from '../api/client'
import { formatYuan, getGroupTheme } from '../utils/theme'

const router = useRouter()
const records = ref<MyRecordsResponse | null>(null)
const loading = ref(true)

const orderNoInput = ref('')
const pinInput = ref('')
const recovering = ref(false)
const recoverMsg = ref('')
const recoverError = ref('')

async function loadRecords() {
  loading.value = true
  try {
    records.value = await api.getMyRecords()
  } finally {
    loading.value = false
  }
}

onMounted(loadRecords)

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
</script>

<template>
  <div class="mx-auto max-w-3xl space-y-6 px-4 py-6 sm:py-10">
    <!-- 跨设备订单找回 -->
    <section class="gold-card rounded-3xl p-6">
      <h1 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
        <KeyRound class="h-4 w-4 text-[#8C6223]" />
        <span>凭信物口令 · 跨设备寻回长卷</span>
      </h1>
      <p class="mt-1 text-xs text-[#6E665C]">
        若更换手机或清理过浏览器缓存，填入启封时留存的订单编号与 6 位口令即可同步至此。
      </p>

      <div class="mt-4 grid gap-3 sm:grid-cols-3">
        <input
          v-model="orderNoInput"
          type="text"
          placeholder="订单号 (如 MP2026...)"
          class="rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-2.5 text-xs font-mono text-[#26231E] placeholder-[#ACA397] outline-none focus:border-[#3B7A6B]"
        />
        <input
          v-model="pinInput"
          type="text"
          maxlength="6"
          placeholder="6 位找回口令"
          class="rounded-xl border border-[#DFD2BC] bg-[#FFFDF9] px-3 py-2.5 text-xs font-mono text-[#26231E] placeholder-[#ACA397] outline-none focus:border-[#3B7A6B]"
        />
        <button
          type="button"
          :disabled="recovering"
          class="rounded-xl bg-[#26231E] px-4 py-2.5 text-xs font-semibold text-[#FFFDF9] transition hover:bg-[#3A352E] disabled:opacity-60"
          @click="handleRecover"
        >
          {{ recovering ? '核验中...' : '寻回卷宗' }}
        </button>
      </div>
      <p v-if="recoverMsg" class="mt-2 text-xs font-semibold text-[#2D6659]">{{ recoverMsg }}</p>
      <p v-if="recoverError" class="mt-2 text-xs text-[#B23A43]">{{ recoverError }}</p>
    </section>

    <div v-if="loading" class="h-48 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <template v-else-if="records">
      <!-- 我的个人测评 -->
      <section class="paper-card rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <ScrollText class="h-4 w-4 text-[#3B7A6B]" />
          <span>我的人格卷宗（{{ records.assessments.length }}）</span>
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
                <div class="text-[11px] text-[#9C9286]">短码 {{ item.shareCode }}</div>
              </div>
            </div>

            <span
              class="inline-flex items-center gap-1 rounded-full px-2.5 py-1 text-[11px] font-semibold"
              :class="item.isUnlocked ? 'bg-[#E7F2EE] text-[#2D6659]' : 'bg-[#EDE6DA] text-[#6E665C]'"
            >
              <CheckCircle2 v-if="item.isUnlocked" class="h-3 w-3" />
              <Lock v-else class="h-3 w-3" />
              {{ item.isUnlocked ? '已启封长卷' : '基础简卷' }}
            </span>
          </div>
        </div>
      </section>

      <!-- 我的双人合盘 -->
      <section class="paper-card rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <Users class="h-4 w-4 text-[#C04851]" />
          <span>我的双人合盘（{{ records.compatibilities.length }}）</span>
        </h2>

        <div v-if="records.compatibilities.length === 0" class="mt-4 text-xs text-[#9C9286]">
          尚无合盘记录，可在个人报告页邀好友共测。
        </div>

        <div v-else class="mt-4 space-y-3">
          <div
            v-for="c in records.compatibilities"
            :key="c.inviteCode"
            class="flex cursor-pointer items-center justify-between rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4 transition hover:border-[#D9B8BC] hover:bg-[#FFFDF9]"
            @click="router.push(`/compatibility/${c.inviteCode}`)"
          >
            <div>
              <div class="font-serif-cn text-sm font-bold text-[#26231E]">
                {{ c.initiatorLabel }} × {{ c.partnerLabel || '虚席待友赴约' }}
              </div>
              <div class="mt-0.5 text-[11px] text-[#7A7166]">
                {{ c.relationArchetype }} · 合盘码 {{ c.inviteCode }}
              </div>
            </div>
            <div class="text-right">
              <div v-if="c.isCompleted" class="font-serif-cn text-lg font-bold text-[#B23A43]">{{ c.overallScore }}%</div>
              <div class="text-[11px]" :class="c.isUnlocked ? 'font-semibold text-[#2D6659]' : 'text-[#9C9286]'">
                {{ c.isCompleted ? (c.isUnlocked ? '已启封' : '待启封') : '待赴约' }}
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- 订单列表 -->
      <section v-if="records.orders.length > 0" class="paper-card rounded-3xl p-6">
        <h2 class="font-serif-cn text-base font-bold tracking-wide text-[#26231E]">信物凭证与口令</h2>
        <div class="mt-3 space-y-2">
          <div
            v-for="o in records.orders"
            :key="o.orderNo"
            class="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-[#EAE2D6] bg-[#FAF7F2] px-4 py-3 text-xs"
          >
            <div>
              <div class="font-mono font-bold text-[#26231E]">{{ o.orderNo }}</div>
              <div class="text-[#8C8378]">
                {{
                  o.productType === 'PersonalPlusCoupleBundle'
                    ? '个人+双人组合包'
                    : o.productType === 'PersonalDeepReport'
                      ? '个人深度长卷'
                      : '双人合盘锦囊'
                }} · 编号 {{ o.targetId }}
              </div>
            </div>
            <div class="text-right">
              <div class="font-bold text-[#26231E]">{{ formatYuan(o.amountCents) }} · {{ o.status === 'Paid' ? '已启封' : o.status }}</div>
              <div v-if="o.status === 'Paid'" class="font-mono font-semibold text-[#8C6223]">口令：{{ o.recoveryPin }}</div>
            </div>
          </div>
        </div>
      </section>
    </template>
  </div>
</template>
