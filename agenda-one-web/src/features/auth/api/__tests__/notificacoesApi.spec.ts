import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../../../../shared/lib/httpClient', () => ({
  apiRequest: vi.fn<(...args: unknown[]) => unknown>(),
}))

import { apiRequest } from '../../../../shared/lib/httpClient'
import {
  obterConfiguracaoPush,
  registrarAssinaturaPush,
  removerAssinaturaPush,
} from '../notificacoesApi'

describe('notificacoesApi', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('obtém configuração push', async () => {
    vi.mocked(apiRequest).mockResolvedValue({ habilitado: true, chavePublica: 'chave' })

    await expect(obterConfiguracaoPush()).resolves.toEqual({
      habilitado: true,
      chavePublica: 'chave',
    })
    expect(apiRequest).toHaveBeenCalledWith('/notificacoes/configuracao')
  })

  it('registra assinatura push', async () => {
    vi.mocked(apiRequest).mockResolvedValue(undefined)

    await registrarAssinaturaPush({
      endpoint: 'https://push/teste',
      keys: { p256dh: 'chave-publica', auth: 'autenticacao' },
    })

    expect(apiRequest).toHaveBeenCalledWith('/notificacoes/assinaturas', {
      method: 'POST',
      body: JSON.stringify({
        endpoint: 'https://push/teste',
        chavePublica: 'chave-publica',
        chaveAutenticacao: 'autenticacao',
      }),
    })
  })

  it('remove assinatura push', async () => {
    vi.mocked(apiRequest).mockResolvedValue(undefined)

    await removerAssinaturaPush('https://push/teste')

    expect(apiRequest).toHaveBeenCalledWith('/notificacoes/assinaturas', {
      method: 'DELETE',
      body: JSON.stringify({ endpoint: 'https://push/teste' }),
    })
  })
})
