import { beforeEach, describe, expect, it, vi } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { useAuthStore } from '../authStore'
import { saveSession } from '../../../../shared/lib/session'

vi.mock('../../api/authApi', () => ({
  entrar: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  cadastrar: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  atualizarPerfil: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  alterarSenha: vi.fn<(...args: unknown[]) => Promise<void>>(),
  alterarAtivacaoConta: vi.fn<(...args: unknown[]) => Promise<unknown>>(),
  excluirConta: vi.fn<(...args: unknown[]) => Promise<void>>(),
}))

import {
  alterarAtivacaoConta,
  alterarSenha,
  atualizarPerfil,
  cadastrar,
  entrar,
  excluirConta,
} from '../../api/authApi'

describe('authStore', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    sessionStorage.clear()
    vi.clearAllMocks()
  })

  it('entra e persiste sessão', async () => {
    const sessao = {
      token: 'token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    }
    vi.mocked(entrar).mockResolvedValue(sessao)
    const store = useAuthStore()

    await store.entrar({ email: 'maria@teste.com', senha: 'senha' })

    expect(store.autenticado).toBe(true)
    expect(store.usuario?.nome).toBe('Maria')
    expect(store.email).toBe('maria@teste.com')
    expect(sessionStorage.getItem('agenda-one.session')).not.toBeNull()
    expect(entrar).toHaveBeenCalled()
  })

  it('cadastra e guarda email', async () => {
    vi.mocked(cadastrar).mockResolvedValue({ id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true })
    const store = useAuthStore()

    await store.cadastrar({ nome: 'Maria', email: 'maria@teste.com', senha: 'senha' })

    expect(cadastrar).toHaveBeenCalled()
    expect(store.email).toBe('maria@teste.com')
  })

  it('atualiza perfil e sessão salva', async () => {
    const sessao = {
      token: 'token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    }
    vi.mocked(entrar).mockResolvedValue(sessao)
    vi.mocked(atualizarPerfil).mockResolvedValue({ id: '1', nome: 'Maria Silva', email: 'maria2@teste.com', ativo: true })
    const store = useAuthStore()
    await store.entrar({ email: 'maria@teste.com', senha: 'senha' })

    await store.atualizarPerfil({ nome: 'Maria Silva', email: 'maria2@teste.com' })

    expect(store.usuario?.nome).toBe('Maria Silva')
    expect(store.email).toBe('maria2@teste.com')
    expect(sessionStorage.getItem('agenda-one.session')).toContain('Maria Silva')
  })

  it('restaura sessão salva', () => {
    saveSession({
      token: 'token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    })
    const store = useAuthStore()

    store.restaurarSessao()

    expect(store.autenticado).toBe(true)
    expect(store.usuario?.email).toBe('maria@teste.com')
  })

  it('sai ao receber evento de não autorizado', () => {
    saveSession({
      token: 'token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    })
    const store = useAuthStore()
    store.restaurarSessao()

    window.dispatchEvent(new Event('agenda-one:unauthorized'))

    expect(store.autenticado).toBe(false)
    expect(store.email).toBe('')
    expect(sessionStorage.getItem('agenda-one.session')).toBeNull()
  })

  it('altera senha e sai', async () => {
    vi.mocked(alterarSenha).mockResolvedValue(undefined)
    const store = useAuthStore()
    store.email = 'maria@teste.com'

    await store.alterarSenha({ senhaAtual: 'atual', novaSenha: 'nova' })
    expect(alterarSenha).toHaveBeenCalledWith({ senhaAtual: 'atual', novaSenha: 'nova' })

    store.sair()
    expect(store.autenticado).toBe(false)
    expect(store.email).toBe('')
    expect(sessionStorage.getItem('agenda-one.session')).toBeNull()
  })

  it('altera ativação e exclui a conta limpando a sessão', async () => {
    const sessao = {
      token: 'token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    }
    vi.mocked(entrar).mockResolvedValue(sessao)
    vi.mocked(alterarAtivacaoConta).mockResolvedValue({ ...sessao.usuario, ativo: false })
    vi.mocked(excluirConta).mockResolvedValue(undefined)

    const store = useAuthStore()
    await store.entrar({ email: 'maria@teste.com', senha: 'senha' })

    await store.alterarAtivacao(false)
    expect(alterarAtivacaoConta).toHaveBeenCalledWith(false)
    expect(store.usuario?.ativo).toBe(false)
    expect(sessionStorage.getItem('agenda-one.session')).toContain('"ativo":false')

    await store.excluirConta()
    expect(excluirConta).toHaveBeenCalled()
    expect(store.autenticado).toBe(false)
    expect(store.usuario).toBeNull()
    expect(sessionStorage.getItem('agenda-one.session')).toBeNull()
  })

  it('mantém autenticado com token de renovação válido e sincroniza sessão atualizada', () => {
    saveSession({
      token: 'expirado',
      expiraEm: new Date(Date.now() - 1_000).toISOString(),
      tokenRenovacao: 'refresh-valido',
      renovacaoExpiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    })

    const store = useAuthStore()
    expect(store.autenticado).toBe(true)

    saveSession({
      token: 'novo-token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      tokenRenovacao: 'novo-refresh',
      renovacaoExpiraEm: new Date(Date.now() + 120_000).toISOString(),
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    })
    window.dispatchEvent(new Event('agenda-one:session-updated'))

    expect(store.sessao?.token).toBe('novo-token')
  })
})
