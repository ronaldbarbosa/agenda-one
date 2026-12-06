import { ref } from 'vue'
import { useAuthStore } from '../stores/authStore'
import type { DadosCadastro, DadosLogin } from '../types'

export function useAuth() {
  const carregando = ref(false)
  const erro = ref('')
  const store = useAuthStore()

  async function entrarNaConta(dados: DadosLogin): Promise<boolean> {
    return executar(() => store.entrar(dados))
  }

  async function criarConta(dados: DadosCadastro): Promise<boolean> {
    return executar(() => store.cadastrar(dados))
  }

  function sair() {
    store.sair()
    erro.value = ''
  }

  function limparErro() {
    erro.value = ''
  }

  async function executar(acao: () => Promise<void>): Promise<boolean> {
    erro.value = ''
    carregando.value = true
    try {
      await acao()
      return true
    } catch (error) {
      erro.value = error instanceof Error ? error.message : 'Ocorreu um erro. Tente novamente.'
      return false
    } finally {
      carregando.value = false
    }
  }

  return { carregando, erro, entrarNaConta, criarConta, sair, limparErro }
}
