<script setup lang="ts">
import { computed, nextTick, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Compass, ChevronDown, ChevronUp, Sparkles, ArrowRight } from 'lucide-vue-next'
import { api, type CatalogFunctionItem } from '../api/client'
import { getGroupTheme } from '../utils/theme'

const route = useRoute()
const router = useRouter()

const functions = ref<CatalogFunctionItem[]>([])
const loading = ref(true)
const errorMsg = ref('')

const activeCategory = ref<string>('ALL')
const activeAttitude = ref<string>('ALL')
const expandedMap = ref<Record<string, boolean>>({})

const categoryTabs = [
  { key: 'ALL', label: '全部八维' },
  { key: 'N', label: '直觉 · N' },
  { key: 'T', label: '思维 · T' },
  { key: 'F', label: '情感 · F' },
  { key: 'S', label: '感觉 · S' }
]

const attitudeTabs = [
  { key: 'ALL', label: '内外皆览' },
  { key: 'i', label: '内倾 (i)' },
  { key: 'e', label: '外倾 (e)' }
]

const categoryStyleMap: Record<string, { badge: string; bar: string; accent: string }> = {
  N: {
    badge: 'bg-[#E7F2EE] text-[#2D6659] border border-[#CBE1DA]',
    bar: '#3B7A6B',
    accent: 'text-[#2D6659]'
  },
  T: {
    badge: 'bg-[#EFEBF6] text-[#56467A] border border-[#DCD4EA]',
    bar: '#65548C',
    accent: 'text-[#56467A]'
  },
  F: {
    badge: 'bg-[#FCF2F3] text-[#B23A43] border border-[#E5C6C9]',
    bar: '#B23A43',
    accent: 'text-[#B23A43]'
  },
  S: {
    badge: 'bg-[#F8EAE5] text-[#A64B32] border border-[#EBD0C6]',
    bar: '#C06045',
    accent: 'text-[#A64B32]'
  }
}

function getCategoryStyle(cat: string) {
  return categoryStyleMap[cat] || categoryStyleMap.N
}

function toggleExpand(code: string) {
  expandedMap.value[code] = !expandedMap.value[code]
}

onMounted(async () => {
  try {
    functions.value = await api.getCatalogFunctions()
    const focusCode = route.query.focus ? String(route.query.focus) : ''
    if (focusCode) {
      const matched = functions.value.find(
        (f) => f.code.toLowerCase() === focusCode.toLowerCase()
      )
      if (matched) {
        expandedMap.value[matched.code] = true
        await nextTick()
        const el = document.getElementById(`fn-${matched.code}`)
        el?.scrollIntoView({ behavior: 'smooth', block: 'center' })
      }
    } else if (functions.value.length > 0) {
      expandedMap.value[functions.value[0].code] = true
    }
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载荣格八维图典失败'
  } finally {
    loading.value = false
  }
})

const filteredFunctions = computed(() => {
  return functions.value.filter((f) => {
    const matchCat = activeCategory.value === 'ALL' || f.category === activeCategory.value
    const matchAtt = activeAttitude.value === 'ALL' || f.attitudeCode === activeAttitude.value
    return matchCat && matchAtt
  })
})
</script>

<template>
  <div class="mx-auto max-w-4xl px-4 py-6 sm:py-10">
    <!-- 顶部东方意境科普头图 -->
    <section class="mist-hero rounded-3xl p-6 sm:p-8">
      <div class="seal-badge rounded-full px-3 py-0.5 text-[11px] font-semibold">
        <Compass class="h-3.5 w-3.5" />
        <span>心镜 · 荣格八维认知图典</span>
      </div>
      <h1 class="font-serif-cn mt-3 text-2xl font-bold tracking-wide text-[#26231E] sm:text-3xl">
        超越四个字母，看懂大脑运行的八重底层密码
      </h1>
      <p class="mt-2 text-xs leading-relaxed text-[#59524A] sm:text-sm">
        瑞士心理学家卡尔·荣格提出：每个人格类型背后，都是四项心理功能与「内倾 / 外倾」能量流向的精密排序。
      </p>

      <div class="mt-5 grid gap-3 sm:grid-cols-3">
        <div class="rounded-2xl border border-[#E6DDD0] bg-[#FFFDF9]/85 p-3.5">
          <div class="font-serif-cn text-xs font-bold text-[#2D6659]">感知功能（N / S）</div>
          <p class="mt-1 text-[11px] leading-relaxed text-[#6E665C]">
            决定你如何「采集世界信息」：直觉（N）捕捉规律与脑洞，实感（S）锚定细节与体感。
          </p>
        </div>
        <div class="rounded-2xl border border-[#E6DDD0] bg-[#FFFDF9]/85 p-3.5">
          <div class="font-serif-cn text-xs font-bold text-[#56467A]">判断功能（T / F）</div>
          <p class="mt-1 text-[11px] leading-relaxed text-[#6E665C]">
            决定你如何「做出选择判断」：思维（T）衡量逻辑与效率，情感（F）衡量价值与共情。
          </p>
        </div>
        <div class="rounded-2xl border border-[#E6DDD0] bg-[#FFFDF9]/85 p-3.5">
          <div class="font-serif-cn text-xs font-bold text-[#B23A43]">内倾（i）与外倾（e）</div>
          <p class="mt-1 text-[11px] leading-relaxed text-[#6E665C]">
            i 指向内在精神世界与深度沉淀；e 指向外部客观环境与实时交互。
          </p>
        </div>
      </div>
    </section>

    <!-- 筛选栏 -->
    <section class="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
      <div class="flex flex-wrap gap-1.5">
        <button
          v-for="tab in categoryTabs"
          :key="tab.key"
          type="button"
          class="rounded-full px-3.5 py-1.5 text-xs font-semibold transition"
          :class="
            activeCategory === tab.key
              ? 'bg-[#26231E] text-[#FFFDF9] shadow-2xs'
              : 'border border-[#E4DBCD] bg-[#FFFDF9] text-[#59524A] hover:bg-[#F5EFE6]'
          "
          @click="activeCategory = tab.key"
        >
          {{ tab.label }}
        </button>
      </div>

      <div class="flex gap-1.5">
        <button
          v-for="att in attitudeTabs"
          :key="att.key"
          type="button"
          class="rounded-full px-3 py-1.5 text-xs font-medium transition"
          :class="
            activeAttitude === att.key
              ? 'border border-[#B23A43]/40 bg-[#FCF2F3] text-[#B23A43] font-semibold'
              : 'border border-[#E4DBCD] bg-[#FFFDF9] text-[#6E665C] hover:bg-[#F5EFE6]'
          "
          @click="activeAttitude = att.key"
        >
          {{ att.label }}
        </button>
      </div>
    </section>

    <div v-if="loading" class="mt-6 space-y-4">
      <div v-for="n in 4" :key="n" class="h-44 animate-pulse rounded-3xl bg-[#EFE9DE]" />
    </div>

    <div v-else-if="errorMsg" class="mt-6 rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-5 text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <!-- 八维功能卡片列表 -->
    <div v-else class="mt-6 space-y-5">
      <article
        v-for="fn in filteredFunctions"
        :id="`fn-${fn.code}`"
        :key="fn.code"
        class="paper-card overflow-hidden rounded-3xl p-5 sm:p-6 transition"
      >
        <div class="flex flex-col justify-between gap-4 sm:flex-row sm:items-start">
          <div>
            <div class="flex flex-wrap items-center gap-2">
              <span class="rounded-lg px-2.5 py-0.5 text-xs font-bold" :class="getCategoryStyle(fn.category).badge">
                {{ fn.categoryName }}
              </span>
              <span class="rounded-full border border-[#E4DBCD] bg-[#FAF7F2] px-2.5 py-0.5 text-[11px] text-[#6E665C]">
                {{ fn.attitude }}
              </span>
              <span class="text-[11px] text-[#9C9286]">对立轴：{{ fn.oppositeCode }}</span>
            </div>

            <div class="mt-3 flex items-baseline gap-3">
              <h2 class="font-serif-cn text-3xl font-bold tracking-wide" :class="getCategoryStyle(fn.category).accent">
                {{ fn.code }}
              </h2>
              <span class="font-serif-cn text-lg font-bold text-[#26231E]">{{ fn.name }}</span>
              <span class="text-xs font-medium text-[#7A7166]">· {{ fn.shortTitle }}</span>
            </div>

            <p class="mt-2 text-sm leading-relaxed text-[#4A433B]">
              核心驱动：{{ fn.coreDrive }}
            </p>
          </div>

          <button
            type="button"
            class="inline-flex shrink-0 items-center justify-center gap-1 rounded-xl border border-[#DFD6C7] bg-[#FAF7F2] px-3.5 py-2 text-xs font-semibold text-[#4A433B] transition hover:bg-[#EFE8DC]"
            @click="toggleExpand(fn.code)"
          >
            <span>{{ expandedMap[fn.code] ? '收起四重位阶精解' : '展开四重位阶精解' }}</span>
            <ChevronUp v-if="expandedMap[fn.code]" class="h-3.5 w-3.5" />
            <ChevronDown v-else class="h-3.5 w-3.5" />
          </button>
        </div>

        <!-- 主导与辅助人格双向联动 -->
        <div class="mt-4 grid gap-3 border-t border-[#EFE8DC] pt-4 sm:grid-cols-2">
          <div>
            <div class="text-[11px] font-semibold text-[#8C8378]">主导位代表人格（第一位）</div>
            <div class="mt-2 flex flex-wrap gap-2">
              <button
                v-for="t in fn.dominantTypes"
                :key="'dom-' + t.typeCode"
                type="button"
                class="inline-flex items-center gap-1.5 rounded-xl border border-[#EAE2D6] bg-[#FAF7F2] px-2.5 py-1.5 text-xs font-semibold text-[#26231E] transition hover:border-[#CBBBA2] hover:bg-[#FFFDF9]"
                @click="router.push(`/types/${t.typeCode}`)"
              >
                <img :src="t.avatarUrl" :alt="t.typeCode" class="h-5 w-5 object-contain" />
                <span class="rounded px-1.5 py-0.5 text-[10px]" :class="getGroupTheme(t.group).badgeBg">{{ t.typeCode }}</span>
                <span>{{ t.title }}</span>
              </button>
            </div>
          </div>

          <div>
            <div class="text-[11px] font-semibold text-[#8C8378]">辅助位代表人格（第二位）</div>
            <div class="mt-2 flex flex-wrap gap-2">
              <button
                v-for="t in fn.auxiliaryTypes"
                :key="'aux-' + t.typeCode"
                type="button"
                class="inline-flex items-center gap-1.5 rounded-xl border border-[#EAE2D6] bg-[#FAF7F2] px-2.5 py-1.5 text-xs font-semibold text-[#26231E] transition hover:border-[#CBBBA2] hover:bg-[#FFFDF9]"
                @click="router.push(`/types/${t.typeCode}`)"
              >
                <img :src="t.avatarUrl" :alt="t.typeCode" class="h-5 w-5 object-contain" />
                <span class="rounded px-1.5 py-0.5 text-[10px]" :class="getGroupTheme(t.group).badgeBg">{{ t.typeCode }}</span>
                <span>{{ t.title }}</span>
              </button>
            </div>
          </div>
        </div>

        <!-- 展开区：四重位阶精解与修炼处方 -->
        <div v-if="expandedMap[fn.code]" class="mt-4 space-y-3 border-t border-[#EFE8DC] pt-4">
          <div class="grid gap-3 sm:grid-cols-2">
            <div class="rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-3.5">
              <div class="font-serif-cn text-xs font-bold text-[#2D6659]">第一位 · 主导态（Hero）</div>
              <p class="mt-1.5 text-xs leading-relaxed text-[#4A433B]">{{ fn.dominantDesc }}</p>
            </div>
            <div class="rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-3.5">
              <div class="font-serif-cn text-xs font-bold text-[#355C7D]">第二位 · 辅助态（Parent）</div>
              <p class="mt-1.5 text-xs leading-relaxed text-[#4A433B]">{{ fn.auxiliaryDesc }}</p>
            </div>
            <div class="rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-3.5">
              <div class="font-serif-cn text-xs font-bold text-[#8C6223]">第四位 · 劣势态（Inferior）</div>
              <p class="mt-1.5 text-xs leading-relaxed text-[#4A433B]">{{ fn.inferiorDesc }}</p>
            </div>
            <div class="rounded-2xl border border-[#E8D5D7] bg-[#FCF4F4] p-3.5">
              <div class="font-serif-cn text-xs font-bold text-[#B23A43]">第七位 · 盲点警示（Trickster）</div>
              <p class="mt-1.5 text-xs leading-relaxed text-[#4A433B]">{{ fn.blindSpotDesc }}</p>
            </div>
          </div>

          <div class="gold-card rounded-2xl p-4">
            <div class="flex items-center gap-1.5 text-xs font-bold text-[#8C6223]">
              <Sparkles class="h-3.5 w-3.5 text-[#B68D40]" />
              <span class="font-serif-cn tracking-wide">知行修炼处方笺</span>
            </div>
            <p class="mt-1.5 text-xs leading-relaxed text-[#4A433B]">{{ fn.growthTip }}</p>
          </div>
        </div>
      </article>
    </div>

    <!-- 底部行动号召 -->
    <section class="gold-card mt-8 flex flex-col items-center justify-between gap-4 rounded-3xl p-6 sm:flex-row">
      <div>
        <h3 class="font-serif-cn text-base font-bold text-[#26231E]">想知道你的八维得分排序与非典型高分功能吗？</h3>
        <p class="mt-1 text-xs text-[#6E665C]">体验「卷贰 · 72 问专业荣格八维版」，免费获取完整八维雷达图。</p>
      </div>
      <button
        type="button"
        class="inline-flex shrink-0 items-center gap-2 rounded-xl bg-[#2D6659] px-5 py-3 text-xs font-semibold tracking-wide text-[#FFFDF9] shadow-sm transition hover:bg-[#235247]"
        @click="router.push('/quiz/pro_72')"
      >
        <span>即刻测出我的八维图谱</span>
        <ArrowRight class="h-4 w-4" />
      </button>
    </section>
  </div>
</template>
