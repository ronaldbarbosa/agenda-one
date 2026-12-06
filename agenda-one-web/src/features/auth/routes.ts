import type { RouteRecordRaw } from 'vue-router'

export const authRoutes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'login',
    component: () => import('./pages/PaginaLogin.vue'),
    meta: { guestOnly: true },
  },
  {
    path: '/cadastro',
    name: 'cadastro',
    component: () => import('./pages/PaginaCadastro.vue'),
    meta: { guestOnly: true },
  },
  {
    path: '/minha-conta',
    name: 'minha-conta',
    component: () => import('./pages/PaginaMinhaConta.vue'),
    meta: { requiresAuth: true },
  },
]
