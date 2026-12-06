import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../../api/notificacoesApi', () => ({
  obterConfiguracaoPush: vi.fn<(...args: unknown[]) => unknown>(),
  registrarAssinaturaPush: vi.fn<(...args: unknown[]) => unknown>(),
  removerAssinaturaPush: vi.fn<(...args: unknown[]) => unknown>(),
}))

import {
  obterConfiguracaoPush,
  registrarAssinaturaPush,
  removerAssinaturaPush,
} from '../../api/notificacoesApi'
import { useNotificacoesPush } from '../useNotificacoesPush'

function assinatura(endpoint = 'https://push/teste') {
  return {
    endpoint,
    toJSON: () => ({ endpoint, keys: { p256dh: 'chave', auth: 'auth' } }),
    unsubscribe: vi.fn<() => Promise<boolean>>().mockResolvedValue(true),
  }
}

function instalarNavegadorPush(
  opcoes: {
    permissao?: NotificationPermission
    assinaturaExistente?: ReturnType<typeof assinatura> | null
  } = {},
) {
  const subscription = opcoes.assinaturaExistente ?? null
  const registration = {
    pushManager: {
      getSubscription: vi.fn<() => Promise<unknown>>().mockResolvedValue(subscription),
      subscribe: vi.fn<() => Promise<unknown>>().mockResolvedValue(assinatura()),
    },
  }
  const serviceWorker = {
    register: vi.fn<() => Promise<unknown>>().mockResolvedValue(registration),
    ready: Promise.resolve(registration),
    getRegistration: vi.fn<() => Promise<unknown>>().mockResolvedValue(registration),
  }
  const requestPermission = vi
    .fn<() => Promise<NotificationPermission>>()
    .mockResolvedValue(opcoes.permissao ?? 'default')

  vi.stubGlobal('navigator', { serviceWorker })
  vi.stubGlobal('PushManager', class PushManager {})
  vi.stubGlobal(
    'Notification',
    Object.assign(class Notification {}, {
      permission: opcoes.permissao ?? 'default',
      requestPermission,
    }),
  )

  return { registration, serviceWorker, requestPermission }
}

describe('useNotificacoesPush', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('informa quando o navegador não suporta push', () => {
    vi.stubGlobal('window', {})
    vi.stubGlobal('navigator', {})

    const push = useNotificacoesPush()

    expect(push.suportado).toBe(false)
    expect(push.estado.value).toBe('Este navegador não oferece notificações push.')
  })

  it('carrega configuração desabilitada no servidor', async () => {
    instalarNavegadorPush()
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: false,
      chavePublica: null,
    })
    const push = useNotificacoesPush()

    await push.carregar()

    expect(push.habilitadoNoServidor.value).toBe(false)
    expect(push.inscrito.value).toBe(false)
    expect(push.estado.value).toBe(
      'O envio de notificações ainda não foi configurado no servidor.',
    )
    expect(push.carregando.value).toBe(false)
  })

  it('registra assinatura existente ao carregar', async () => {
    const existente = assinatura()
    const { serviceWorker } = instalarNavegadorPush({ assinaturaExistente: existente })
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: true,
      chavePublica: 'AQID',
    })
    const push = useNotificacoesPush()

    await push.carregar()

    expect(serviceWorker.register).toHaveBeenCalledWith('/service-worker.js')
    expect(registrarAssinaturaPush).toHaveBeenCalledWith(existente.toJSON())
    expect(push.inscrito.value).toBe(true)
    expect(push.estado.value).toBe('Lembretes push ativados neste navegador.')
  })

  it('mantém inscrito falso quando não há assinatura existente', async () => {
    instalarNavegadorPush()
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: true,
      chavePublica: 'AQID',
    })
    const push = useNotificacoesPush()

    await push.carregar()

    expect(registrarAssinaturaPush).not.toHaveBeenCalled()
    expect(push.inscrito.value).toBe(false)
  })

  it('finaliza carregamento mesmo com erro', async () => {
    instalarNavegadorPush()
    vi.mocked(obterConfiguracaoPush).mockRejectedValue(new Error('falha'))
    const push = useNotificacoesPush()

    await expect(push.carregar()).rejects.toThrow('falha')
    expect(push.carregando.value).toBe(false)
  })

  it('não ativa sem suporte, configuração ou chave', async () => {
    vi.stubGlobal('window', {})
    vi.stubGlobal('navigator', {})
    const push = useNotificacoesPush()

    await push.ativar()

    expect(push.processando.value).toBe(false)
  })

  it('não ativa quando a permissão é negada', async () => {
    const { requestPermission } = instalarNavegadorPush({ permissao: 'denied' })
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: true,
      chavePublica: 'AQID',
    })
    const push = useNotificacoesPush()
    await push.carregar()

    await push.ativar()

    expect(requestPermission).toHaveBeenCalled()
    expect(push.permissao.value).toBe('denied')
    expect(push.inscrito.value).toBe(false)
    expect(push.estado.value).toBe(
      'As notificações estão bloqueadas nas permissões do navegador.',
    )
    expect(push.processando.value).toBe(false)
  })

  it('ativa e registra assinatura quando a permissão é concedida', async () => {
    const nova = assinatura()
    const { registration, requestPermission } = instalarNavegadorPush()
    registration.pushManager.subscribe.mockResolvedValue(nova)
    requestPermission.mockResolvedValue('granted')
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: true,
      chavePublica: 'AQID',
    })
    const push = useNotificacoesPush()
    await push.carregar()

    await push.ativar()

    expect(registration.pushManager.subscribe).toHaveBeenCalledWith({
      userVisibleOnly: true,
      applicationServerKey: new Uint8Array([1, 2, 3]),
    })
    expect(registrarAssinaturaPush).toHaveBeenCalledWith(nova.toJSON())
    expect(push.inscrito.value).toBe(true)
    expect(push.estado.value).toBe('Lembretes push ativados neste navegador.')
    expect(push.processando.value).toBe(false)
  })

  it('desativa e remove assinatura existente', async () => {
    const existente = assinatura()
    const { serviceWorker } = instalarNavegadorPush({ assinaturaExistente: existente })
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: true,
      chavePublica: 'AQID',
    })
    const push = useNotificacoesPush()
    await push.carregar()

    await push.desativar()

    expect(serviceWorker.getRegistration).toHaveBeenCalledWith('/service-worker.js')
    expect(removerAssinaturaPush).toHaveBeenCalledWith(existente.endpoint)
    expect(existente.unsubscribe).toHaveBeenCalled()
    expect(push.inscrito.value).toBe(false)
    expect(push.processando.value).toBe(false)
  })

  it('desativa sem remover quando não há assinatura', async () => {
    const { registration } = instalarNavegadorPush()
    registration.pushManager.getSubscription.mockResolvedValue(null)
    vi.mocked(obterConfiguracaoPush).mockResolvedValue({
      habilitado: true,
      chavePublica: 'AQID',
    })
    const push = useNotificacoesPush()
    await push.carregar()

    await push.desativar()

    expect(removerAssinaturaPush).not.toHaveBeenCalled()
    expect(push.inscrito.value).toBe(false)
  })
})
