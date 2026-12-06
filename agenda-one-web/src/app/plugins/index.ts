import type { App } from 'vue'
import Aura from '@primeuix/themes/aura'
import PrimeVue from 'primevue/config'
import { createPinia } from 'pinia'
import { router } from '../router'

export function installPlugins(app: App) {
  app.use(createPinia())
  app.use(PrimeVue, {
    theme: {
      preset: Aura,
      options: { darkModeSelector: false },
    },
    license: import.meta.env.VITE_PRIMEUI_LICENSE,
  })
  app.use(router)
}
