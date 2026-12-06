import { describe, it, expect } from 'vitest'

import { mount } from '@vue/test-utils'
import { createPinia } from 'pinia'
import PrimeVue from 'primevue/config'
import Aura from '@primeuix/themes/aura'
import { createMemoryHistory, createRouter } from 'vue-router'
import App from '../app/App.vue'
import PaginaLogin from '../features/auth/pages/PaginaLogin.vue'

describe('App', () => {
  it('mounts renders properly', async () => {
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [{ path: '/login', component: PaginaLogin }],
    })
    await router.push('/login')
    await router.isReady()

    const wrapper = mount(App, {
      global: { plugins: [[PrimeVue, { theme: { preset: Aura } }], createPinia(), router] },
    })
    expect(wrapper.text()).toContain('Bom ter você')
  })
})
