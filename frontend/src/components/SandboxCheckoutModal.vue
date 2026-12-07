<script setup lang="ts">
import { ref, watch } from 'vue'
import { X, ShieldCheck, Lock, Sparkles, CheckCircle2, Copy } from 'lucide-vue-next'
import { api } from '../api/client'
import { formatYuan } from '../utils/theme'

const props = defineProps<{
  open: boolean
  productType: 'PersonalDeepReport' | 'CoupleCompatibilityReport'
  targetId: string
  amountCents: number
  title: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
  (e: 'unlocked'): void
}>()

const channel = ref<'WeChatH5' | 'Alipay'>('WeChatH5')
const step = ref<'select' | 'success'>('select')
const loading = ref(false)
const errorMsg = ref('')
const orderInfo = ref<{ orderNo: string; recoveryPin: string } | null>(null)
const copied = ref(false)

watch(
  () => props.open,
  (val) => {
    if (val) {
      step.value = 'select'
      errorMsg.value = ''
      orderInfo.value = null
      copied.value = false
    }
  }
)

async function handleSandboxPay() {
  if (loading.value) return
  loading.value = true
  errorMsg.value = ''
  try {
    const created = await api.createOrder({
      productType: props.productType,
      targetId: props.targetId,
      payChannel: channel.value
    })

    if (created.alreadyUnlocked) {
      orderInfo.value = {
        orderNo: created.orderNo,
        recoveryPin: created.recoveryPin || '已启封'
      }
      step.value = 'success'
      emit('unlocked')
      return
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
          <div class="gold-card mt-4 rounded-2xl p-4">
            <div class="text-xs text-[#8C6223]">一次买断 · 永久留存可阅</div>
            <div class="mt-1 flex items-baseline justify-between gap-2">
              <div class="font-serif-cn font-bold text-[#26231E]">{{ title }}</div>
              <div class="font-serif-cn shrink-0 text-2xl font-bold text-[#B23A43]">{{ formatYuan(amountCents) }}</div>
            </div>
          </div>

          <div class="mt-4 space-y-2">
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
                  <div class="text-sm font-semibold text-[#26231E]">微信支付（沙盒体验）</div>
                  <div class="text-[11px] text-[#8C8378]">支持 H5 与后续小程序无缝互通</div>
                </div>
              </div>
              <span class="h-4 w-4 rounded-full border-4" :class="channel === 'WeChatH5' ? 'border-[#2BA245]' : 'border-[#D5CBBF]'" />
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

          <div class="mt-4 flex items-start gap-2 rounded-xl border border-[#EAE0CE] bg-[#FAF5EB] p-3 text-xs text-[#7A5B21]">
            <Sparkles class="mt-0.5 h-4 w-4 shrink-0 text-[#B68D40]" />
            <span>内测验证模式：轻点下方按钮即可模拟支付回调并立即启封完整长卷。</span>
          </div>

          <p v-if="errorMsg" class="mt-2 text-xs text-[#B23A43]">{{ errorMsg }}</p>

          <button
            type="button"
            :disabled="loading"
            class="mt-5 flex w-full items-center justify-center gap-2 rounded-xl bg-[#26231E] px-4 py-3.5 text-sm font-semibold tracking-wider text-[#F7E7CE] shadow-md transition hover:bg-[#3A352E] disabled:opacity-60"
            @click="handleSandboxPay"
          >
            <Lock class="h-4 w-4 text-[#D4AF37]" />
            <span>{{ loading ? '正在启封长卷...' : `确认体验支付 ${formatYuan(amountCents)} 并启封` }}</span>
          </button>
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
