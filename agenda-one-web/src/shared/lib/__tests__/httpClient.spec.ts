import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { apiRequest } from '../httpClient'
import { saveSession } from '../session'

describe('apiRequest', () => {
  beforeEach(() => {
    sessionStorage.clear()
  })

  afterEach(() => {
    vi.unstubAllGlobals()
    sessionStorage.clear()
  })

  it('envia content-type, token e parseia json', async () => {
    saveSession({ token: 'abc', expiraEm: new Date(Date.now() + 60_000).toISOString(), usuario: {} })

    const fetchMock = vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(
      new Response(JSON.stringify({ ok: true }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      }),
    )
    vi.stubGlobal('fetch', fetchMock)

    const resultado = await apiRequest<{ ok: boolean }>('/teste', {
      method: 'POST',
      body: JSON.stringify({ nome: 'Maria' }),
    })

    expect(resultado).toEqual({ ok: true })
    expect(fetchMock).toHaveBeenCalledOnce()
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit]
    expect(url).toBe('/api/teste')
    expect(init.method).toBe('POST')
    expect(new Headers(init.headers).get('Authorization')).toBe('Bearer abc')
    expect(new Headers(init.headers).get('Content-Type')).toBe('application/json')
  })

  it('usa mensagem de erros de validação', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(
        new Response(JSON.stringify({ erros: { Email: ['Email inválido.'], Senha: ['Senha obrigatória.'] } }), {
          status: 400,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    await expect(apiRequest('/teste')).rejects.toThrow('Email inválido. Senha obrigatória.')
  })

  it('limpa sessão e notifica em 401 fora do login', async () => {
    saveSession({ token: 'abc', expiraEm: new Date(Date.now() + 60_000).toISOString(), usuario: {} })
    const listener = vi.fn<(...args: unknown[]) => unknown>()
    window.addEventListener('agenda-one:unauthorized', listener)

    vi.stubGlobal(
      'fetch',
      vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(
        new Response(JSON.stringify({ detalhe: 'Não autorizado' }), {
          status: 401,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    await expect(apiRequest('/agendas')).rejects.toThrow('Não autorizado')
    expect(sessionStorage.getItem('agenda-one.session')).toBeNull()
    expect(listener).toHaveBeenCalledOnce()

    window.removeEventListener('agenda-one:unauthorized', listener)
  })

  it('não dispara evento em 401 do login', async () => {
    const listener = vi.fn<(...args: unknown[]) => unknown>()
    window.addEventListener('agenda-one:unauthorized', listener)
    vi.stubGlobal(
      'fetch',
      vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(new Response(JSON.stringify({}), { status: 401, headers: { 'Content-Type': 'application/json' } })),
    )

    await expect(apiRequest('/autenticacao/login')).rejects.toThrow('Email ou senha inválidos.')
    expect(listener).not.toHaveBeenCalled()
    window.removeEventListener('agenda-one:unauthorized', listener)
  })

  it('retorna undefined em resposta 204', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(new Response(null, { status: 204 })),
    )

    await expect(apiRequest('/teste', { method: 'DELETE' })).resolves.toBeUndefined()
  })

  it('usa mensagem específica para 409 e 422 sem detalhe', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(
        new Response(JSON.stringify({}), {
          status: 422,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    await expect(apiRequest('/teste')).rejects.toThrow(
      'Não foi possível concluir o cadastro com esses dados.',
    )
  })

  it('usa mensagem genérica para outros status e corpo inválido', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(
        new Response('{invalido', {
          status: 500,
          headers: { 'Content-Type': 'application/json' },
        }),
      ),
    )

    await expect(apiRequest('/teste')).rejects.toThrow('Ocorreu um erro. Tente novamente.')
  })

  it('retorna erro de conexão', async () => {
    vi.stubGlobal('fetch', vi.fn<(...args: unknown[]) => unknown>().mockRejectedValue(new TypeError('falha')))

    await expect(apiRequest('/teste')).rejects.toThrow(
      'Não foi possível conectar à API. Verifique se o serviço está disponível.',
    )
  })

  it('renova o token proativamente antes da requisição sem deslogar', async () => {
    saveSession({
      token: 'expirando',
      expiraEm: new Date(Date.now() + 5_000).toISOString(),
      tokenRenovacao: 'refresh-1',
      renovacaoExpiraEm: new Date(Date.now() + 600_000).toISOString(),
      usuario: { id: '1' },
    })

    const novaSessao = {
      token: 'novo-jwt',
      expiraEm: new Date(Date.now() + 3_600_000).toISOString(),
      tokenRenovacao: 'refresh-2',
      renovacaoExpiraEm: new Date(Date.now() + 600_000).toISOString(),
      usuario: { id: '1' },
    }

    const fetchMock = vi.fn<(...args: unknown[]) => Promise<Response>>(async (url) => {
      if (url === '/api/autenticacao/renovar') {
        return new Response(JSON.stringify(novaSessao), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        })
      }
      return new Response(JSON.stringify({ ok: true }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    })
    vi.stubGlobal('fetch', fetchMock)

    const [r1, r2] = await Promise.all([
      apiRequest<{ ok: boolean }>('/agendas'),
      apiRequest<{ ok: boolean }>('/atividades'),
    ])

    expect(r1).toEqual({ ok: true })
    expect(r2).toEqual({ ok: true })
    const chamadasRenovacao = fetchMock.mock.calls.filter(
      ([url]) => url === '/api/autenticacao/renovar',
    )
    expect(chamadasRenovacao).toHaveLength(1)
    const chamadaAgendas = fetchMock.mock.calls.find(([url]) => url === '/api/agendas')!
    const opcoesAgendas = chamadaAgendas[1] as RequestInit | undefined
    expect(new Headers(opcoesAgendas?.headers).get('Authorization')).toBe('Bearer novo-jwt')
  })

  it('renova token e repete requisição em 401 quando há token de renovação válido', async () => {
    saveSession({
      token: 'token-velho',
      expiraEm: new Date(Date.now() + 3_600_000).toISOString(),
      tokenRenovacao: 'refresh-valido',
      renovacaoExpiraEm: new Date(Date.now() + 600_000).toISOString(),
      usuario: { id: '1' },
    })

    const listener = vi.fn<(...args: unknown[]) => unknown>()
    window.addEventListener('agenda-one:unauthorized', listener)

    const novaSessao = {
      token: 'token-renovado',
      expiraEm: new Date(Date.now() + 3_600_000).toISOString(),
      tokenRenovacao: 'refresh-2',
      renovacaoExpiraEm: new Date(Date.now() + 600_000).toISOString(),
      usuario: { id: '1' },
    }

    let tentativasAgendas = 0
    const fetchMock = vi.fn<(...args: unknown[]) => Promise<Response>>(async (url) => {
      if (url === '/api/autenticacao/renovar') {
        return new Response(JSON.stringify(novaSessao), {
          status: 200,
          headers: { 'Content-Type': 'application/json' },
        })
      }
      tentativasAgendas++
      if (tentativasAgendas === 1) {
        return new Response(JSON.stringify({ detalhe: 'Expirado' }), {
          status: 401,
          headers: { 'Content-Type': 'application/json' },
        })
      }
      return new Response(JSON.stringify({ ok: true }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    })
    vi.stubGlobal('fetch', fetchMock)

    const resultado = await apiRequest<{ ok: boolean }>('/agendas')

    expect(resultado).toEqual({ ok: true })
    expect(tentativasAgendas).toBe(2)
    expect(listener).not.toHaveBeenCalled()
    window.removeEventListener('agenda-one:unauthorized', listener)
  })
})
