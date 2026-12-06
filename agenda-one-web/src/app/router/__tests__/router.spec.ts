import { beforeEach, describe, expect, it } from 'vitest'
import { createPinia, setActivePinia } from 'pinia'
import { router } from '../index'
import { saveSession } from '../../../shared/lib/session'

function sessaoValida() {
  return {
    token: 'token',
    expiraEm: new Date(Date.now() + 60_000).toISOString(),
    usuario: { id: '1', nome: 'Maria', email: 'maria@teste.com', ativo: true },
  }
}

describe('router', () => {
  beforeEach(async () => {
    setActivePinia(createPinia())
    sessionStorage.clear()
    await router.replace('/cadastro')
  })

  it('redireciona rota protegida para login com redirect', async () => {
    await router.push('/dashboard')

    expect(router.currentRoute.value.name).toBe('login')
    expect(router.currentRoute.value.query.redirect).toBe('/dashboard')
  })

  it('permite rota pública para visitante', async () => {
    await router.push('/login')

    expect(router.currentRoute.value.name).toBe('login')
  })

  it('redireciona usuário autenticado para o painel', async () => {
    saveSession(sessaoValida())

    await router.push('/login')

    expect(router.currentRoute.value.name).toBe('dashboard')
  })

  it('permite rota protegida com sessão válida', async () => {
    saveSession(sessaoValida())

    await router.push('/dashboard')

    expect(router.currentRoute.value.name).toBe('dashboard')
  })

  it('redireciona sessão expirada para login', async () => {
    saveSession({
      ...sessaoValida(),
      expiraEm: new Date(Date.now() - 1).toISOString(),
    })

    await router.push('/dashboard')

    expect(router.currentRoute.value.name).toBe('login')
  })

  it('redireciona rota inexistente para login', async () => {
    await router.push('/rota-inexistente')

    expect(router.currentRoute.value.name).toBe('login')
  })
})
