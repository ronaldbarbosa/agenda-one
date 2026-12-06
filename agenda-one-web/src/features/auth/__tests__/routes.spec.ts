import { describe, expect, it } from 'vitest'
import { authRoutes } from '../routes'

describe('authRoutes', () => {
  it('carrega a página de minha conta sob demanda', async () => {
    const rota = authRoutes.find((item) => item.name === 'minha-conta')

    expect(rota).toBeDefined()
    const carregar = rota!.component as () => Promise<{ default: unknown }>
    const modulo = await carregar()

    expect(modulo.default).toBeDefined()
  })
})
