<script setup lang="ts">
import { computed, onUnmounted, ref, watch } from 'vue'
import QRCode from 'qrcode'
import { X, ShieldCheck, Lock, CheckCircle2, Copy, Ticket, QrCode, KeyRound } from 'lucide-vue-next'
import { api, type ProductTypeCode } from '../api/client'
import { formatYuan } from '../utils/theme'
import { getChannel, trackFunnelEvent } from '../utils/tracking'

const props = defineProps<{
  open: boolean
  productType: ProductTypeCode
  targetId: string
  amountCents: number
  bundleAmountCents?: number
  title: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'unlocked'): void
}>()

const channel = ref<'WeChatNative' | 'WeChatH5' | 'Alipay'>('WeChatH5')
const step = ref<'select' | 'qrcode' | 'success'>('select')
const loading = ref(false)
const errorMsg = ref('')
const orderInfo = ref<{ orderNo: string; recoveryPin: string; redeemedWithVoucher?: boolean } | null>(null)
const copied = ref(false)
const selectedPlan = ref<'single' | 'bundle'>('bundle')
const remainingVouchers = ref(0)
const payQrDataUrl = ref('')
const pendingOrderNo = ref('')
const redeemOpen = ref(false)
const redeemCodeInput = ref('')
const redeeming = ref(false)
let pollTimer: ReturnType<typeof setInterval> | null = null

function clearPollTimer() {
  if (pollTimer) {
    clearInterval(pollTimer)
    pollTimer = null
  }
}

onUnmounted(clearPollTimer)

const effectiveProductType = computed<ProductTypeCode>(() => {
  if (props.productType === 'PersonalDeepReport' && selectedPlan.value === 'bundle') {
    return 'PersonalPlusCoupleBundle'
  }
  if ((props.productType === 'AttachmentDeepReport' || props.productType === 'AiStrategistPack20') && selectedPlan.value === 'bundle') {
    return 'AllAccessPass30Days'
  }
  return props.productType
})

const effectiveAmountCents = computed(() => {
  if (props.productType === 'CoupleCompatibilityReport' && remainingVouchers.value > 0) {
    return 0
  }
  if (props.productType === 'PersonalDeepReport' && selectedPlan.value === 'bundle') {
    return props.bundleAmountCents ?? 1690
  }
  if ((props.productType === 'AttachmentDeepReport' || props.productType === 'AiStrategistPack20') && selectedPlan.value === 'bundle') {
    return 2490
  }
  return props.amountCents
})

watch(
  () => props.open,
  async (val) => {
    if (val) {
      clearPollTimer()
      step.value = 'select'
      errorMsg.value = ''
      orderInfo.value = null
      copied.value = false
      selectedPlan.value = 'bundle'
      remainingVouchers.value = 0
      payQrDataUrl.value = ''
      pendingOrderNo.value = ''
      redeemOpen.value = false
      redeemCodeInput.value = ''
      trackFunnelEvent('CheckoutOpen', props.targetId)
      if (props.productType === 'CoupleCompatibilityReport') {
        try {
          const res = await api.getOrderVouchers()
          remainingVouchers.value = res.remainingCoupleVouchers
        } catch {
          remainingVouchers.value = 0
        }
      }
    } else {
      clearPollTimer()
    }
  }
)

function startOrderPolling(orderNo: string) {
  clearPollTimer()
  pollTimer = setInterval(async () => {
    try {
      const st = await api.getOrderStatus(orderNo)
      if (st.status === 'Paid') {
        clearPollTimer()
        orderInfo.value = {
          orderNo: st.orderNo,
          recoveryPin: st.recoveryPin || '已启封'
        }
        step.value = 'success'
        emit('unlocked')
      }
    } catch {
      // 忽略单次轮询抖动
    }
  }, 2500)
}

async function handleSandboxPay() {
  if (loading.value) return
  loading.value = true
  errorMsg.value = ''
  try {
    const created = await api.createOrder({
      productType: effectiveProductType.value,
      targetId: props.targetId,
      payChannel: channel.value,
      channel: getChannel()
    })

    if (created.alreadyUnlocked) {
      orderInfo.value = {
        orderNo: created.orderNo,
        recoveryPin: created.recoveryPin || '已启封',
        redeemedWithVoucher: created.redeemedWithVoucher
      }
      step.value = 'success'
      emit('unlocked')
      return
    }

    if (created.intent && created.intent.supportsMockPay === false) {
      if (created.intent.h5Url) {
        window.location.href = created.intent.h5Url
        return
      }
      if (created.intent.codeUrl) {
        pendingOrderNo.value = created.orderNo
        const rawCode = created.intent.codeUrl
        payQrDataUrl.value = rawCode.startsWith('http://') || rawCode.startsWith('https://')
          ? rawCode
          : await QRCode.toDataURL(rawCode, {
              width: 220,
              margin: 1,
              color: { dark: '#26231E', light: '#FFFDF9' }
            })
        step.value = 'qrcode'
        startOrderPolling(created.orderNo)
        return
      }
      throw new Error('未获取到有效支付链接，请稍后重试')
    }

    const paid = await api.mockPayOrder(created.orderNo)
    orderInfo.value = {
      orderNo: paid.orderNo,
      recoveryPin: paid.recoveryPin
    }
    step.value = 'success'
    emit('unlocked')
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '支付处理失败，请重试'
  } finally {
    loading.value = false
  }
}

async function handleRedeemCode() {
  if (redeeming.value) return
  const code = redeemCodeInput.value.trim().toUpperCase()
  if (!code) {
    errorMsg.value = '请输入兑换码或卡密'
    return
  }
  redeeming.value = true
  errorMsg.value = ''
  try {
    const res = await api.redeemOrder({
      code,
      targetProductType: props.productType,
      targetId: props.targetId,
      channel: getChannel()
    })
    orderInfo.value = {
      orderNo: res.orderNo,
      recoveryPin: res.recoveryPin
    }
    step.value = 'success'
    emit('unlocked')
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '兑换码核销失败'
  } finally {
    redeeming.value = false
  }
}

async function copyOrderCredentials() {
  if (!orderInfo.value) return
  await navigator.clipboard.writeText(
    `订单号：${orderInfo.value.orderNo}\n找回口令：${orderInfo.value.recoveryPin}`
  )
  copied.value = true
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="fixed inset-0 z-50 flex items-end justify-center bg-[#1F1C18]/65 p-0 backdrop-blur-sm sm:items-center sm:p-4"
      @click.self="emit('close')"
    >
      <div class="w-full max-w-md rounded-t-3xl border border-[#EAE2D6] bg-[#FFFDF9] p-6 shadow-2xl sm:rounded-3xl">
        <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-3">
          <div class="flex items-center gap-2 text-base font-bold text-[#26231E]">
            <ShieldCheck class="h-5 w-5 text-[#3B7A6B]" />
            <span class="font-serif-cn tracking-wide">{{ step === 'select' ? '启封专属长卷 · 收银台' : '长卷已启封' }}</span>
          </div>
          <button
            type="button"
            class="rounded-full p-1 text-[#8C8378] hover:bg-[#F5EFE6] hover:text-[#26231E]"
            @click="emit('close')"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <template v-if="step === 'select'">
          <!-- 个人报告时提供两档选择（¥24.9 组合包含 2 张合盘券 vs ¥19.9 单份） -->
          <div v-if="productType === 'PersonalDeepReport'" class="mt-4 space-y-2.5">
            <button
              type="button"
              class="relative w-full rounded-2xl border p-3.5 text-left transition"
              :class="selectedPlan === 'bundle' ? 'gold-card border-[#C79F52] ring-1 ring-[#C79F52]' : 'border-[#E7DFD2] bg-[#FAF7F2] hover:bg-[#FFFDF9]'"
              @click="selectedPlan = 'bundle'"
            >
              <span class="absolute -top-2.5 right-3 rounded-full bg-[#B23A43] px-2.5 py-0.5 text-[10px] font-bold text-white shadow-xs">
                超值推荐 · 多加 ¥4 送 2 次合盘
              </span>
              <div class="flex items-baseline justify-between gap-2">
                <div class="font-serif-cn text-sm font-bold text-[#26231E]">{{ title }} + 2 张双人合盘券</div>
                <div class="text-right">
                  <span class="mr-1 text-[11px] text-[#9C9286] line-through">¥26.7</span>
                  <span class="font-serif-cn text-xl font-bold text-[#B23A43]">{{ formatYuan(bundleAmountCents ?? 1690) }}</span>
                </div>
              </div>
              <div class="mt-1 text-[11px] text-[#6E665C]">
                启封完整个人 3,650+ 字卷宗，额外赠送 2 次好友/伴侣双人合盘免费解锁权
              </div>
            </button>

            <button
              type="button"
              class="w-full rounded-2xl border p-3.5 text-left transition"
              :class="selectedPlan === 'single' ? 'border-[#3B7A6B] bg-[#EEF6F3]' : 'border-[#E7DFD2] bg-[#FAF7F2] hover:bg-[#FFFDF9]'"
              @click="selectedPlan = 'single'"
            >
              <div class="flex items-baseline justify-between gap-2">
                <div class="font-serif-cn text-sm font-bold text-[#26231E]">仅启封 {{ title }}</div>
                <div class="font-serif-cn text-lg font-bold text-[#26231E]">{{ formatYuan(amountCents) }}</div>
              </div>
              <div class="mt-1 text-[11px] text-[#7A7166]">一次买断 · 永久留存可阅</div>
            </button>
          </div>

          <!-- 依恋交叉卷或军师包：提供单买 vs ¥24.9 30天全享通票切换 -->
          <div v-else-if="productType === 'AttachmentDeepReport' || productType === 'AiStrategistPack20'" class="mt-4 space-y-2.5">
            <button
              type="button"
              class="relative w-full rounded-2xl border p-3.5 text-left transition"
              :class="selectedPlan === 'bundle' ? 'gold-card border-[#C79F52] ring-1 ring-[#C79F52]' : 'border-[#E7DFD2] bg-[#FAF7F2] hover:bg-[#FFFDF9]'"
              @click="selectedPlan = 'bundle'"
            >
              <span class="absolute -top-2.5 right-3 rounded-full bg-[#B23A43] px-2.5 py-0.5 text-[10px] font-bold text-white shadow-xs">
                超值推荐 · 30 天全享通票
              </span>
              <div class="flex items-baseline justify-between gap-2">
                <div class="font-serif-cn text-sm font-bold text-[#26231E]">30 天心镜全享通票</div>
                <div class="font-serif-cn text-xl font-bold text-[#B23A43]">¥24.9</div>
              </div>
              <div class="mt-1 text-[11px] text-[#6E665C]">
                30 天内免费解锁个人 MBTI + 亲密依恋双卷 + 赠 3 张合盘券 + 60 次 AI 军师（不自动续费）
              </div>
            </button>

            <button
              type="button"
              class="w-full rounded-2xl border p-3.5 text-left transition"
              :class="selectedPlan === 'single' ? 'border-[#3B7A6B] bg-[#EEF6F3]' : 'border-[#E7DFD2] bg-[#FAF7F2] hover:bg-[#FFFDF9]'"
              @click="selectedPlan = 'single'"
            >
              <div class="flex items-baseline justify-between gap-2">
                <div class="font-serif-cn text-sm font-bold text-[#26231E]">{{ title }}</div>
                <div class="font-serif-cn text-lg font-bold text-[#26231E]">{{ formatYuan(amountCents) }}</div>
              </div>
              <div class="mt-1 text-[11px] text-[#7A7166]">单次买断 · 永久有效</div>
            </button>
          </div>

          <!-- 双人合盘：检测是否有可用合盘解锁券 -->
          <div v-else class="gold-card mt-4 rounded-2xl p-4">
            <div v-if="remainingVouchers > 0" class="mb-2 inline-flex items-center gap-1 rounded-full bg-[#2D6659] px-2.5 py-0.5 text-[11px] font-semibold text-white">
              <Ticket class="h-3 w-3" />
              <span>已命中组合包权益 · 剩余 {{ remainingVouchers }} 张合盘券</span>
            </div>
            <div v-else class="text-xs text-[#8C6223]">一次买断 · 双方永久共享可阅</div>
            <div class="mt-1 flex items-baseline justify-between gap-2">
              <div class="font-serif-cn font-bold text-[#26231E]">{{ title }}</div>
              <div class="font-serif-cn shrink-0 text-2xl font-bold text-[#B23A43]">
                {{ effectiveAmountCents === 0 ? '¥0 券抵扣' : formatYuan(effectiveAmountCents) }}
              </div>
            </div>
          </div>

          <div v-if="effectiveAmountCents > 0" class="mt-4 space-y-2">
            <div class="text-xs font-medium text-[#7A7166]">选择支付方式</div>
            <button
              type="button"
              class="flex w-full items-center justify-between rounded-xl border p-3 text-left transition"
              :class="channel === 'WeChatH5' ? 'border-[#2BA245] bg-[#F2FAF4]' : 'border-[#E7DFD2] bg-[#FAF7F2]/60 hover:bg-[#FFFDF9]'"
              @click="channel = 'WeChatH5'"
            >
              <div class="flex items-center gap-2.5">
                <span class="flex h-7 w-7 items-center justify-center rounded-lg bg-[#2BA245] text-xs font-bold text-white">微</span>
                <div>
                  <div class="text-sm font-semibold text-[#26231E]">微信 H5 支付</div>
                  <div class="text-[11px] text-[#8C8378]">手机浏览器拉起微信付款</div>
                </div>
              </div>
              <span class="h-4 w-4 rounded-full border-4" :class="channel === 'WeChatH5' ? 'border-[#2BA245]' : 'border-[#D5CBBF]'" />
            </button>

            <button
              type="button"
              class="flex w-full items-center justify-between rounded-xl border p-3 text-left transition"
              :class="channel === 'WeChatNative' ? 'border-[#2BA245] bg-[#F2FAF4]' : 'border-[#E7DFD2] bg-[#FAF7F2]/60 hover:bg-[#FFFDF9]'"
              @click="channel = 'WeChatNative'"
            >
              <div class="flex items-center gap-2.5">
                <span class="flex h-7 w-7 items-center justify-center rounded-lg bg-[#2D6659] text-xs font-bold text-white">扫</span>
                <div>
                  <div class="text-sm font-semibold text-[#26231E]">微信扫码支付（PC 推荐）</div>
                  <div class="text-[11px] text-[#8C8378]">生成支付二维码，微信扫一扫秒级启封</div>
                </div>
              </div>
              <span class="h-4 w-4 rounded-full border-4" :class="channel === 'WeChatNative' ? 'border-[#2BA245]' : 'border-[#D5CBBF]'" />
            </button>

            <button
              type="button"
              class="flex w-full items-center justify-between rounded-xl border p-3 text-left transition"
              :class="channel === 'Alipay' ? 'border-[#1677FF] bg-[#F1F7FF]' : 'border-[#E7DFD2] bg-[#FAF7F2]/60 hover:bg-[#FFFDF9]'"
              @click="channel = 'Alipay'"
            >
              <div class="flex items-center gap-2.5">
                <span class="flex h-7 w-7 items-center justify-center rounded-lg bg-[#1677FF] text-xs font-bold text-white">支</span>
                <div>
                  <div class="text-sm font-semibold text-[#26231E]">支付宝（沙盒体验）</div>
                  <div class="text-[11px] text-[#8C8378]">MVP 体验阶段不产生真实扣款</div>
                </div>
              </div>
              <span class="h-4 w-4 rounded-full border-4" :class="channel === 'Alipay' ? 'border-[#1677FF]' : 'border-[#D5CBBF]'" />
            </button>
          </div>

          <p v-if="errorMsg" class="mt-2 text-xs text-[#B23A43]">{{ errorMsg }}</p>

          <button
            type="button"
            :disabled="loading"
            class="mt-5 flex w-full items-center justify-center gap-2 rounded-xl bg-[#26231E] px-4 py-3.5 text-sm font-semibold tracking-wider text-[#F7E7CE] shadow-md transition hover:bg-[#3A352E] disabled:opacity-60"
            @click="handleSandboxPay"
          >
            <Lock class="h-4 w-4 text-[#D4AF37]" />
            <span>
              {{
                loading
                  ? '正在启封长卷...'
                  : effectiveAmountCents === 0
                    ? '使用 1 张合盘解锁券 · 0 元立即启封'
                    : `立即支付 ${formatYuan(effectiveAmountCents)} 并启封`
              }}
            </span>
          </button>

          <!-- 兑换码 / 卡密核销通道 -->
          <div class="mt-4 border-t border-[#EFE8DC] pt-3">
            <button
              type="button"
              class="flex w-full items-center justify-center gap-1.5 text-xs font-medium text-[#6E665C] hover:text-[#2D6659]"
              @click="redeemOpen = !redeemOpen"
            >
              <KeyRound class="h-3.5 w-3.5" />
              <span>{{ redeemOpen ? '收起兑换码入口' : '已有小红书/活动兑换码？点击输入卡密启封' }}</span>
            </button>

            <div v-if="redeemOpen" class="mt-2.5 flex gap-2">
              <input
                v-model="redeemCodeInput"
                type="text"
                maxlength="24"
                placeholder="输入卡密（如 XJ...）"
                class="flex-1 rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs font-mono uppercase text-[#26231E] outline-none focus:border-[#3B7A6B]"
                @keyup.enter="handleRedeemCode"
              />
              <button
                type="button"
                :disabled="redeeming"
                class="rounded-xl bg-[#2D6659] px-4 py-2 text-xs font-semibold text-white hover:bg-[#235247] disabled:opacity-60"
                @click="handleRedeemCode"
              >
                {{ redeeming ? '核销中...' : '立即核销' }}
              </button>
            </div>
          </div>

          <p class="mt-3 text-center text-[11px] text-[#9C9286]">
            支付遇到问题？可通过页面底部「找回订单 / 售后客服」联系站长处理
          </p>
        </template>

        <template v-else-if="step === 'qrcode'">
          <div class="mt-5 flex flex-col items-center text-center">
            <div class="inline-flex items-center gap-1.5 rounded-full bg-[#EEF6F3] px-3 py-1 text-xs font-semibold text-[#2D6659]">
              <QrCode class="h-3.5 w-3.5" />
              <span>请使用微信扫一扫完成支付</span>
            </div>
            <img
              v-if="payQrDataUrl"
              :src="payQrDataUrl"
              alt="微信支付二维码"
              class="mt-4 h-48 w-48 rounded-2xl border border-[#EAE2D6] p-2 shadow-xs"
            />
            <div class="mt-3 text-sm font-bold text-[#B23A43]">{{ formatYuan(effectiveAmountCents) }}</div>
            <p class="mt-1 text-xs text-[#7A7166]">订单号：<span class="font-mono">{{ pendingOrderNo }}</span> · 正在自动同步付款状态...</p>
          </div>
        </template>

        <template v-else>
          <div class="mt-5 text-center">
            <CheckCircle2 class="mx-auto h-12 w-12 text-[#3B7A6B]" />
            <h3 class="font-serif-cn mt-2 text-lg font-bold text-[#26231E]">专属深度长卷已永久启封</h3>
            <p class="mt-1 text-xs text-[#7A7166]">建议复制留存下方信物口令，日后换设备可在「我的卷宗」随时寻回</p>
          </div>

          <div v-if="orderInfo" class="mt-4 space-y-2 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4 text-sm">
            <div class="flex justify-between">
              <span class="text-[#7A7166]">订单编号</span>
              <span class="font-mono font-semibold text-[#26231E]">{{ orderInfo.orderNo }}</span>
            </div>
            <div class="flex justify-between">
              <span class="text-[#7A7166]">寻回口令</span>
              <span class="font-mono text-base font-bold text-[#B23A43]">{{ orderInfo.recoveryPin }}</span>
            </div>
          </div>

          <div class="mt-4 flex gap-3">
            <button
              type="button"
              class="flex flex-1 items-center justify-center gap-1.5 rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] py-3 text-sm font-semibold text-[#4A433B] hover:bg-[#F2ECE1]"
              @click="copyOrderCredentials"
            >
              <Copy class="h-4 w-4" />
              <span>{{ copied ? '已复制口令' : '复制寻回口令' }}</span>
            </button>
            <button
              type="button"
              class="flex-1 rounded-xl bg-[#2D6659] py-3 text-sm font-semibold text-[#FFFDF9] hover:bg-[#235247]"
              @click="emit('close')"
            >
              展卷品读
            </button>
          </div>
        </template>
      </div>
    </div>
  </Teleport>
</template>
