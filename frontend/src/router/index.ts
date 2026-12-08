import { createRouter, createWebHistory } from 'vue-router'
import HomeView from '../views/HomeView.vue'
import QuizView from '../views/QuizView.vue'
import ResultView from '../views/ResultView.vue'
import CompatibilityView from '../views/CompatibilityView.vue'
import PairInviteView from '../views/PairInviteView.vue'
import MyRecordsView from '../views/MyRecordsView.vue'
import TypesEncyclopediaView from '../views/TypesEncyclopediaView.vue'
import TypeDetailView from '../views/TypeDetailView.vue'
import FunctionsEncyclopediaView from '../views/FunctionsEncyclopediaView.vue'
import AdminDashboardView from '../views/AdminDashboardView.vue'
import AttachmentQuizView from '../views/AttachmentQuizView.vue'
import AttachmentResultView from '../views/AttachmentResultView.vue'
import StrategistView from '../views/StrategistView.vue'

const router = createRouter({
  history: createWebHistory(),
  scrollBehavior: () => ({ top: 0 }),
  routes: [
    { path: '/', name: 'home', component: HomeView },
    { path: '/quiz/:code', name: 'quiz', component: QuizView },
    { path: '/result/:shareCode', name: 'result', component: ResultView },
    { path: '/pair/:shareCode', name: 'pair-invite', component: PairInviteView },
    { path: '/compatibility/:inviteCode', name: 'compatibility', component: CompatibilityView },
    { path: '/records', name: 'records', component: MyRecordsView },
    { path: '/types', name: 'types', component: TypesEncyclopediaView },
    { path: '/types/:typeCode', name: 'type-detail', component: TypeDetailView },
    { path: '/functions', name: 'functions', component: FunctionsEncyclopediaView },
    { path: '/attachment/quiz', name: 'attachment-quiz', component: AttachmentQuizView },
    { path: '/attachment/result/:shareCode', name: 'attachment-result', component: AttachmentResultView },
    { path: '/strategist', name: 'strategist', component: StrategistView },
    { path: '/admin', name: 'admin', component: AdminDashboardView }
  ]
})

export default router
