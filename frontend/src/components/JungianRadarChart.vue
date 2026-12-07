<script setup lang="ts">
import { computed } from 'vue'
import type { JungianFunctionScore } from '../api/client'

const props = defineProps<{
  functions: JungianFunctionScore[]
  accentHex?: string
}>()

const orderedMeta = [
  { code: 'Ni', cn: '内直' },
  { code: 'Ne', cn: '外直' },
  { code: 'Ti', cn: '内思' },
  { code: 'Te', cn: '外思' },
  { code: 'Fi', cn: '内情' },
  { code: 'Fe', cn: '外情' },
  { code: 'Si', cn: '内感' },
  { code: 'Se', cn: '外感' }
]

const points = computed(() => {
  const cx = 145
  const cy = 145
  const maxR = 88
  const scoreMap = new Map(props.functions.map((f) => [f.code, f.score]))

  return orderedMeta.map((item, idx) => {
    const angle = (Math.PI * 2 * idx) / orderedMeta.length - Math.PI / 2
    const score = scoreMap.get(item.code) ?? 50
    const r = (score / 100) * maxR
    return {
      code: item.code,
      cn: item.cn,
      score,
      x: cx + r * Math.cos(angle),
      y: cy + r * Math.sin(angle),
      labelX: cx + (maxR + 27) * Math.cos(angle),
      labelY: cy + (maxR + 27) * Math.sin(angle),
      axisX: cx + maxR * Math.cos(angle),
      axisY: cy + maxR * Math.sin(angle)
    }
  })
})

const polygonPoints = computed(() =>
  points.value.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' ')
)

const gridRings = [0.25, 0.5, 0.75, 1].map((ratio) => {
  const cx = 145
  const cy = 145
  const r = 88 * ratio
  return orderedMeta
    .map((_, idx) => {
      const angle = (Math.PI * 2 * idx) / orderedMeta.length - Math.PI / 2
      return `${(cx + r * Math.cos(angle)).toFixed(1)},${(cy + r * Math.sin(angle)).toFixed(1)}`
    })
    .join(' ')
})
</script>

<template>
  <div class="flex flex-col items-center">
    <svg viewBox="0 0 290 290" class="w-full max-w-[285px] select-none">
      <!-- 宣纸石色八角网格 -->
      <polygon
        v-for="(ring, i) in gridRings"
        :key="i"
        :points="ring"
        fill="none"
        stroke="#E6DFD3"
        stroke-width="1"
      />
      <!-- 轴线 -->
      <line
        v-for="p in points"
        :key="'axis-' + p.code"
        x1="145"
        y1="145"
        :x2="p.axisX"
        :y2="p.axisY"
        stroke="#EAE2D6"
        stroke-width="1"
      />
      <!-- 数据多边形 -->
      <polygon
        :points="polygonPoints"
        :fill="accentHex || '#3B7A6B'"
        fill-opacity="0.18"
        :stroke="accentHex || '#3B7A6B'"
        stroke-width="2.2"
        stroke-linejoin="round"
      />
      <!-- 顶点 -->
      <circle
        v-for="p in points"
        :key="'dot-' + p.code"
        :cx="p.x"
        :cy="p.y"
        r="3.4"
        :fill="accentHex || '#3B7A6B'"
        stroke="#FFFDF9"
        stroke-width="1.5"
      />
      <!-- 中文+代码双行标签 -->
      <g v-for="p in points" :key="'lbl-' + p.code">
        <text
          :x="p.labelX"
          :y="p.labelY - 4"
          text-anchor="middle"
          dominant-baseline="middle"
          class="fill-[#3D3730] text-[10.5px] font-bold"
        >
          {{ p.code }} {{ p.cn }}
        </text>
        <text
          :x="p.labelX"
          :y="p.labelY + 9"
          text-anchor="middle"
          dominant-baseline="middle"
          class="fill-[#8C8378] text-[9.5px] font-medium"
        >
          {{ p.score }}
        </text>
      </g>
    </svg>
  </div>
</template>
