import { beforeEach, describe, expect, it, vi } from 'vitest'

const store = {
  entrar: vi.fn<(...args: unknown[]) => Promise<void>>(),
  cadastrar: vi.fn<(...args: unknown[]) => Promise<void>>(),
  sair: vi.fn<() => void>(),
}

vi.mock('../../stores/authStore', () => ({
  useAuthStore: () => store,
}))

import { useAuth } from '../useAuth'

describe('useAuth', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('retorna sucesso ao entrar', async () => {
    store.entrar.mockResolvedValue(undefined)
    const { entrarNaConta, carregando, erro } = useAuth()

    const ok = await entrarNaConta({ email: 'maria@teste.com', senha: 'senha' })

    expect(ok).toBe(true)
    expect(store.entrar).toHaveBeenCalled()
    expect(carregando.value).toBe(false)
    expect(erro.value).toBe('')
  })

  it('captura erro ao cadastrar', async () => {
    store.cadastrar.mockRejectedValue(new Error('Email já cadastrado.'))
    const { criarConta, erro } = useAuth()

    const ok = await criarConta({ nome: 'Maria', email: 'maria@teste.com', senha: 'senha' })

    expect(ok).toBe(false)
    expect(erro.value).toBe('Email já cadastrado.')
  })

  it('usa mensagem padrão para erro desconhecido', async () => {
    store.cadastrar.mockRejectedValue('falha')
    const { criarConta, erro } = useAuth()

    const ok = await criarConta({ nome: 'Maria', email: 'maria@teste.com', senha: 'senha' })

    expect(ok).toBe(false)
    expect(erro.value).toBe('Ocorreu um erro. Tente novamente.')
  })

  it('limpa erro ao sair', () => {
    const auth = useAuth()
    auth.erro.value = 'falha'

    auth.sair()

    expect(store.sair).toHaveBeenCalled()
    expect(auth.erro.value).toBe('')
  })

  it('limpa o erro manualmente', () => {
    const auth = useAuth()
    auth.erro.value = 'falha'

    auth.limparErro()

    expect(auth.erro.value).toBe('')
  })
})
