import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { authRoutes } from '../../features/auth/routes'
import { dashboardRoutes } from '../../features/dashboard/routes'
import { useAuthStore } from '../../features/auth/stores/authStore'

declare module 'vue-router' {
  interface RouteMeta {
    requiresAuth?: boolean
    guestOnly?: boolean
  }
}

const routes: RouteRecordRaw[] = [
  { path: '/', redirect: { name: 'dashboard' } },
  ...authRoutes,
  ...dashboardRoutes,
  { path: '/:pathMatch(.*)*', redirect: { name: 'login' } },
]

export const router = createRouter({
  history: createWebHistory(import.meta.env.BASE_URL),
  routes,
})

router.beforeEach((to) => {
  const auth = useAuthStore()
  auth.restaurarSessao()

  if (to.meta.requiresAuth && !auth.autenticado) {
    return { name: 'login', query: { redirect: to.fullPath } }
  }

  if (to.meta.guestOnly && auth.autenticado) return { name: 'dashboard' }
  return true
})
