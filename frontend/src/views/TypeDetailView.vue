<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { ArrowLeft, Sparkles, CheckCircle2, AlertCircle, Briefcase, Heart, ArrowRight, Award } from 'lucide-vue-next'
import { api, type CatalogTypeDetail } from '../api/client'
import { getGroupTheme, getTypeAvatarUrl } from '../utils/theme'

const route = useRoute()
const router = useRouter()
const typeCode = computed(() => String(route.params.typeCode || 'INFJ').toUpperCase())

const detail = ref<CatalogTypeDetail | null>(null)
const loading = ref(true)
const errorMsg = ref('')

const theme = computed(() => getGroupTheme(detail.value?.group))

async function loadDetail() {
  loading.value = true
  errorMsg.value = ''
  try {
    detail.value = await api.getCatalogTypeDetail(typeCode.value)
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载人格详情失败'
  } finally {
    loading.value = false
  }
}

watch(typeCode, loadDetail, { immediate: true })
</script>

<template>
  <div class="mx-auto max-w-3xl px-4 py-6 sm:py-10">
    <button
      type="button"
      class="mb-4 inline-flex items-center gap-1.5 text-xs font-medium text-[#7A7166] transition hover:text-[#26231E]"
      @click="router.push('/types')"
    >
      <ArrowLeft class="h-4 w-4" />
      <span>返回十六型博物志</span>
    </button>

    <div v-if="loading" class="h-64 animate-pulse rounded-3xl bg-[#EFE9DE]" />

    <div v-else-if="errorMsg" class="rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-6 text-center text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <template v-else-if="detail">
      <section class="relative overflow-hidden rounded-3xl bg-gradient-to-br p-6 text-[#FFFDF9] shadow-lg sm:p-8" :class="theme.gradient">
        <svg class="pointer-events-none absolute -right-10 -top-10 h-48 w-48 opacity-15" viewBox="0 0 200 200">
          <circle cx="100" cy="100" r="82" fill="none" stroke="white" stroke-width="1.4" />
          <circle cx="100" cy="100" r="56" fill="none" stroke="white" stroke-width="1" stroke-dasharray="4 6" />
        </svg>

        <div class="relative z-10 flex items-center justify-between text-xs text-white/80">
          <span>{{ theme.cnName }} · {{ detail.groupName }}</span>
          <span>人群占比 {{ detail.rarity }}</span>
        </div>

        <div class="relative z-10 mt-4 flex flex-col-reverse items-center justify-between gap-4 sm:flex-row sm:items-end">
          <div class="flex-1 text-center sm:text-left">
            <div class="flex flex-wrap items-baseline justify-center gap-3 sm:justify-start">
              <h1 class="font-serif-cn text-4xl font-bold tracking-wide sm:text-5xl">{{ detail.typeCode }}</h1>
              <span class="font-serif-cn text-xl font-semibold">{{ detail.title }}</span>
            </div>
            <p class="font-serif-cn mt-2.5 text-sm tracking-wide text-white/90">
              「{{ detail.motto }}」
            </p>
            <p class="mt-3.5 text-sm leading-relaxed text-white/95">{{ detail.overview }}</p>
          </div>

          <div class="flex h-32 w-32 shrink-0 items-center justify-center rounded-3xl border border-white/25 bg-white/15 p-3 shadow-inner backdrop-blur-sm sm:h-36 sm:w-36">
            <img
              :src="detail.avatarUrl || getTypeAvatarUrl(detail.typeCode)"
              :alt="detail.typeCode"
              class="h-full w-full object-contain drop-shadow-md"
            />
          </div>
        </div>

        <div class="relative z-10 mt-4 flex flex-wrap gap-2">
          <span
            v-for="kw in detail.keywords"
            :key="kw"
            class="rounded-full border border-white/20 bg-white/12 px-3 py-1 text-xs font-medium backdrop-blur"
          >
            {{ kw }}
          </span>
        </div>
      </section>

      <!-- 全网公认代表人物与经典角色 -->
      <section class="gold-card mt-6 rounded-3xl p-6">
        <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
          <Award class="h-4 w-4 text-[#B23A43]" />
          <span>全网公认代表人物与经典角色</span>
        </h2>
        <p class="mt-1 text-xs text-[#7A7166]">以下真实名人与高人气影视/动漫角色常被视为 {{ detail.typeCode }} 的典型原型：</p>
        <div class="mt-3.5 flex flex-wrap gap-2">
          <span
            v-for="(c, idx) in detail.celebrityMatches"
            :key="c"
            class="inline-flex items-center gap-1.5 rounded-xl border border-[#DFC9A3] bg-[#FFFDF9] px-3 py-1.5 text-xs font-semibold text-[#3D3730] shadow-2xs"
          >
            <span class="font-mono text-[10px] text-[#B23A43]">0{{ idx + 1 }}</span>
            <span>{{ c }}</span>
          </span>
        </div>
      </section>

      <!-- 荣格四维功能栈 -->
      <section class="paper-card mt-6 rounded-3xl p-6">
        <div class="flex items-center justify-between gap-2">
          <h2 class="font-serif-cn flex items-center gap-2 text-base font-bold tracking-wide text-[#26231E]">
            <Sparkles class="h-4 w-4 text-[#B68D40]" />
            <span>荣格四维认知栈（{{ detail.functionStack.join(' → ') }}）</span>
          </h2>
          <button
            type="button"
            class="text-xs font-semibold text-[#56467A] hover:underline"
            @click="router.push('/functions')"
          >
            八维全览 →
          </button>
        </div>
        <div class="mt-4 grid gap-3 sm:grid-cols-2">
          <div
            v-for="fn in detail.functionStackDetails"
            :key="fn.code"
            class="group cursor-pointer rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-4 transition hover:border-[#CBBBA2] hover:bg-[#FFFDF9]"
            @click="router.push(`/functions?focus=${fn.code}`)"
          >
            <div class="flex items-center justify-between">
              <span class="font-serif-cn text-sm font-bold text-[#26231E] group-hover:text-[#56467A]">{{ fn.code }} · {{ fn.name }}</span>
              <span class="rounded-full px-2.5 py-0.5 text-[10px] font-semibold" :class="theme.badgeBg">{{ fn.role }}</span>
            </div>
            <div class="mt-1.5 text-xs font-semibold text-[#4A433B]">{{ fn.shortTitle }}</div>
            <p class="mt-1 text-xs leading-relaxed text-[#6E665C]">{{ fn.coreDrive }}</p>
            <div class="mt-2 text-[11px] font-medium text-[#56467A]">查看 {{ fn.code }} 详解 →</div>
          </div>
        </div>
      </section>

      <!-- 优势与盲点 -->
      <section class="mt-6 grid gap-5 sm:grid-cols-2">
        <div class="paper-card rounded-3xl p-5 sm:p-6">
          <h3 class="font-serif-cn flex items-center gap-1.5 text-sm font-bold text-[#2D6659]">
            <CheckCircle2 class="h-4 w-4 text-[#3B7A6B]" />
            <span>天赋所长</span>
          </h3>
          <ul class="mt-3 space-y-2 text-xs leading-relaxed text-[#4A433B]">
            <li v-for="(s, i) in detail.strengths" :key="i">• {{ s }}</li>
          </ul>
        </div>

        <div class="paper-card rounded-3xl p-5 sm:p-6">
          <h3 class="font-serif-cn flex items-center gap-1.5 text-sm font-bold text-[#964B35]">
            <AlertCircle class="h-4 w-4 text-[#C06045]" />
            <span>易耗盲区</span>
          </h3>
          <ul class="mt-3 space-y-2 text-xs leading-relaxed text-[#4A433B]">
            <li v-for="(b, i) in detail.blindSpots" :key="i">• {{ b }}</li>
          </ul>
        </div>
      </section>

      <!-- 职业与亲密关系 -->
      <section class="paper-card mt-6 space-y-4 rounded-3xl p-6">
        <div>
          <h3 class="font-serif-cn flex items-center gap-1.5 text-sm font-bold text-[#26231E]">
            <Briefcase class="h-4 w-4 text-[#3B7A6B]" />
            <span>契合事业方向</span>
          </h3>
          <div class="mt-2.5 flex flex-wrap gap-2">
            <span
              v-for="c in detail.recommendedCareers"
              :key="c"
              class="rounded-xl border border-[#EAE2D6] bg-[#FAF7F2] px-3 py-1 text-xs font-medium text-[#4A433B]"
            >
              {{ c }}
            </span>
          </div>
          <p class="mt-2.5 text-xs leading-relaxed text-[#59524A]">{{ detail.careerAdvice }}</p>
        </div>

        <div class="border-t border-[#EFE8DC] pt-4">
          <h3 class="font-serif-cn flex items-center gap-1.5 text-sm font-bold text-[#26231E]">
            <Heart class="h-4 w-4 text-[#C04851]" />
            <span>良缘共鸣人格（点击可跳转）</span>
          </h3>
          <div class="mt-2.5 flex flex-wrap gap-2">
            <button
              v-for="p in detail.idealPartners"
              :key="p"
              type="button"
              class="rounded-xl border border-[#E5C6C9] bg-[#FCF3F4] px-3 py-1 text-xs font-semibold text-[#B23A43] transition hover:bg-[#F8E4E6]"
              @click="router.push(`/types/${p}`)"
            >
              {{ p }} →
            </button>
          </div>
          <p class="mt-2.5 text-xs leading-relaxed text-[#59524A]">{{ detail.loveAdvice }}</p>
        </div>
      </section>

      <!-- 底部行动号召 -->
      <div class="mt-6 flex flex-col gap-3 sm:flex-row">
        <button
          type="button"
          class="flex flex-1 items-center justify-center gap-2 rounded-2xl bg-[#2D6659] py-3.5 text-sm font-semibold tracking-wide text-[#FFFDF9] shadow-sm transition hover:bg-[#235247]"
          @click="router.push('/quiz/pro_72')"
        >
          <span>测测我是否同为 {{ detail.typeCode }}（72 问八维版）</span>
          <ArrowRight class="h-4 w-4" />
        </button>
        <button
          type="button"
          class="flex-1 rounded-2xl border border-[#DFD6C7] bg-[#FFFDF9] py-3.5 text-sm font-semibold text-[#3D3730] transition hover:bg-[#F5EFE6]"
          @click="router.push('/quiz/quick_28')"
        >
          3 分钟极速版观心
        </button>
      </div>
    </template>
  </div>
</template>
