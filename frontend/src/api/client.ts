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

export interface PersonalityTierEvaluation {
  tierCode: 'Awakening' | 'Balanced' | 'Integrated' | string
  tierBadge: string
  tierSubtitle: string
  integrationIndex: number
  auxiliaryStrength: number
  inferiorBalance: number
  emotionalAnchor: number
  hasLoopRisk: boolean
  loopCode: string
  currentPortrait: string
  lowTierSnapshot: string
  highTierSnapshot: string
  nextStageHint: string
}

export interface AssessmentScores {
  dimensions: DimensionPercentage[]
  borderlineDimensions: string[]
  jungianFunctions: JungianFunctionScore[]
  functionStack: string[]
  atypicalFunction?: string | null
  tier?: PersonalityTierEvaluation | null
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
  bundlePriceCents: number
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
  | 'AttachmentDeepReport'
  | 'AiStrategistPack20'
  | 'AllAccessPass30Days'

export interface LoveLanguageScore {
  code: string
  name: string
  percent: number
  description: string
}

export interface AttachmentScores {
  anxietyScore: number
  avoidanceScore: number
  styleCode: string
  styleName: string
  styleSubtitle: string
  loveLanguages: LoveLanguageScore[]
}

export interface AttachmentReportPreview {
  shareCode: string
  nickname?: string | null
  createdAt: string
  isUnlocked: boolean
  unlockPriceCents: number
  passPriceCents: number
  linkedMbtiCode?: string | null
  linkedMbtiShareCode?: string | null
  scores: AttachmentScores
  freeSummary: string
  freeHighlights: string[]
  lockedChapters: ReportChapterPreview[]
  fullReport?: {
    crossHeadline: string
    chapters: ReportChapterContent[]
  } | null
}

export interface DailyMindCard {
  dateLabel: string
  typeBadge: string
  headline: string
  suitable: string
  avoid: string
  prescription: string
  quote: string
}

export interface StrategistAnalysis {
  subtext: string
  gentleReply: string
  boundaryReply: string
  playfulReply: string
  actionTip: string
  isFallback: boolean
  modelName: string
}

export interface StrategistState {
  myProfileSummary: string
  hasActivePass: boolean
  passExpiresAt?: string | null
  quotaTotal: number
  quotaUsed: number
  quotaRemaining: number
  packPriceCents: number
  passPriceCents: number
  friends: {
    inviteCode: string
    label: string
    mbti: string
    relationTag: string
  }[]
  history: {
    id: string
    opponentLabel?: string | null
    opponentMbti?: string | null
    scenario: string
    analysis?: StrategistAnalysis | null
    createdAt: string
  }[]
}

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
    tierBadge?: string | null
    integrationIndex?: number | null
  }[]
  compatibilities: {
    inviteCode: string
    isCompleted: boolean
    isUnlocked: boolean
    initiatorLabel: string
    partnerLabel?: string | null
    otherTypeCode?: string | null
    relationTag?: string | null
    overallScore: number
    relationArchetype: string
    createdAt: string
  }[]
  attachmentSessions?: {
    shareCode: string
    nickname?: string | null
    attachmentStyle: string
    styleName: string
    anxietyScore: number
    avoidanceScore: number
    primaryLoveLanguage: string
    isUnlocked: boolean
    createdAt: string
  }[]
  constellation?: {
    litTypes: { typeCode: string; count: number }[]
    litCount: number
    totalTypes: number
    missingRecommended: string[]
    completedFriendsCount: number
  }
  dailyCard?: DailyMindCard
  entitlements?: {
    hasActivePass: boolean
    passExpiresAt?: string | null
    remainingCoupleVouchers: number
    strategistRemaining: number
    boundAccountKey?: string | null
  }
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
  lowTierTitle?: string
  highTierTitle?: string
}

export interface CatalogTierComparison {
  loopCode: string
  gripCode: string
  lowTierTitle: string
  lowTierSummary: string
  lowTierSignals: string[]
  midTierTitle: string
  midTierSummary: string
  highTierTitle: string
  highTierSummary: string
  highTierSignals: string[]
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
  tierComparison?: CatalogTierComparison
}

export interface SiteConfig {
  icpNumber: string
  supportWeChat: string
  supportEmail: string
  pricing: {
    personalCents: number
    coupleCents: number
    bundleCents: number
    attachmentCents?: number
    strategistPackCents?: number
    pass30DaysCents?: number
  }
}

export interface RedeemCodeDto {
  id: string
  code: string
  productType: ProductTypeCode
  batchNote?: string | null
  isUsed: boolean
  usedTargetId?: string | null
  usedOrderNo?: string | null
  createdAt: string
  usedAt?: string | null
}

export interface SupportTicketDto {
  id: string
  orderNo?: string | null
  contact: string
  category: string
  content: string
  status: string
  adminNote?: string | null
  createdAt: string
  resolvedAt?: string | null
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
  funnelStats?: {
    eventName: string
    label: string
    uniqueVisitors: number
    totalEvents: number
  }[]
  channelStats?: {
    channel: string
    assessments: number
    paidOrders: number
    revenueCents: number
  }[]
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
    channel?: string | null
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

export function setVisitorToken(token: string): void {
  if (token && token.trim()) {
    localStorage.setItem(VISITOR_TOKEN_KEY, token.trim())
  }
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
    channel?: string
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
  getCoupleAiFollowUps: (inviteCode: string) =>
    request<AiFollowUpStatus>(`/api/compatibility/${encodeURIComponent(inviteCode)}/ai-followups`),
  askCoupleAiFollowUp: (inviteCode: string, question: string) =>
    request<{ item: AiFollowUpItem; remainingQuestions: number }>(
      `/api/compatibility/${encodeURIComponent(inviteCode)}/ai-followups`,
      { method: 'POST', body: JSON.stringify({ question }) }
    ),
  getOrderVouchers: () =>
    request<{ remainingCoupleVouchers: number }>('/api/orders/vouchers'),
  createOrder: (payload: {
    productType: ProductTypeCode
    targetId: string
    payChannel?: 'Mock' | 'WeChatH5' | 'WeChatNative' | 'Alipay'
    channel?: string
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
    }),
  getSiteConfig: () => request<SiteConfig>('/api/site/config'),
  trackEvent: (payload: { eventName: string; channel?: string; targetId?: string }) =>
    request<{ ok: boolean }>('/api/site/events', { method: 'POST', body: JSON.stringify(payload) }),
  createSupportTicket: (payload: { orderNo?: string; contact: string; category: string; content: string }) =>
    request<{ ticketId: string; message: string }>('/api/site/tickets', { method: 'POST', body: JSON.stringify(payload) }),
  redeemOrder: (payload: {
    code: string
    targetProductType: ProductTypeCode
    targetId: string
    channel?: string
  }) =>
    request<{
      orderNo: string
      status: string
      productType: ProductTypeCode
      targetId: string
      recoveryPin: string
      paidAt: string
    }>('/api/orders/redeem', { method: 'POST', body: JSON.stringify(payload) }),
  getAdminRedeemCodes: (adminKey: string) =>
    request<RedeemCodeDto[]>('/api/admin/redeem-codes', {
      headers: { 'X-Admin-Key': adminKey }
    }),
  generateAdminRedeemCodes: (
    adminKey: string,
    payload: { productType: ProductTypeCode; count: number; batchNote?: string }
  ) =>
    request<{ codes: string[] }>('/api/admin/redeem-codes/generate', {
      method: 'POST',
      headers: { 'X-Admin-Key': adminKey },
      body: JSON.stringify(payload)
    }),
  getAdminTickets: (adminKey: string) =>
    request<SupportTicketDto[]>('/api/admin/tickets', {
      headers: { 'X-Admin-Key': adminKey }
    }),
  resolveAdminTicket: (adminKey: string, id: string, adminNote?: string) =>
    request<{ ok: boolean }>(`/api/admin/tickets/${encodeURIComponent(id)}/resolve`, {
      method: 'POST',
      headers: { 'X-Admin-Key': adminKey },
      body: JSON.stringify({ adminNote })
    }),
  getPasskeyMe: () =>
    request<{ isBound: boolean; accountKey?: string | null; lastLoginAt?: string | null }>('/api/passkey/me'),
  bindPasskey: (accountKey: string, pin: string) =>
    request<{ primaryVisitorToken: string; accountKey: string; mergedCount: number; message: string }>(
      '/api/passkey/bind',
      { method: 'POST', body: JSON.stringify({ accountKey, pin }) }
    ),
  loginPasskey: (accountKey: string, pin: string) =>
    request<{ primaryVisitorToken: string; accountKey: string; mergedCount: number; message: string }>(
      '/api/passkey/login',
      { method: 'POST', body: JSON.stringify({ accountKey, pin }) }
    ),
  updateRelationTag: (inviteCode: string, relationTag?: string | null) =>
    request<{ inviteCode: string; relationTag?: string | null }>(
      `/api/compatibility/${encodeURIComponent(inviteCode)}/tag`,
      { method: 'PATCH', body: JSON.stringify({ relationTag }) }
    ),
  getAttachmentQuestions: () =>
    request<{
      code: string
      title: string
      subtitle: string
      estimatedMinutes: number
      questionCount: number
      questions: { id: number; tag: string; prompt: string }[]
    }>('/api/attachment/questions'),
  submitAttachment: (payload: {
    nickname?: string
    channel?: string
    answers: { questionId: number; value: number }[]
  }) =>
    request<{ shareCode: string; report: AttachmentReportPreview }>(
      '/api/attachment/submit',
      { method: 'POST', body: JSON.stringify(payload) }
    ),
  getAttachmentReport: (shareCode: string) =>
    request<AttachmentReportPreview>(`/api/attachment/${encodeURIComponent(shareCode)}`),
  getStrategistState: () => request<StrategistState>('/api/strategist/state'),
  analyzeChatScenario: (payload: { scenario: string; opponentLabel?: string; opponentMbti?: string }) =>
    request<{
      item: {
        id: string
        opponentLabel?: string | null
        opponentMbti?: string | null
        scenario: string
        analysis: StrategistAnalysis
        createdAt: string
      }
      quotaRemaining: number
    }>('/api/strategist/analyze', { method: 'POST', body: JSON.stringify(payload) })
}
