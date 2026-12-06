import { afterEach, describe, expect, it } from 'vitest'
import { getSession, saveSession } from '../session'

describe('session', () => {
  afterEach(() => {
    sessionStorage.clear()
  })

  it('retorna null quando não há sessão salva', () => {
    expect(getSession()).toBeNull()
  })

  it('salva e recupera sessão válida', () => {
    const sessao = {
      token: 'token',
      expiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { nome: 'Maria' },
    }

    saveSession(sessao)

    expect(getSession()).toEqual(sessao)
  })

  it('limpa sessão expirada', () => {
    sessionStorage.setItem(
      'agenda-one.session',
      JSON.stringify({ token: 'token', expiraEm: new Date(Date.now() - 1).toISOString() }),
    )

    expect(getSession()).toBeNull()
    expect(sessionStorage.getItem('agenda-one.session')).toBeNull()
  })

  it('limpa sessão inválida', () => {
    sessionStorage.setItem('agenda-one.session', '{invalido')

    expect(getSession()).toBeNull()
    expect(sessionStorage.getItem('agenda-one.session')).toBeNull()
  })

  it('mantém sessão quando token de acesso expirou mas renovação é válida', () => {
    const sessao = {
      token: 'token-expirado',
      expiraEm: new Date(Date.now() - 1_000).toISOString(),
      tokenRenovacao: 'refresh-valido',
      renovacaoExpiraEm: new Date(Date.now() + 60_000).toISOString(),
      usuario: { nome: 'Maria' },
    }
    saveSession(sessao)

    expect(getSession()).toEqual(sessao)
  })
})
