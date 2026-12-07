export interface GroupTheme {
  cnName: string
  gradient: string
  softBg: string
  badgeBg: string
  text: string
  border: string
  accentHex: string
  posterBg: string
  posterAccent: string
}

/**
 * 中国传统四色人格美学体系：
 * NT - 暮山紫（理性洞见）
 * NF - 天青竹（温润共情）
 * SJ - 霁青蓝（沉稳守正）
 * SP - 丹霞珀（明快自在）
 */
const THEMES: Record<string, GroupTheme> = {
  NT: {
    cnName: '暮山紫 · 洞见',
    gradient: 'from-[#524373] via-[#65548C] to-[#3E3559]',
    softBg: 'bg-[#F4F1F8]',
    badgeBg: 'bg-[#EFEBF6] text-[#56467A] border border-[#DCD4EA]',
    text: 'text-[#56467A]',
    border: 'border-[#DED7EB]',
    accentHex: '#65548C',
    posterBg: 'linear-gradient(160deg, #433660 0%, #5E4D84 52%, #352C4D 100%)',
    posterAccent: '#56467A'
  },
  NF: {
    cnName: '天青竹 · 共情',
    gradient: 'from-[#2F685B] via-[#3D7D6E] to-[#265349]',
    softBg: 'bg-[#EEF5F3]',
    badgeBg: 'bg-[#E7F2EE] text-[#2D6659] border border-[#CBE1DA]',
    text: 'text-[#2D6659]',
    border: 'border-[#CFE3DC]',
    accentHex: '#3B7A6B',
    posterBg: 'linear-gradient(160deg, #255248 0%, #3B7A6B 52%, #1E423A 100%)',
    posterAccent: '#2D6659'
  },
  SJ: {
    cnName: '霁青蓝 · 守正',
    gradient: 'from-[#2E506E] via-[#3B6487] to-[#233E57]',
    softBg: 'bg-[#EFF4F8]',
    badgeBg: 'bg-[#E8F0F6] text-[#2C4E6B] border border-[#CBDCE9]',
    text: 'text-[#2C4E6B]',
    border: 'border-[#D0DFEB]',
    accentHex: '#355C7D',
    posterBg: 'linear-gradient(160deg, #223D54 0%, #355C7D 52%, #1B3144 100%)',
    posterAccent: '#2C4E6B'
  },
  SP: {
    cnName: '丹霞珀 · 自在',
    gradient: 'from-[#AD543B] via-[#C4664B] to-[#8F422D]',
    softBg: 'bg-[#FAF1EE]',
    badgeBg: 'bg-[#F8EAE5] text-[#A64B32] border border-[#EBD0C6]',
    text: 'text-[#A64B32]',
    border: 'border-[#ECD3C9]',
    accentHex: '#C06045',
    posterBg: 'linear-gradient(160deg, #8C412B 0%, #BF6045 52%, #6E3221 100%)',
    posterAccent: '#A64B32'
  }
}

export function getGroupTheme(group?: string): GroupTheme {
  return THEMES[group?.toUpperCase() || 'NT'] || THEMES.NT
}

export function formatYuan(cents: number): string {
  return `¥${(cents / 100).toFixed(2).replace(/\.00$/, '')}`
}

export function getTypeAvatarUrl(typeCode?: string): string {
  const code = (typeCode || 'infj').slice(0, 4).toLowerCase()
  return `/avatars/${code}.svg`
}
