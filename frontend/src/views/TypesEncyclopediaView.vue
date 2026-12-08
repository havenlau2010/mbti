<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { Search, BookOpen, ArrowRight, Users } from 'lucide-vue-next'
import { api, type CatalogTypeSummary } from '../api/client'
import { getGroupTheme, getTypeAvatarUrl } from '../utils/theme'

const router = useRouter()
const types = ref<CatalogTypeSummary[]>([])
const loading = ref(true)
const errorMsg = ref('')
const activeGroup = ref<string>('ALL')
const searchQuery = ref('')

const groupTabs = [
  { key: 'ALL', label: '全部十六型' },
  { key: 'NT', label: '暮山紫 · NT 理性' },
  { key: 'NF', label: '天青竹 · NF 共情' },
  { key: 'SJ', label: '霁青蓝 · SJ 守正' },
  { key: 'SP', label: '丹霞珀 · SP 自在' }
]

onMounted(async () => {
  try {
    types.value = await api.getCatalogTypes()
  } catch (err) {
    errorMsg.value = err instanceof Error ? err.message : '加载十六型图鉴失败'
  } finally {
    loading.value = false
  }
})

const filteredTypes = computed(() => {
  const q = searchQuery.value.trim().toLowerCase()
  return types.value.filter((t) => {
    const matchGroup = activeGroup.value === 'ALL' || t.group === activeGroup.value
    if (!matchGroup) return false
    if (!q) return true
    return (
      t.typeCode.toLowerCase().includes(q) ||
      t.title.toLowerCase().includes(q) ||
      (t.lowTierTitle || '').toLowerCase().includes(q) ||
      (t.highTierTitle || '').toLowerCase().includes(q) ||
      t.keywords.some((k) => k.toLowerCase().includes(q)) ||
      (t.celebrityMatches || []).some((c) => c.toLowerCase().includes(q))
    )
  })
})
</script>

<template>
  <div class="mx-auto max-w-4xl px-4 py-6 sm:py-10">
    <section class="mist-hero rounded-3xl p-6 sm:p-8">
      <div class="seal-badge rounded-full px-3 py-0.5 text-[11px] font-semibold">
        <BookOpen class="h-3.5 w-3.5" />
        <span>心镜 · 十六型人格博物志</span>
      </div>
      <h1 class="font-serif-cn mt-3 text-2xl font-bold tracking-wide text-[#26231E] sm:text-3xl">
        世间性情各异，皆有其章法与光亮
      </h1>
      <p class="mt-1.5 text-xs leading-relaxed text-[#6E665C] sm:text-sm">
        按四大传统色阵营翻阅十六种人格原型，洞察其荣格四维认知栈、天赋所长与良缘归属。
      </p>
    </section>

    <!-- 筛选与搜索栏 -->
    <section class="mt-6 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
      <div class="flex flex-wrap gap-1.5">
        <button
          v-for="tab in groupTabs"
          :key="tab.key"
          type="button"
          class="rounded-full px-3.5 py-1.5 text-xs font-semibold transition"
          :class="
            activeGroup === tab.key
              ? 'bg-[#26231E] text-[#FFFDF9] shadow-2xs'
              : 'border border-[#E4DBCD] bg-[#FFFDF9] text-[#59524A] hover:bg-[#F5EFE6]'
          "
          @click="activeGroup = tab.key"
        >
          {{ tab.label }}
        </button>
      </div>

      <div class="relative w-full sm:w-60">
        <Search class="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-[#9C9286]" />
        <input
          v-model="searchQuery"
          type="text"
          placeholder="搜索代码、雅号或名人角色..."
          class="w-full rounded-full border border-[#DFD6C7] bg-[#FFFDF9] py-2 pl-8 pr-4 text-xs text-[#26231E] placeholder-[#ACA397] outline-none focus:border-[#3B7A6B]"
        />
      </div>
    </section>

    <div v-if="loading" class="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <div v-for="n in 6" :key="n" class="h-44 animate-pulse rounded-2xl bg-[#EFE9DE]" />
    </div>

    <div v-else-if="errorMsg" class="mt-6 rounded-2xl border border-[#E6B8B8] bg-[#FDF2F2] p-5 text-sm text-[#A8383B]">
      {{ errorMsg }}
    </div>

    <div v-else class="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      <div
        v-for="t in filteredTypes"
        :key="t.typeCode"
        class="paper-card group flex cursor-pointer flex-col justify-between rounded-2xl p-5 transition hover:-translate-y-0.5 hover:border-[#CBBBA2]"
        @click="router.push(`/types/${t.typeCode}`)"
      >
        <div>
          <div class="flex items-start justify-between gap-2">
            <div>
              <div class="flex items-center gap-2">
                <span class="rounded-lg px-2.5 py-0.5 text-xs font-bold" :class="getGroupTheme(t.group).badgeBg">
                  {{ t.typeCode }}
                </span>
                <span class="text-[11px] text-[#9C9286]">{{ t.rarity }}</span>
              </div>
              <h2 class="font-serif-cn mt-2.5 text-lg font-bold tracking-wide text-[#26231E] transition group-hover:text-[#2D6659]">
                {{ t.title }}
              </h2>
            </div>

            <div class="flex h-16 w-16 shrink-0 items-center justify-center rounded-2xl border border-[#EAE2D6] bg-[#FAF7F2] p-1.5 transition group-hover:scale-105">
              <img
                :src="t.avatarUrl || getTypeAvatarUrl(t.typeCode)"
                :alt="t.typeCode"
                class="h-full w-full object-contain"
              />
            </div>
          </div>

          <p class="mt-2 line-clamp-2 text-xs leading-relaxed text-[#6E665C]">
            「{{ t.motto }}」
          </p>

          <!-- 低阶 vs 高阶一句话标签预览 -->
          <div v-if="t.lowTierTitle && t.highTierTitle" class="mt-2.5 space-y-1 text-[10.5px]">
            <div class="truncate rounded-lg bg-[#FDF5F0] px-2 py-1 text-[#9A4B31]">
              <span class="font-semibold">低阶：</span>{{ t.lowTierTitle.split('·').pop()?.trim() }}
            </div>
            <div class="truncate rounded-lg bg-[#F1F8F5] px-2 py-1 text-[#265E50]">
              <span class="font-semibold">高阶：</span>{{ t.highTierTitle.split('·').pop()?.trim() }}
            </div>
          </div>

          <!-- 公认代表人物标注 -->
          <div v-if="t.celebrityMatches?.length" class="mt-3 rounded-xl border border-[#EFE8DC] bg-[#FAF7F2] px-2.5 py-2">
            <div class="flex items-center gap-1 text-[10px] font-semibold text-[#8C8378]">
              <Users class="h-3 w-3 text-[#C04851]" />
              <span>代表人物</span>
            </div>
            <div class="mt-1 line-clamp-1 text-[11px] font-medium text-[#4A433B]">
              {{ t.celebrityMatches.slice(0, 3).join(' · ') }}
            </div>
          </div>
        </div>

        <div class="mt-4 flex items-center justify-between border-t border-[#EFE8DC] pt-3 text-[11px] font-medium text-[#8C8378]">
          <span>{{ t.functionStack.join(' · ') }}</span>
          <span class="flex items-center gap-0.5 font-semibold text-[#2D6659] transition group-hover:translate-x-0.5">
            展阅 <ArrowRight class="h-3 w-3" />
          </span>
        </div>
      </div>
    </div>
  </div>
</template>
