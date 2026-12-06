import { ref } from 'vue'
import {
  alterarStatusAtividade,
  alterarAtivacaoAgenda,
  atualizarRecorrencia as atualizarRecorrenciaApi,
  atualizarAgenda,
  atualizarAtividade,
  atualizarOcorrenciaAtividade,
  criarAgenda,
  criarAtividade,
  excluirAtividade,
  excluirAgenda,
  encerrarRecorrencia as encerrarRecorrenciaApi,
  excluirOcorrenciaAtividade,
  listarFeriados,
  listarAgendas,
  listarCompartilhamentos,
  listarAtividades,
  obterRecorrencia as obterRecorrenciaApi,
  compartilharAgenda as compartilharAgendaApi,
  revogarCompartilhamento as revogarCompartilhamentoApi,
} from '../api/dashboardApi'
import type {
  AcaoStatusAtividade,
  Agenda,
  Atividade,
  ConfiguracaoRecorrencia,
  CriarAgenda,
  CriarAtividade,
  FeriadoNacional,
  AgendaCompartilhamento,
  Recorrencia,
} from '../types'

export function useDashboard() {
  const agendas = ref<Agenda[]>([])
  const atividades = ref<Atividade[]>([])
  const feriados = ref<FeriadoNacional[]>([])
  const erroFeriados = ref('')
  const carregandoAgendas = ref(false)
  const carregandoAtividades = ref(false)
  const salvando = ref(false)
  const erro = ref('')
  let pedidoAtividades = 0
  let pedidoFeriados = 0

  async function carregarAgendas(): Promise<boolean> {
    carregandoAgendas.value = true
    erro.value = ''
    try {
      agendas.value = await listarAgendas()
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      carregandoAgendas.value = false
    }
  }

  async function carregarAtividades(agendaId: string, inicio: Date, fim: Date) {
    const idPedido = ++pedidoAtividades
    if (!agendaId) {
      atividades.value = []
      carregandoAtividades.value = false
      return
    }

    carregandoAtividades.value = true
    erro.value = ''
    try {
      const resultado = await listarAtividades(agendaId, inicio, fim)
      if (idPedido === pedidoAtividades) atividades.value = resultado
    } catch (error) {
      if (idPedido === pedidoAtividades) {
        erro.value = mensagem(error)
        atividades.value = []
      }
    } finally {
      if (idPedido === pedidoAtividades) carregandoAtividades.value = false
    }
  }

  async function carregarFeriados(inicio: Date, fim: Date) {
    const idPedido = ++pedidoFeriados
    erroFeriados.value = ''
    try {
      const resultado = await listarFeriados(inicio, fim)
      if (idPedido === pedidoFeriados) feriados.value = resultado
    } catch (error) {
      if (idPedido === pedidoFeriados) {
        feriados.value = []
        erroFeriados.value = mensagem(error)
      }
    }
  }

  async function salvarAgenda(dados: CriarAgenda): Promise<Agenda | null> {
    salvando.value = true
    erro.value = ''
    try {
      const agenda = await criarAgenda(dados)
      agendas.value = [...agendas.value, agenda]
      return agenda
    } catch (error) {
      erro.value = mensagem(error)
      return null
    } finally {
      salvando.value = false
    }
  }

  async function editarAgenda(id: string, dados: CriarAgenda): Promise<Agenda | null> {
    salvando.value = true
    erro.value = ''
    try {
      const agenda = await atualizarAgenda(id, dados)
      agendas.value = agendas.value.map((item) => (item.id === id ? agenda : item))
      return agenda
    } catch (error) {
      erro.value = mensagem(error)
      return null
    } finally {
      salvando.value = false
    }
  }

  async function definirAgendaAtiva(id: string, ativo: boolean): Promise<Agenda | null> {
    salvando.value = true
    erro.value = ''
    try {
      const agenda = await alterarAtivacaoAgenda(id, ativo)
      agendas.value = agendas.value.map((item) => (item.id === id ? agenda : item))
      return agenda
    } catch (error) {
      erro.value = mensagem(error)
      return null
    } finally {
      salvando.value = false
    }
  }

  async function removerAgenda(id: string): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await excluirAgenda(id)
      agendas.value = agendas.value.filter((agenda) => agenda.id !== id)
      atividades.value = []
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function carregarCompartilhamentos(agendaId: string): Promise<AgendaCompartilhamento[] | null> {
    erro.value = ''
    try {
      return await listarCompartilhamentos(agendaId)
    } catch (error) {
      erro.value = mensagem(error)
      return null
    }
  }

  async function compartilharComUsuario(agendaId: string, email: string): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await compartilharAgendaApi(agendaId, email)
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function revogarAcessoAgenda(agendaId: string, email: string): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await revogarCompartilhamentoApi(agendaId, email)
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function carregarRecorrencia(atividadeId: string): Promise<Recorrencia | null> {
    erro.value = ''
    try {
      return await obterRecorrenciaApi(atividadeId)
    } catch (error) {
      erro.value = mensagem(error)
      return null
    }
  }

  async function salvarRecorrencia(
    atividadeId: string,
    dados: Pick<Recorrencia, 'tipoRecorrencia' | 'dataFim'>,
  ): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await atualizarRecorrenciaApi(atividadeId, dados)
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function encerrarSerieRecorrente(atividadeId: string): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await encerrarRecorrenciaApi(atividadeId)
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function salvarAtividade(
    dados: CriarAtividade,
    id?: string,
    recorrencia?: ConfiguracaoRecorrencia | null,
  ): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      if (id) {
        const atualizada = await atualizarAtividade(id, {
          titulo: dados.titulo,
          descricao: dados.descricao,
          dataInicio: dados.dataInicio,
          dataFim: dados.dataFim,
          permiteConflito: dados.permiteConflito,
          antecedenciaNotificacaoMinutos: dados.antecedenciaNotificacaoMinutos,
        })
        substituirAtividade(atualizada)
      } else {
        const criada = await criarAtividade(dados, recorrencia)
        substituirAtividade(criada)
      }
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function mudarStatusAtividade(id: string, acao: AcaoStatusAtividade): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      const atualizada = await alterarStatusAtividade(id, acao)
      substituirAtividade(atualizada)
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function salvarOcorrencia(
    id: string,
    dataInicioOriginal: string,
    dados: CriarAtividade,
  ): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      const ocorrencia = await atualizarOcorrenciaAtividade(id, dataInicioOriginal, {
        titulo: dados.titulo,
        descricao: dados.descricao,
        dataInicio: dados.dataInicio,
        dataFim: dados.dataFim,
        permiteConflito: dados.permiteConflito,
        antecedenciaNotificacaoMinutos: dados.antecedenciaNotificacaoMinutos,
      })
      const atividade = atividades.value.find((item) => item.id === id)
      if (atividade) {
        const ocorrencias = (atividade.ocorrencias ?? []).filter(
          (item) => item.dataInicioOriginal !== dataInicioOriginal,
        )
        atividades.value = atividades.value.map((item) =>
          item.id === id
            ? { ...item, recorrente: true, ocorrencias: [...ocorrencias, ocorrencia] }
            : item,
        )
      }
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function removerAtividade(id: string): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await excluirAtividade(id)
      atividades.value = atividades.value.filter((atividade) => atividade.id !== id)
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  async function removerOcorrencia(id: string, dataInicioOriginal: string): Promise<boolean> {
    salvando.value = true
    erro.value = ''
    try {
      await excluirOcorrenciaAtividade(id, dataInicioOriginal)
      atividades.value = atividades.value.map((atividade) =>
        atividade.id === id
          ? {
              ...atividade,
              recorrente: true,
              ocorrencias: (atividade.ocorrencias ?? []).filter(
                (ocorrencia) => ocorrencia.dataInicioOriginal !== dataInicioOriginal,
              ),
            }
          : atividade,
      )
      return true
    } catch (error) {
      erro.value = mensagem(error)
      return false
    } finally {
      salvando.value = false
    }
  }

  function substituirAtividade(atualizada: Atividade) {
    const existente = atividades.value.find((atividade) => atividade.id === atualizada.id)
    atividades.value = existente
      ? atividades.value.map((atividade) =>
          atividade.id === atualizada.id
            ? {
                ...atualizada,
                recorrente: existente.recorrente,
                ocorrencias: existente.ocorrencias,
              }
            : atividade,
        )
      : [...atividades.value, atualizada]
  }

  function limparErro() {
    erro.value = ''
  }

  return {
    agendas,
    atividades,
    feriados,
    erroFeriados,
    carregandoAgendas,
    carregandoAtividades,
    salvando,
    erro,
    carregarAgendas,
    carregarAtividades,
    carregarFeriados,
    salvarAgenda,
    editarAgenda,
    definirAgendaAtiva,
    removerAgenda,
    carregarCompartilhamentos,
    compartilharComUsuario,
    revogarAcessoAgenda,
    carregarRecorrencia,
    salvarRecorrencia,
    encerrarSerieRecorrente,
    salvarAtividade,
    salvarOcorrencia,
    mudarStatusAtividade,
    removerAtividade,
    removerOcorrencia,
    limparErro,
  }
}

function mensagem(error: unknown) {
  return error instanceof Error ? error.message : 'Ocorreu um erro. Tente novamente.'
}
