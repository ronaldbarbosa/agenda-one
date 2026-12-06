import { describe, expect, it, vi } from 'vitest'
import type { App } from 'vue'
import { installPlugins } from '../index'

describe('installPlugins', () => {
  it('instala Pinia, PrimeVue e router', () => {
    const app = { use: vi.fn<(...args: unknown[]) => unknown>() }

    installPlugins(app as unknown as App)

    expect(app.use).toHaveBeenCalledTimes(3)
    expect(app.use.mock.calls[1]![1]).toMatchObject({
      theme: {
        preset: expect.any(Object),
        options: { darkModeSelector: false },
      },
    })
  })
})
