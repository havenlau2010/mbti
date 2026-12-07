<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Users, ArrowRight, Sparkles } from 'lucide-vue-next'
import { api, type InitiatorPairInfo } from '../api/client'
import { getGroupTheme, getTypeAvatarUrl } from '../utils/theme'

const route = useRoute()
const router = useRouter()
const shareCode = computed(() => String(route.params.shareCode || '').trim().toUpperCase())

const info = ref<InitiatorPairInfo | null>(null)
const loading = ref(true)
const errorMsg = ref('')
const partnerCodeInput = ref('')
const pairing = ref(false)
const pairError = ref('')

const theme = computed(() => getGroupTheme(info.value?.group))

onMounted(async () => {
  loading.value = true
  errorMsg.value = ''
  try {
    info.value = await api.getCompatibilityInitiator(shareCode.value)
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '未找到该好友的合盘邀约'
  } finally {
    loading.value = false
  }
})

async function handlePairWithExistingCode() {
  if (!info.value) return
  pairError.value = ''
  const code = partnerCodeInput.value.trim().toUpperCase()
  if (!code) {
    pairError.value = '请输入你自己的 8 位测评短码'
    return
  }
  pairing.value = true
  try {
    const res = await api.pairCompatibility({
      initiatorShareCode: info.value.shareCode,
      partnerShareCode: code
    })
    router.push(`/compatibility/${res.inviteCode}`)
  } catch (err) {
    pairError.value = err instanceof Error ? err.message : '合盘配对失败'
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

    <section v-else-if="info" class="mist-hero rounded-3xl p-6 text-center sm:p-10">
      <div class="mx-auto flex h-16 w-16 items-center justify-center rounded-2xl border border-[#E5C6C9] bg-[#FCF3F4] p-2">
        <img
          :src="getTypeAvatarUrl(info.fullTypeCode.slice(0, 4))"
          :alt="info.fullTypeCode"
          class="h-full w-full object-contain"
        />
      </div>

      <div class="mt-3 inline-flex items-center gap-1.5 rounded-full border border-[#DFD6C7] bg-[#FFFDF9] px-3 py-1 text-[11px] font-medium text-[#7A7166]">
        <Users class="h-3.5 w-3.5 text-[#B23A43]" />
        <span>
          {{ info.pairedCount > 0 ? `已有 ${info.pairedCount} 位好友与 Ta 完成合盘` : '专属双人合盘邀约通道已开启' }}
        </span>
      </div>

      <h1 class="font-serif-cn mt-4 text-2xl font-bold tracking-wide text-[#26231E]">
        {{ info.nickname }} 邀你共启「心镜 · 双人合盘」
      </h1>

      <p class="mx-auto mt-2.5 max-w-lg text-sm leading-relaxed text-[#59524A]">
        对方的人格底色为
        <strong class="font-semibold" :class="theme.text">{{ info.fullTypeCode }} · {{ info.title }}</strong>。
        静心完成下方测评后，将为你和 {{ info.nickname }} 独立生成专属《双人相处说明书》。
      </p>

      <p class="font-serif-cn mx-auto mt-3 max-w-md rounded-xl border border-[#EAE2D6] bg-[#FFFDF9]/80 px-4 py-2 text-xs text-[#6E665C]">
        「{{ info.motto }}」
      </p>

      <div class="mt-7 flex flex-col gap-3 sm:flex-row sm:justify-center">
        <button
          type="button"
          class="inline-flex items-center justify-center gap-2 rounded-2xl bg-[#B23A43] px-6 py-3.5 text-sm font-semibold tracking-wide text-[#FFFDF9] shadow-sm transition hover:bg-[#992F37]"
          @click="router.push(`/quiz/quick_28?pair=${info.shareCode}`)"
        >
          <span>3 分钟极速观心并自动合盘</span>
          <ArrowRight class="h-4 w-4" />
        </button>
        <button
          type="button"
          class="inline-flex items-center justify-center gap-2 rounded-2xl border border-[#DFD6C7] bg-[#FFFDF9] px-6 py-3.5 text-sm font-semibold text-[#3D3730] transition hover:bg-[#F5EFE6]"
          @click="router.push(`/quiz/pro_72?pair=${info.shareCode}`)"
        >
          <Sparkles class="h-4 w-4 text-[#B68D40]" />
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
            @keyup.enter="handlePairWithExistingCode"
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
  </div>
</template>
