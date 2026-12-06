import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import PaginaMinhaConta from '../pages/PaginaMinhaConta.vue'
import { useAuthStore } from '../stores/authStore'
import { clearSession, saveSession } from '../../../shared/lib/session'
import { stubs } from '../../dashboard/__tests__/componentStubs'

const mocks = vi.hoisted(() => ({
  replace: vi.fn<(...args: unknown[]) => Promise<void>>(),
  obterConfiguracao: vi.fn<() => Promise<{ habilitado: boolean; chavePublica: string | null }>>(),
  registrarAssinatura: vi.fn<() => Promise<void>>(),
  removerAssinatura: vi.fn<() => Promise<void>>(),
}))

vi.mock('vue-router', () => ({
  useRouter: () => ({ replace: mocks.replace }),
}))

vi.mock('../api/notificacoesApi', () => ({
  obterConfiguracaoPush: mocks.obterConfiguracao,
  registrarAssinaturaPush: mocks.registrarAssinatura,
  removerAssinaturaPush: mocks.removerAssinatura,
}))

function criarPinia() {
  const pinia = createPinia()
  setActivePinia(pinia)
  saveSession({
    token: 'token',
    expiraEm: new Date(Date.now() + 60_000).toISOString(),
    usuario: { id: '1', nome: 'Maria Silva', email: 'maria@teste.com', ativo: true },
  })
  return { pinia, auth: useAuthStore() }
}

function criarPiniaSemSessao() {
  clearSession()
  const pinia = createPinia()
  setActivePinia(pinia)
  return { pinia, auth: useAuthStore() }
}

function botao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

function montar(pinia: ReturnType<typeof createPinia>) {
  return mount(PaginaMinhaConta, {
    global: {
      plugins: [pinia],
      stubs: {
        ...stubs,
        LogoMarca: true,
        RouterLink: { template: '<a><slot /></a>' },
      },
    },
  })
}

describe('PaginaMinhaConta', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    mocks.obterConfiguracao.mockResolvedValue({ habilitado: false, chavePublica: null })
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('carrega dados e atualiza perfil', async () => {
    const { pinia, auth } = criarPinia()
    vi.spyOn(auth, 'atualizarPerfil').mockResolvedValue({
      id: '1',
      nome: 'Maria Souza',
      email: 'nova@teste.com',
      ativo: true,
    })
    const wrapper = montar(pinia)
    await flushPromises()

    expect(wrapper.find('.user-avatar').text()).toBe('M')
    expect((wrapper.find('#perfil-nome').element as HTMLInputElement).value).toBe('Maria Silva')

    await wrapper.find('#perfil-nome').setValue('  Maria Souza  ')
    await wrapper.find('#perfil-email').setValue('  nova@teste.com  ')
    await wrapper.findAll('form')[0]!.trigger('submit')
    await flushPromises()

    expect(auth.atualizarPerfil).toHaveBeenCalledWith({
      nome: 'Maria Souza',
      email: 'nova@teste.com',
    })
    expect(wrapper.text()).toContain('Seus dados foram atualizados.')
  })

  it('valida confirmação e altera senha', async () => {
    const { pinia, auth } = criarPinia()
    vi.spyOn(auth, 'alterarSenha').mockResolvedValue()
    const wrapper = montar(pinia)
    await flushPromises()

    await wrapper.find('#senha-atual').setValue('atual')
    await wrapper.find('#senha-nova').setValue('nova-senha')
    await wrapper.find('#senha-confirmacao').setValue('diferente')

    expect(wrapper.text()).toContain('As senhas informadas não coincidem.')

    await wrapper.find('#senha-confirmacao').setValue('nova-senha')
    await wrapper.findAll('form')[1]!.trigger('submit')
    await flushPromises()

    expect(auth.alterarSenha).toHaveBeenCalledWith({
      senhaAtual: 'atual',
      novaSenha: 'nova-senha',
    })
    expect(wrapper.text()).toContain('Sua senha foi alterada.')
    expect((wrapper.find('#senha-atual').element as HTMLInputElement).value).toBe('')
  })

  it('exibe falha ao carregar notificações', async () => {
    mocks.obterConfiguracao.mockRejectedValue(new Error('Push indisponível'))
    const { pinia } = criarPinia()
    const wrapper = montar(pinia)
    await flushPromises()

    expect(wrapper.text()).toContain('Push indisponível')
    expect(wrapper.text()).toContain('não oferece notificações push')
  })

  it('trata ausência de sessão e falhas ao salvar dados e senha', async () => {
    const semSessao = criarPiniaSemSessao()
    const semUsuario = montar(semSessao.pinia)
    await flushPromises()
    expect(semUsuario.find('.user-avatar').text()).toBe('')

    const { pinia, auth } = criarPinia()
    vi.spyOn(auth, 'atualizarPerfil').mockRejectedValue(new Error('Falha no perfil'))
    vi.spyOn(auth, 'alterarSenha').mockRejectedValue(new Error('Falha na senha'))
    const wrapper = montar(pinia)
    await flushPromises()

    await wrapper.find('#perfil-nome').setValue('')
    await wrapper.findAll('form')[0]!.trigger('submit')
    expect(auth.atualizarPerfil).not.toHaveBeenCalled()

    await wrapper.find('#perfil-nome').setValue('Maria')
    await wrapper.findAll('form')[0]!.trigger('submit')
    await flushPromises()
    expect(wrapper.text()).toContain('Falha no perfil')

    await wrapper.findAll('form')[1]!.trigger('submit')
    expect(auth.alterarSenha).not.toHaveBeenCalled()

    await wrapper.find('#senha-atual').setValue('atual')
    await wrapper.find('#senha-nova').setValue('nova-senha')
    await wrapper.find('#senha-confirmacao').setValue('nova-senha')
    await wrapper.findAll('form')[1]!.trigger('submit')
    await flushPromises()
    expect(wrapper.text()).toContain('Falha na senha')
  })

  it('ativa e desativa notificações push', async () => {
    mocks.obterConfiguracao.mockResolvedValue({
      habilitado: true,
      chavePublica:
        'BEl62iUYgUivxIkv69yViEuiBIa-Ib9-SkvMeAtA3LFgDzkrxZJjSgSnfckjBJuBkr3qBUYIHBQFLXYp5Nksh8U',
    })
    mocks.registrarAssinatura.mockResolvedValue()
    mocks.removerAssinatura.mockResolvedValue()

    class NotificationMock {
      static permission: NotificationPermission = 'default'
      static requestPermission = vi.fn<() => Promise<NotificationPermission>>(async () => {
        NotificationMock.permission = 'granted'
        return 'granted'
      })
    }

    const unsubscribe = vi.fn<() => Promise<boolean>>(async () => true)
    const subscription = {
      endpoint: 'https://push.test/1',
      toJSON: () => ({ endpoint: 'https://push.test/1' }),
      unsubscribe,
    }
    const registration = {
      pushManager: {
        getSubscription: vi.fn<() => Promise<typeof subscription>>(async () => subscription),
        subscribe: vi.fn<() => Promise<typeof subscription>>(async () => subscription),
      },
    }
    const serviceWorker = {
      register: vi.fn<() => Promise<typeof registration>>(async () => registration),
      ready: Promise.resolve(registration),
      getRegistration: vi.fn<() => Promise<typeof registration>>(async () => registration),
    }
    vi.stubGlobal('Notification', NotificationMock)
    vi.stubGlobal('PushManager', class PushManagerMock {})
    vi.stubGlobal('navigator', { serviceWorker })

    const { pinia } = criarPinia()
    const wrapper = montar(pinia)
    await flushPromises()
    expect(mocks.registrarAssinatura).toHaveBeenCalledTimes(1)

    mocks.removerAssinatura.mockRejectedValueOnce('falha')
    await botao(wrapper, 'Desativar neste navegador').trigger('click')
    await flushPromises()
    expect(wrapper.text()).toContain('Ocorreu um erro. Tente novamente.')

    mocks.removerAssinatura.mockResolvedValue()
    await botao(wrapper, 'Desativar neste navegador').trigger('click')
    await flushPromises()
    expect(unsubscribe).toHaveBeenCalled()
    expect(wrapper.text()).toContain('desativados neste navegador')

    await botao(wrapper, 'Ativar neste navegador').trigger('click')
    await flushPromises()
    expect(NotificationMock.requestPermission).toHaveBeenCalled()
    expect(registration.pushManager.subscribe).toHaveBeenCalled()
    expect(wrapper.text()).toContain('ativados neste navegador')
  })

  it('desativa, reativa e exclui a conta do usuário', async () => {
    const { pinia, auth } = criarPinia()
    const ativacaoSpy = vi
      .spyOn(auth, 'alterarAtivacao')
      .mockImplementation(async (ativo: boolean) => {
        if (auth.sessao) {
          auth.sessao = { ...auth.sessao, usuario: { ...auth.sessao.usuario, ativo } }
        }
        return { id: '1', nome: 'Maria Silva', email: 'maria@teste.com', ativo }
      })
    const excluirSpy = vi.spyOn(auth, 'excluirConta').mockImplementation(async () => {
      auth.sair()
    })

    const wrapper = montar(pinia)
    await flushPromises()

    expect(wrapper.text()).toContain('Ativa')
    await botao(wrapper, 'Desativar conta').trigger('click')
    await flushPromises()

    expect(ativacaoSpy).toHaveBeenCalledWith(false)
    expect(wrapper.text()).toContain('Sua conta foi desativada.')
    expect(wrapper.text()).toContain('Inativa')
    expect(botao(wrapper, 'Excluir conta').attributes('disabled')).toBeDefined()

    await botao(wrapper, 'Reativar conta').trigger('click')
    await flushPromises()

    expect(ativacaoSpy).toHaveBeenCalledWith(true)
    expect(wrapper.text()).toContain('Sua conta foi reativada.')

    await botao(wrapper, 'Excluir conta').trigger('click')
    expect(wrapper.text()).toContain('excluídos permanentemente')

    await botao(wrapper, 'Confirmar exclusão').trigger('click')
    await flushPromises()

    expect(excluirSpy).toHaveBeenCalled()
    expect(mocks.replace).toHaveBeenCalledWith({ name: 'login' })
  })
})
