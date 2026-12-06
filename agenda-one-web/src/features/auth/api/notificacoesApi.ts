import { apiRequest } from '../../../shared/lib/httpClient'

export interface ConfiguracaoPush {
  habilitado: boolean
  chavePublica: string | null
}

export function obterConfiguracaoPush(): Promise<ConfiguracaoPush> {
  return apiRequest<ConfiguracaoPush>('/notificacoes/configuracao')
}

export function registrarAssinaturaPush(assinatura: PushSubscriptionJSON): Promise<void> {
  return apiRequest<void>('/notificacoes/assinaturas', {
    method: 'POST',
    body: JSON.stringify({
      endpoint: assinatura.endpoint,
      chavePublica: assinatura.keys?.p256dh,
      chaveAutenticacao: assinatura.keys?.auth,
    }),
  })
}

export function removerAssinaturaPush(endpoint: string): Promise<void> {
  return apiRequest<void>('/notificacoes/assinaturas', {
    method: 'DELETE',
    body: JSON.stringify({ endpoint }),
  })
}
