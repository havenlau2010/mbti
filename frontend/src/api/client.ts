export interface QuestionnaireSummary {
  code: string
  title: string
  subtitle: string
  description: string
  estimatedMinutes: number
  questionCount: number
  includesJungianFunctions: boolean
}

export interface QuestionItem {
  id: number
  orderIndex: number
  scenarioTag?: string
  prompt: string
}

export interface QuestionnaireDetail extends QuestionnaireSummary {
  questions: QuestionItem[]
}

export interface DimensionPercentage {
  key: string
  leftLabel: string
  rightLabel: string
  leftCode: string
  rightCode: string
  leftPercent: number
  rightPercent: number
  dominantCode: string
  isBorderline: boolean
}

export interface JungianFunctionScore {
  code: string
  name: string
  role: string
  score: number
}

export interface AssessmentScores {
  dimensions: DimensionPercentage[]
  borderlineDimensions: string[]
  jungianFunctions: JungianFunctionScore[]
  functionStack: string[]
  atypicalFunction?: string | null
}

export interface TypeProfileSummary {
  typeCode: string
  fullTypeCode: string
  title: string
  group: 'NT' | 'NF' | 'SJ' | 'SP' | string
  groupName: string
  rarity: string
  motto: string
  overview: string
  keywords: string[]
  celebrityMatches: string[]
  primaryColor: string
}

export interface ReportChapterPreview {
  key: string
  title: string
  estimatedWords: number
  teaser: string
}

export interface ReportChapterContent {
  key: string
  title: string
  summary: string
  paragraphs: string[]
  actionTips: string[]
}

export interface PersonalReportFull {
  subtypeHeadline: string
  borderlineInsight: string
  chapters: ReportChapterContent[]
  recommendedCareers: string[]
  idealPartnerTypes: string[]
}

export interface PersonalReportPreview {
  shareCode: string
  nickname?: string | null
  questionnaireCode: string
  createdAt: string
  isUnlocked: boolean
  unlockPriceCents: number
  profile: TypeProfileSummary
  scores: AssessmentScores
  freeHighlights: string[]
  lockedChapters: ReportChapterPreview[]
  fullReport?: PersonalReportFull | null
}

export interface CompatibilityParticipant {
  shareCode: string
  nickname: string
  fullTypeCode: string
  title: string
  group: string
}

export interface CompatibilityFull {
  dynamicOverview: string
  chapters: ReportChapterContent[]
  conflictTriggers: string[]
  coolDownScripts: string[]
}

export interface InitiatorPairInfo {
  shareCode: string
  nickname: string
  fullTypeCode: string
  title: string
  group: string
  motto: string
  pairedCount: number
}

export interface CompatibilityPreview {
  inviteCode: string
  isCompleted: boolean
  isUnlocked: boolean
  unlockPriceCents: number
  createdAt: string
  completedAt?: string | null
  initiator: CompatibilityParticipant
  partner?: CompatibilityParticipant | null
  overallScore: number
  relationArchetype: string
  freeSummary: string
  freeSparkPoints: string[]
  lockedChapters: ReportChapterPreview[]
  fullReport?: CompatibilityFull | null
}

export type ProductTypeCode =
  | 'PersonalDeepReport'
  | 'CoupleCompatibilityReport'
  | 'PersonalPlusCoupleBundle'

export interface AiFollowUpItem {
  id: string
  question: string
  answer: string
  isFallback: boolean
  createdAt: string
}

export interface AiFollowUpStatus {
  customLetter: string
  letterIsFallback: boolean
  maxQuestions: number
  remainingQuestions: number
  history: AiFollowUpItem[]
}

export interface MyRecordsResponse {
  assessments: {
    shareCode: string
    nickname?: string | null
    questionnaireCode: string
    fullTypeCode: string
    title: string
    group: string
    isUnlocked: boolean
    createdAt: string
  }[]
  compatibilities: {
    inviteCode: string
    isCompleted: boolean
    isUnlocked: boolean
    initiatorLabel: string
    partnerLabel?: string | null
    overallScore: number
    relationArchetype: string
    createdAt: string
  }[]
  orders: {
    orderNo: string
    productType: ProductTypeCode
    targetId: string
    amountCents: number
    status: 'Pending' | 'Paid' | 'Refunded'
    recoveryPin: string
    createdAt: string
    paidAt?: string | null
  }[]
}

export interface CatalogTypeSummary {
  typeCode: string
  title: string
  group: 'NT' | 'NF' | 'SJ' | 'SP' | string
  groupName: string
  rarity: string
  motto: string
  primaryColor: string
  avatarUrl: string
  keywords: string[]
  celebrityMatches: string[]
  functionStack: string[]
}

export interface CatalogTypeDetail extends CatalogTypeSummary {
  overview: string
  celebrityMatches: string[]
  freeHighlights: string[]
  strengths: string[]
  blindSpots: string[]
  recommendedCareers: string[]
  idealPartners: string[]
  careerAdvice: string
  loveAdvice: string
  functionStackDetails: {
    code: string
    name: string
    role: string
    shortTitle: string
    coreDrive: string
  }[]
}

export interface AdminOverview {
  totalAssessments: number
  todayAssessments: number
  totalCompatibilities: number
  completedCompatibilities: number
  totalOrders: number
  paidOrders: number
  totalRevenueCents: number
  personalConversionRate: number
  compatConversionRate: number
  typeDistribution: {
    typeCode: string
    count: number
    percentage: number
  }[]
  questionnaireStats: {
    code: string
    title: string
    count: number
  }[]
  recentOrders: {
    orderNo: string
    productType: ProductTypeCode
    targetId: string
    amountCents: number
    status: 'Pending' | 'Paid' | 'Refunded'
    payChannel: string
    createdAt: string
    paidAt?: string | null
  }[]
  recentAssessments: {
    shareCode: string
    nickname?: string | null
    questionnaireCode: string
    fullTypeCode: string
    createdAt: string
  }[]
}

export interface CatalogFunctionTypeRef {
  typeCode: string
  title: string
  group: string
  avatarUrl: string
}

export interface CatalogFunctionItem {
  code: string
  name: string
  shortTitle: string
  coreDrive: string
  category: 'N' | 'T' | 'F' | 'S' | string
  categoryName: string
  attitudeCode: 'i' | 'e' | string
  attitude: string
  oppositeCode: string
  dominantDesc: string
  auxiliaryDesc: string
  inferiorDesc: string
  blindSpotDesc: string
  growthTip: string
  dominantTypes: CatalogFunctionTypeRef[]
  auxiliaryTypes: CatalogFunctionTypeRef[]
}

const VISITOR_TOKEN_KEY = 'mindprism_visitor_token'

export function getVisitorToken(): string {
  let token = localStorage.getItem(VISITOR_TOKEN_KEY)
  if (!token) {
    token = 'v_' + crypto.randomUUID().replace(/-/g, '').slice(0, 16)
    localStorage.setItem(VISITOR_TOKEN_KEY, token)
  }
  return token
}

async function request<T>(url: string, options: RequestInit = {}): Promise<T> {
  const res = await fetch(url, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      'X-Visitor-Token': getVisitorToken(),
      ...(options.headers || {})
    }
  })
  const data = await res.json().catch(() => ({}))
  if (!res.ok) {
    throw new Error((data as { message?: string }).message || `请求失败 (${res.status})`)
  }
  return data as T
}

export const api = {
  getQuestionnaires: () => request<QuestionnaireSummary[]>('/api/questionnaires'),
  getQuestionnaire: (code: string) => request<QuestionnaireDetail>(`/api/questionnaires/${encodeURIComponent(code)}`),
  submitAssessment: (payload: {
    questionnaireCode: string
    nickname?: string
    inviteCode?: string
    pairInitiatorShareCode?: string
    answers: { questionId: number; value: number }[]
  }) =>
    request<{ shareCode: string; completedInviteCode?: string | null; report: PersonalReportPreview }>(
      '/api/assessments',
      { method: 'POST', body: JSON.stringify(payload) }
    ),
  getAssessment: (shareCode: string) =>
    request<PersonalReportPreview>(`/api/assessments/${encodeURIComponent(shareCode)}`),
  getMyRecords: () => request<MyRecordsResponse>('/api/assessments/my'),
  getCompatibilityInitiator: (shareCode: string) =>
    request<InitiatorPairInfo>(`/api/compatibility/initiator/${encodeURIComponent(shareCode)}`),
  createCompatibilityInvite: (initiatorShareCode: string) =>
    request<{ inviteCode: string }>('/api/compatibility/invite', {
      method: 'POST',
      body: JSON.stringify({ initiatorShareCode })
    }),
  pairCompatibility: (payload: {
    inviteCode?: string
    initiatorShareCode?: string
    partnerShareCode: string
  }) =>
    request<CompatibilityPreview>('/api/compatibility/pair', {
      method: 'POST',
      body: JSON.stringify(payload)
    }),
  getCompatibility: (inviteCode: string) =>
    request<CompatibilityPreview>(`/api/compatibility/${encodeURIComponent(inviteCode)}`),
  getOrderVouchers: () =>
    request<{ remainingCoupleVouchers: number }>('/api/orders/vouchers'),
  createOrder: (payload: {
    productType: ProductTypeCode
    targetId: string
    payChannel?: 'Mock' | 'WeChatH5' | 'WeChatNative' | 'Alipay'
  }) =>
    request<{
      orderNo: string
      status: string
      amountCents: number
      recoveryPin?: string
      alreadyUnlocked: boolean
      redeemedWithVoucher?: boolean
      intent?: {
        payHint: string
        provider?: string
        supportsMockPay?: boolean
        codeUrl?: string | null
        h5Url?: string | null
      }
    }>('/api/orders', { method: 'POST', body: JSON.stringify(payload) }),
  getOrderStatus: (orderNo: string) =>
    request<{
      orderNo: string
      status: 'Pending' | 'Paid' | 'Refunded'
      productType: ProductTypeCode
      targetId: string
      amountCents: number
      recoveryPin?: string | null
      paidAt?: string | null
    }>(`/api/orders/${encodeURIComponent(orderNo)}/status`),
  getAiFollowUps: (shareCode: string) =>
    request<AiFollowUpStatus>(`/api/assessments/${encodeURIComponent(shareCode)}/ai-followups`),
  askAiFollowUp: (shareCode: string, question: string) =>
    request<{ item: AiFollowUpItem; remainingQuestions: number }>(
      `/api/assessments/${encodeURIComponent(shareCode)}/ai-followups`,
      { method: 'POST', body: JSON.stringify({ question }) }
    ),
  mockPayOrder: (orderNo: string) =>
    request<{
      orderNo: string
      status: string
      productType: ProductTypeCode
      targetId: string
      recoveryPin: string
      paidAt: string
    }>(`/api/orders/${encodeURIComponent(orderNo)}/mock-pay`, { method: 'POST' }),
  recoverOrder: (orderNo: string, recoveryPin: string) =>
    request<{
      orderNo: string
      productType: ProductTypeCode
      targetId: string
      message: string
    }>('/api/orders/recover', { method: 'POST', body: JSON.stringify({ orderNo, recoveryPin }) }),
  getCatalogTypes: () => request<CatalogTypeSummary[]>('/api/catalog/types'),
  getCatalogTypeDetail: (typeCode: string) =>
    request<CatalogTypeDetail>(`/api/catalog/types/${encodeURIComponent(typeCode)}`),
  getCatalogFunctions: () => request<CatalogFunctionItem[]>('/api/catalog/functions'),
  getAdminOverview: (adminKey: string) =>
    request<AdminOverview>('/api/admin/overview', {
      headers: { 'X-Admin-Key': adminKey }
    })
}
