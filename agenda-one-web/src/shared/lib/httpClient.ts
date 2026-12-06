import {
  clearSession,
  getSession,
  hasValidRefreshToken,
  isAccessTokenExpiringSoon,
  saveSession,
} from './session'
import type { ErroApi } from '../types/api'
import type { AccessSession } from '../types/session'

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? '/api').replace(/\/$/, '')
let renovacaoEmAndamento: Promise<AccessSession | null> | null = null

async function renovarSessao(tokenRenovacao: string): Promise<AccessSession | null> {
  if (renovacaoEmAndamento) return renovacaoEmAndamento

  renovacaoEmAndamento = (async () => {
    try {
      const response = await fetch(`${apiBaseUrl}/autenticacao/renovar`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ tokenRenovacao }),
      })
      if (!response.ok) return null
      const novaSessao = (await response.json()) as AccessSession
      if (!novaSessao?.token) return null
      saveSession(novaSessao)
      if (typeof window !== 'undefined') {
        window.dispatchEvent(new Event('agenda-one:session-updated'))
      }
      return novaSessao
    } catch {
      return null
    } finally {
      renovacaoEmAndamento = null
    }
  })()

  return renovacaoEmAndamento
}

function podeRenovar(path: string): boolean {
  return path !== '/autenticacao/login' && path !== '/autenticacao/renovar'
}

export async function apiRequest<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  if (init.body) headers.set('Content-Type', 'application/json')

  let session = getSession()
  if (
    podeRenovar(path) &&
    session &&
    isAccessTokenExpiringSoon(session) &&
    hasValidRefreshToken(session)
  ) {
    session = (await renovarSessao(session.tokenRenovacao!)) ?? getSession()
  }

  if (session) headers.set('Authorization', `Bearer ${session.token}`)

  let response: Response
  try {
    response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers })
  } catch {
    throw new Error('Não foi possível conectar à API. Verifique se o serviço está disponível.')
  }

  if (response.status === 401 && podeRenovar(path)) {
    const atual = getSession()
    if (hasValidRefreshToken(atual)) {
      const renovada = await renovarSessao(atual!.tokenRenovacao!)
      if (renovada) {
        headers.set('Authorization', `Bearer ${renovada.token}`)
        try {
          response = await fetch(`${apiBaseUrl}${path}`, { ...init, headers })
        } catch {
          throw new Error(
            'Não foi possível conectar à API. Verifique se o serviço está disponível.',
          )
        }
      }
    }
  }

  const body = response.status === 204 ? undefined : await response.json().catch(() => undefined)
  if (!response.ok) {
    if (response.status === 401) {
      clearSession()
      if (path !== '/autenticacao/login' && typeof window !== 'undefined') {
        window.dispatchEvent(new Event('agenda-one:unauthorized'))
      }
    }
    throw new Error(mensagemDeErro(body as ErroApi | undefined, response.status))
  }
  return body as T
}

function mensagemDeErro(error: ErroApi | undefined, status: number): string {
  const validationErrors = error?.erros ? Object.values(error.erros).flat() : []
  if (validationErrors.length) return validationErrors.join(' ')
  if (error?.detalhe) return error.detalhe
  if (status === 401) return 'Email ou senha inválidos.'
  if (status === 409 || status === 422)
    return 'Não foi possível concluir o cadastro com esses dados.'
  return 'Ocorreu um erro. Tente novamente.'
}
