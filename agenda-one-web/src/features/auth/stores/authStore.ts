import { computed, ref } from 'vue'
import { defineStore } from 'pinia'
import {
  alterarAtivacaoConta as alterarAtivacaoContaApi,
  alterarSenha as alterarSenhaApi,
  atualizarPerfil as atualizarPerfilApi,
  cadastrar as cadastrarApi,
  entrar as entrarApi,
  excluirConta as excluirContaApi,
} from '../api/authApi'
import type { DadosCadastro, DadosLogin, Sessao, Usuario } from '../types'
import {
  clearSession,
  getSession,
  hasValidRefreshToken,
  saveSession,
} from '../../../shared/lib/session'

export const useAuthStore = defineStore('auth', () => {
  const sessao = ref<Sessao | null>(getSession<Usuario>())
  const email = ref('')
  const usuario = computed<Usuario | null>(() => sessao.value?.usuario ?? null)
  const autenticado = computed(() => {
    const atual = sessao.value
    const expiraEm = atual ? new Date(atual.expiraEm).getTime() : Number.NaN
    const acessoValido = Number.isFinite(expiraEm) && expiraEm > Date.now()
    return Boolean(atual?.token && (acessoValido || hasValidRefreshToken(atual)))
  })

  async function entrar(dados: DadosLogin) {
    const resposta = await entrarApi(dados)
    sessao.value = resposta
    saveSession(resposta)
    email.value = dados.email
  }

  async function cadastrar(dados: DadosCadastro) {
    await cadastrarApi(dados)
    email.value = dados.email
  }

  async function atualizarPerfil(dados: Pick<Usuario, 'nome' | 'email'>) {
    const usuarioAtualizado = await atualizarPerfilApi(dados)
    if (sessao.value) {
      sessao.value = { ...sessao.value, usuario: usuarioAtualizado }
      saveSession(sessao.value)
    }
    email.value = usuarioAtualizado.email
    return usuarioAtualizado
  }

  async function alterarSenha(dados: { senhaAtual: string; novaSenha: string }) {
    await alterarSenhaApi(dados)
  }

  async function alterarAtivacao(ativo: boolean) {
    const usuarioAtualizado = await alterarAtivacaoContaApi(ativo)
    if (sessao.value) {
      sessao.value = { ...sessao.value, usuario: usuarioAtualizado }
      saveSession(sessao.value)
    }
    return usuarioAtualizado
  }

  async function excluirConta() {
    await excluirContaApi()
    sair()
  }

  function restaurarSessao() {
    sessao.value = getSession<Usuario>()
  }

  function sair() {
    clearSession()
    sessao.value = null
    email.value = ''
  }

  if (typeof window !== 'undefined') {
    window.addEventListener('agenda-one:unauthorized', sair)
    window.addEventListener('agenda-one:session-updated', restaurarSessao)
  }

  return {
    sessao,
    email,
    usuario,
    autenticado,
    entrar,
    cadastrar,
    atualizarPerfil,
    alterarSenha,
    alterarAtivacao,
    excluirConta,
    restaurarSessao,
    sair,
  }
})
