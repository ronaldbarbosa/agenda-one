import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../../../../shared/lib/httpClient', () => ({
  apiRequest: vi.fn<(...args: unknown[]) => unknown>(),
}))

vi.mock('../../../../shared/lib/session', () => ({
  saveSession: vi.fn<(...args: unknown[]) => void>(),
}))

import { apiRequest } from '../../../../shared/lib/httpClient'
import { saveSession } from '../../../../shared/lib/session'
import {
  alterarAtivacaoConta,
  alterarSenha,
  atualizarPerfil,
  cadastrar,
  entrar,
  excluirConta,
} from '../authApi'

describe('authApi', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('faz login e salva a sessão', async () => {
    const sessao = {
      token: 'token',
      expiraEm: '2026-12-31T00:00:00.000Z',
      usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
    }
    vi.mocked(apiRequest).mockResolvedValue(sessao)

    const resultado = await entrar({ email: 'maria@teste.com', senha: 'senha' })

    expect(resultado).toEqual(sessao)
    expect(apiRequest).toHaveBeenCalledWith('/autenticacao/login', {
      method: 'POST',
      body: JSON.stringify({ email: 'maria@teste.com', senha: 'senha' }),
    })
    expect(saveSession).toHaveBeenCalledWith(sessao)
  })

  it('cadastra usuário', async () => {
    const usuario = { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true }
    vi.mocked(apiRequest).mockResolvedValue(usuario)

    await expect(
      cadastrar({ nome: 'Maria', email: 'maria@teste.com', senha: 'senha' }),
    ).resolves.toEqual(usuario)
    expect(apiRequest).toHaveBeenCalledWith('/usuarios', {
      method: 'POST',
      body: JSON.stringify({ nome: 'Maria', email: 'maria@teste.com', senha: 'senha' }),
    })
  })

  it('atualiza perfil', async () => {
    vi.mocked(apiRequest).mockResolvedValue({
      id: '1',
      nome: 'Maria Silva',
      email: 'maria@teste.com',
      ativo: true,
    })

    await atualizarPerfil({ nome: 'Maria Silva', email: 'maria@teste.com' })

    expect(apiRequest).toHaveBeenCalledWith('/usuarios/perfil', {
      method: 'PUT',
      body: JSON.stringify({ nome: 'Maria Silva', email: 'maria@teste.com' }),
    })
  })

  it('altera senha', async () => {
    vi.mocked(apiRequest).mockResolvedValue(undefined)

    await alterarSenha({ senhaAtual: 'atual', novaSenha: 'nova' })

    expect(apiRequest).toHaveBeenCalledWith('/usuarios/senha', {
      method: 'PUT',
      body: JSON.stringify({ senhaAtual: 'atual', novaSenha: 'nova' }),
    })
  })

  it('altera ativação e exclui conta', async () => {
    const usuarioInativo = { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: false }
    vi.mocked(apiRequest).mockResolvedValueOnce(usuarioInativo).mockResolvedValueOnce(undefined)

    await expect(alterarAtivacaoConta(false)).resolves.toEqual(usuarioInativo)
    expect(apiRequest).toHaveBeenCalledWith('/usuarios/ativacao', {
      method: 'PATCH',
      body: JSON.stringify({ ativo: false }),
    })

    await excluirConta()
    expect(apiRequest).toHaveBeenCalledWith('/usuarios/perfil', {
      method: 'DELETE',
    })
  })
})
