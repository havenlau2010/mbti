<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { RouterLink, RouterView } from 'vue-router'
import { BookOpen, ScrollText, Compass, LifeBuoy, MessageCircleHeart } from 'lucide-vue-next'
import { api, type SiteConfig } from './api/client'
import { captureChannelFromUrl } from './utils/tracking'
import SupportTicketModal from './components/SupportTicketModal.vue'

const siteConfig = ref<SiteConfig | null>(null)
const supportOpen = ref(false)

onMounted(async () => {
  captureChannelFromUrl()
  try {
    siteConfig.value = await api.getSiteConfig()
  } catch {
    // ignore
  }
})
</script>

<template>
  <div class="min-h-screen flex flex-col text-[#26231E]">
    <header class="sticky top-0 z-30 border-b border-[#EAE2D6]/90 bg-[#FAF7F2]/88 backdrop-blur-md">
      <div class="mx-auto flex h-15 max-w-4xl items-center justify-between px-4">
        <RouterLink to="/" class="flex items-center gap-2.5 group">
          <!-- 东方圆镜月相印章 SVG 标志 -->
          <span class="relative flex h-9 w-9 items-center justify-center rounded-full border border-[#D8CCB8] bg-[#FFFDF9] shadow-xs transition group-hover:border-[#B23A43]/50">
            <svg viewBox="0 0 36 36" class="h-6 w-6">
              <circle cx="18" cy="18" r="13" fill="none" stroke="#3B7A6B" stroke-width="1.4" />
              <path d="M18 7 A11 11 0 0 0 18 29 A8.2 11 0 0 1 18 7 Z" fill="#3B7A6B" opacity="0.85" />
              <circle cx="22.5" cy="14" r="2.2" fill="#C04851" />
            </svg>
          </span>
          <div class="leading-tight">
            <div class="flex items-center gap-1.5">
              <span class="font-serif-cn text-base font-bold tracking-wider text-[#26231E]">心镜</span>
              <span class="h-3 w-px bg-[#D8CCB8]" />
              <span class="text-[11px] font-medium tracking-widest text-[#7A7166]">观己 · 知人</span>
            </div>
            <div class="text-[10px] tracking-wide text-[#9C9286]">十六型人格 · 荣格八维 · 良缘合盘</div>
          </div>
        </RouterLink>

        <nav class="flex items-center gap-1.5 sm:gap-2">
          <RouterLink
            to="/types"
            class="flex items-center gap-1 rounded-full border border-[#E4DBCD] bg-[#FFFDF9] px-2.5 py-1.5 text-xs font-medium text-[#4A433B] transition hover:border-[#3B7A6B]/50 hover:text-[#2D6659] sm:px-3.5"
          >
            <BookOpen class="h-3.5 w-3.5 text-[#3B7A6B]" />
            <span>十六型</span>
          </RouterLink>
          <RouterLink
            to="/functions"
            class="flex items-center gap-1 rounded-full border border-[#E4DBCD] bg-[#FFFDF9] px-2.5 py-1.5 text-xs font-medium text-[#4A433B] transition hover:border-[#65548C]/50 hover:text-[#56467A] sm:px-3.5"
          >
            <Compass class="h-3.5 w-3.5 text-[#65548C]" />
            <span>荣格八维</span>
          </RouterLink>
          <RouterLink
            to="/strategist"
            class="flex items-center gap-1 rounded-full border border-[#E5C6C9] bg-[#FCF3F4] px-2.5 py-1.5 text-xs font-medium text-[#A3333C] transition hover:border-[#B23A43] sm:px-3.5"
          >
            <MessageCircleHeart class="h-3.5 w-3.5 text-[#B23A43]" />
            <span class="hidden sm:inline">心镜军师</span>
            <span class="sm:hidden">军师</span>
          </RouterLink>
          <RouterLink
            to="/records"
            class="flex items-center gap-1 rounded-full border border-[#E4DBCD] bg-[#FFFDF9] px-2.5 py-1.5 text-xs font-medium text-[#4A433B] transition hover:border-[#C04851]/45 hover:text-[#B23A43] sm:px-3.5"
          >
            <ScrollText class="h-3.5 w-3.5 text-[#B68D40]" />
            <span class="hidden sm:inline">卷宗·星图</span>
            <span class="sm:hidden">星图</span>
          </RouterLink>
        </nav>
      </div>
    </header>

    <main class="flex-1">
      <RouterView />
    </main>

    <footer class="mt-8 border-t border-[#EAE2D6] bg-[#F6F1E8]/70 py-7 text-center text-xs text-[#8C8378]">
      <div class="mx-auto flex max-w-4xl flex-col items-center justify-between gap-2 px-4 sm:flex-row">
        <span class="font-serif-cn tracking-widest text-[#6E665C]">「以心为镜，照见本真；和而不同，久处不厌」</span>
        <div class="flex flex-wrap items-center justify-center gap-3 text-[11px]">
          <span>仅供自我探索参考 · 非医疗诊断</span>
          <span class="text-[#D8CCB8]">|</span>
          <button
            type="button"
            class="inline-flex items-center gap-1 text-[#6E665C] transition hover:text-[#B23A43]"
            @click="supportOpen = true"
          >
            <LifeBuoy class="h-3 w-3" />
            <span>找回订单 / 售后客服</span>
          </button>
          <template v-if="siteConfig?.icpNumber">
            <span class="text-[#D8CCB8]">|</span>
            <a
              href="https://beian.miit.gov.cn/"
              target="_blank"
              rel="noopener noreferrer"
              class="text-[#9C9286] transition hover:text-[#4A433B]"
            >
              {{ siteConfig.icpNumber }}
            </a>
          </template>
          <span class="text-[#D8CCB8]">|</span>
          <RouterLink to="/admin" class="text-[#9C9286] transition hover:text-[#4A433B]">运营看板</RouterLink>
        </div>
      </div>
    </footer>

    <SupportTicketModal
      :open="supportOpen"
      :site-config="siteConfig"
      @close="supportOpen = false"
    />
  </div>
</template>
