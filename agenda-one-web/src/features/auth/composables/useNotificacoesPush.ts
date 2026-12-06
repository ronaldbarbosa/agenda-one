import { computed, ref } from 'vue'
import {
  obterConfiguracaoPush,
  registrarAssinaturaPush,
  removerAssinaturaPush,
} from '../api/notificacoesApi'

function chaveVapidParaBytes(chave: string): Uint8Array<ArrayBuffer> {
  const complemento = '='.repeat((4 - (chave.length % 4)) % 4)
  const base64 = (chave + complemento).replace(/-/g, '+').replace(/_/g, '/')
  const binario = atob(base64)
  const bytes = new Uint8Array(binario.length)
  for (let indice = 0; indice < binario.length; indice += 1) bytes[indice] = binario.charCodeAt(indice)
  return bytes
}

export function useNotificacoesPush() {
  const carregando = ref(false)
  const processando = ref(false)
  const habilitadoNoServidor = ref(false)
  const chavePublica = ref<string | null>(null)
  const inscrito = ref(false)
  const suportado = typeof window !== 'undefined' && 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window
  const permissao = ref<NotificationPermission>(suportado ? Notification.permission : 'default')
  const estado = computed(() => {
    if (!suportado) return 'Este navegador não oferece notificações push.'
    if (!habilitadoNoServidor.value) return 'O envio de notificações ainda não foi configurado no servidor.'
    if (permissao.value === 'denied') return 'As notificações estão bloqueadas nas permissões do navegador.'
    return inscrito.value ? 'Lembretes push ativados neste navegador.' : 'Ative para receber lembretes neste navegador.'
  })

  async function carregar() {
    carregando.value = true
    try {
      const configuracao = await obterConfiguracaoPush()
      habilitadoNoServidor.value = configuracao.habilitado
      chavePublica.value = configuracao.chavePublica
      permissao.value = suportado ? Notification.permission : 'default'
      if (suportado && configuracao.habilitado) {
        const registration = await navigator.serviceWorker.register('/service-worker.js')
        const subscription = await registration.pushManager.getSubscription()
        inscrito.value = Boolean(subscription)
        if (subscription) await registrarAssinaturaPush(subscription.toJSON())
      }
    } finally {
      carregando.value = false
    }
  }

  async function ativar() {
    if (!suportado || !habilitadoNoServidor.value || !chavePublica.value) return
    processando.value = true
    try {
      const result = await Notification.requestPermission()
      permissao.value = result
      if (result !== 'granted') return
      const registration = await navigator.serviceWorker.ready
      const subscription = await registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: chaveVapidParaBytes(chavePublica.value),
      })
      await registrarAssinaturaPush(subscription.toJSON())
      inscrito.value = true
    } finally {
      processando.value = false
    }
  }

  async function desativar() {
    processando.value = true
    try {
      const registration = await navigator.serviceWorker.getRegistration('/service-worker.js')
      const subscription = await registration?.pushManager.getSubscription()
      if (subscription) {
        await removerAssinaturaPush(subscription.endpoint)
        await subscription.unsubscribe()
      }
      inscrito.value = false
    } finally {
      processando.value = false
    }
  }

  return { carregando, processando, habilitadoNoServidor, inscrito, suportado, permissao, estado, carregar, ativar, desativar }
}
