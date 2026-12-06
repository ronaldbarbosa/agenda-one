import { apiRequest } from '../../../shared/lib/httpClient'
import { saveSession } from '../../../shared/lib/session'
import type { DadosCadastro, DadosLogin, Sessao, Usuario } from '../types'

export async function entrar(dados: DadosLogin): Promise<Sessao> {
  const session = await apiRequest<Sessao>('/autenticacao/login', {
    method: 'POST',
    body: JSON.stringify(dados),
  })
  saveSession(session)
  return session
}

export function cadastrar(dados: DadosCadastro): Promise<Usuario> {
  return apiRequest<Usuario>('/usuarios', {
    method: 'POST',
    body: JSON.stringify(dados),
  })
}

export function atualizarPerfil(dados: Pick<Usuario, 'nome' | 'email'>): Promise<Usuario> {
  return apiRequest<Usuario>('/usuarios/perfil', {
    method: 'PUT',
    body: JSON.stringify(dados),
  })
}

export function alterarSenha(dados: { senhaAtual: string; novaSenha: string }): Promise<void> {
  return apiRequest<void>('/usuarios/senha', {
    method: 'PUT',
    body: JSON.stringify(dados),
  })
}

export function alterarAtivacaoConta(ativo: boolean): Promise<Usuario> {
  return apiRequest<Usuario>('/usuarios/ativacao', {
    method: 'PATCH',
    body: JSON.stringify({ ativo }),
  })
}

export function excluirConta(): Promise<void> {
  return apiRequest<void>('/usuarios/perfil', {
    method: 'DELETE',
  })
}
