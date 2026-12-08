<script setup lang="ts">
import { ref, watch } from 'vue'
import { useRouter } from 'vue-router'
import { X, LifeBuoy, CheckCircle2, Copy, Search } from 'lucide-vue-next'
import { api, type SiteConfig } from '../api/client'

const props = defineProps<{
  open: boolean
  siteConfig?: SiteConfig | null
  defaultOrderNo?: string
}>()

const emit = defineEmits<{
  (e: 'close'): void
}>()

const router = useRouter()
const orderNo = ref('')
const contact = ref('')
const category = ref('已支付未解锁 / 找不到报告')
const content = ref('')
const submitting = ref(false)
const submittedId = ref('')
const errorMsg = ref('')
const copiedWeChat = ref(false)

watch(
  () => props.open,
  (val) => {
    if (val) {
      orderNo.value = props.defaultOrderNo || ''
      errorMsg.value = ''
      submittedId.value = ''
      copiedWeChat.value = false
    }
  }
)

async function copySupportWeChat() {
  if (!props.siteConfig?.supportWeChat) return
  await navigator.clipboard.writeText(props.siteConfig.supportWeChat)
  copiedWeChat.value = true
}

function goRecover() {
  emit('close')
  router.push('/records')
}

async function handleSubmit() {
  if (submitting.value) return
  errorMsg.value = ''
  if (!contact.value.trim() || !content.value.trim()) {
    errorMsg.value = '请填写您的联系微信/邮箱与具体问题'
    return
  }
  submitting.value = true
  try {
    const res = await api.createSupportTicket({
      orderNo: orderNo.value.trim() || undefined,
      contact: contact.value.trim(),
      category: category.value,
      content: content.value.trim()
    })
    submittedId.value = res.ticketId
    content.value = ''
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '提交失败，请稍后重试'
  } finally {
    submitting.value = false
  }
}
</script>

<template>
  <Teleport to="body">
    <div
      v-if="open"
      class="fixed inset-0 z-50 flex items-end justify-center bg-[#1F1C18]/65 p-0 backdrop-blur-sm sm:items-center sm:p-4"
      @click.self="emit('close')"
    >
      <div class="max-h-[92vh] w-full max-w-md overflow-y-auto rounded-t-3xl border border-[#EAE2D6] bg-[#FFFDF9] p-6 shadow-2xl sm:rounded-3xl">
        <div class="flex items-center justify-between border-b border-[#EFE8DC] pb-3">
          <div class="flex items-center gap-2 text-base font-bold text-[#26231E]">
            <LifeBuoy class="h-5 w-5 text-[#3B7A6B]" />
            <span class="font-serif-cn tracking-wide">订单找回与售后客服</span>
          </div>
          <button
            type="button"
            class="rounded-full p-1 text-[#8C8378] hover:bg-[#F5EFE6] hover:text-[#26231E]"
            @click="emit('close')"
          >
            <X class="h-5 w-5" />
          </button>
        </div>

        <div class="mt-4 rounded-2xl border border-[#CBE1DA] bg-[#EEF6F3] p-3.5 text-xs text-[#2D6659]">
          <div class="font-semibold">换设备 / 找不到已购报告？</div>
          <p class="mt-1 leading-relaxed text-[#4A433B]">
            凭支付后获得的「订单号 + 6 位寻回口令」，可在「我的卷宗」一键免费重新绑定。
          </p>
          <button
            type="button"
            class="mt-2 inline-flex items-center gap-1 rounded-lg bg-[#2D6659] px-3 py-1.5 text-[11px] font-semibold text-white hover:bg-[#235247]"
            @click="goRecover"
          >
            <Search class="h-3 w-3" />
            <span>前往自助找回订单</span>
          </button>
        </div>

        <div
          v-if="siteConfig && (siteConfig.supportWeChat || siteConfig.supportEmail)"
          class="mt-3 rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-3.5 text-xs text-[#4A433B]"
        >
          <div class="font-semibold text-[#26231E]">人工客服直连通道</div>
          <div v-if="siteConfig.supportWeChat" class="mt-1.5 flex items-center justify-between">
            <span>客服微信：<strong class="font-mono text-[#B23A43]">{{ siteConfig.supportWeChat }}</strong></span>
            <button
              type="button"
              class="inline-flex items-center gap-1 rounded-md border border-[#DFD6C7] bg-[#FFFDF9] px-2 py-0.5 text-[11px] hover:bg-[#F5EFE6]"
              @click="copySupportWeChat"
            >
              <Copy class="h-3 w-3" />
              <span>{{ copiedWeChat ? '已复制' : '复制' }}</span>
            </button>
          </div>
          <div v-if="siteConfig.supportEmail" class="mt-1">
            客服邮箱：<span class="font-mono">{{ siteConfig.supportEmail }}</span>
          </div>
        </div>

        <div v-if="submittedId" class="mt-5 rounded-2xl border border-[#CBE1DA] bg-[#EEF6F3] p-5 text-center">
          <CheckCircle2 class="mx-auto h-10 w-10 text-[#3B7A6B]" />
          <div class="font-serif-cn mt-2 text-base font-bold text-[#26231E]">售后反馈已收到</div>
          <p class="mt-1 text-xs text-[#59524A]">
            工单号 <span class="font-mono">{{ submittedId.slice(0, 8) }}</span>，站长将在 24 小时内通过您留下的方式联系解决。
          </p>
          <button
            type="button"
            class="mt-4 w-full rounded-xl bg-[#26231E] py-2.5 text-xs font-semibold text-[#FFFDF9]"
            @click="emit('close')"
          >
            关闭窗口
          </button>
        </div>

        <form v-else class="mt-4 space-y-3" @submit.prevent="handleSubmit">
          <div>
            <label class="block text-xs font-medium text-[#59524A]">问题类型</label>
            <select
              v-model="category"
              class="mt-1 w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none focus:border-[#3B7A6B]"
            >
              <option>已支付未解锁 / 找不到报告</option>
              <option>兑换码 / 卡密核销异常</option>
              <option>报告内容体验反馈 / 退费咨询</option>
              <option>其他建议</option>
            </select>
          </div>

          <div>
            <label class="block text-xs font-medium text-[#59524A]">订单号或测评短码（选填）</label>
            <input
              v-model="orderNo"
              type="text"
              placeholder="如 MP2026... 或 8 位短码"
              class="mt-1 w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none focus:border-[#3B7A6B]"
            />
          </div>

          <div>
            <label class="block text-xs font-medium text-[#59524A]">您的微信号或邮箱（必填，用于回复您）</label>
            <input
              v-model="contact"
              type="text"
              maxlength="80"
              placeholder="请输入微信号或常用邮箱"
              class="mt-1 w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none focus:border-[#3B7A6B]"
            />
          </div>

          <div>
            <label class="block text-xs font-medium text-[#59524A]">具体情况描述（必填）</label>
            <textarea
              v-model="content"
              rows="3"
              maxlength="1000"
              placeholder="请简述您遇到的问题，我们会优先妥善处理..."
              class="mt-1 w-full rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3 py-2 text-xs text-[#26231E] outline-none focus:border-[#3B7A6B]"
            />
          </div>

          <p v-if="errorMsg" class="text-xs text-[#B23A43]">{{ errorMsg }}</p>

          <button
            type="submit"
            :disabled="submitting"
            class="w-full rounded-xl bg-[#26231E] py-3 text-sm font-semibold text-[#FFFDF9] hover:bg-[#3A352E] disabled:opacity-60"
          >
            {{ submitting ? '提交中...' : '提交站内售后工单' }}
          </button>
        </form>
      </div>
    </div>
  </Teleport>
</template>
