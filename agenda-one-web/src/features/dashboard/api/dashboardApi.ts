import { apiRequest } from '../../../shared/lib/httpClient'
import type {
  AcaoStatusAtividade,
  Agenda,
  AgendaCompartilhamento,
  Atividade,
  CriarAgenda,
  CriarAtividade,
  ConfiguracaoRecorrencia,
  FeriadoNacional,
  Ocorrencia,
  PagedResult,
  Recorrencia,
} from '../types'

const pageSize = 100

export async function listarFeriados(inicio: Date, fim: Date): Promise<FeriadoNacional[]> {
  const params = new URLSearchParams({ dataInicio: dataLocal(inicio), dataFim: dataLocal(fim) })
  return apiRequest<FeriadoNacional[]>(`/feriados?${params.toString()}`)
}

export async function listarAgendas(): Promise<Agenda[]> {
  return listarTodasAsPaginas<Agenda>('/agendas')
}

export async function listarAtividades(
  agendaId: string,
  inicio: Date,
  fim: Date,
): Promise<Atividade[]> {
  const params = new URLSearchParams({
    agendaId,
    dataInicio: inicio.toISOString(),
    dataFim: fim.toISOString(),
  })
  return listarTodasAsPaginas<Atividade>(`/atividades?${params.toString()}`)
}

export function criarAgenda(dados: CriarAgenda): Promise<Agenda> {
  return apiRequest<Agenda>('/agendas', {
    method: 'POST',
    body: JSON.stringify(dados),
  })
}

export function atualizarAgenda(id: string, dados: CriarAgenda): Promise<Agenda> {
  return apiRequest<Agenda>(`/agendas/${id}`, {
    method: 'PUT',
    body: JSON.stringify(dados),
  })
}

export function alterarAtivacaoAgenda(id: string, ativo: boolean): Promise<Agenda> {
  return apiRequest<Agenda>(`/agendas/${id}/ativacao`, {
    method: 'PATCH',
    body: JSON.stringify({ ativo }),
  })
}

export function excluirAgenda(id: string): Promise<void> {
  return apiRequest<void>(`/agendas/${id}`, { method: 'DELETE' })
}

export function listarCompartilhamentos(agendaId: string): Promise<AgendaCompartilhamento[]> {
  return apiRequest<AgendaCompartilhamento[]>(`/agendas/${agendaId}/compartilhamentos`)
}

export function compartilharAgenda(agendaId: string, email: string): Promise<AgendaCompartilhamento> {
  return apiRequest<AgendaCompartilhamento>(`/agendas/${agendaId}/compartilhamentos`, {
    method: 'POST',
    body: JSON.stringify({ email }),
  })
}

export function revogarCompartilhamento(agendaId: string, email: string): Promise<void> {
  const params = new URLSearchParams({ email })
  return apiRequest<void>(`/agendas/${agendaId}/compartilhamentos?${params.toString()}`, {
    method: 'DELETE',
  })
}

export function obterRecorrencia(atividadeId: string): Promise<Recorrencia> {
  return apiRequest<Recorrencia>(`/atividades/${atividadeId}/recorrencia`)
}

export function atualizarRecorrencia(
  atividadeId: string,
  dados: Pick<Recorrencia, 'tipoRecorrencia' | 'dataFim'>,
): Promise<Recorrencia> {
  return apiRequest<Recorrencia>(`/atividades/${atividadeId}/recorrencia`, {
    method: 'PUT',
    body: JSON.stringify(dados),
  })
}

export function encerrarRecorrencia(atividadeId: string): Promise<void> {
  return apiRequest<void>(`/atividades/${atividadeId}/recorrencia`, { method: 'DELETE' })
}

export function criarAtividade(
  dados: CriarAtividade,
  recorrencia?: ConfiguracaoRecorrencia | null,
): Promise<Atividade> {
  return apiRequest<Atividade>('/atividades', {
    method: 'POST',
    body: JSON.stringify({
      ...dados,
      tipoRecorrencia: recorrencia?.tipoRecorrencia ?? null,
      dataFimRecorrencia: recorrencia?.dataFim ?? null,
    }),
  })
}

export function atualizarAtividade(
  id: string,
  dados: Omit<CriarAtividade, 'agendaId'>,
): Promise<Atividade> {
  return apiRequest<Atividade>(`/atividades/${id}`, {
    method: 'PUT',
    body: JSON.stringify(dados),
  })
}

export function atualizarOcorrenciaAtividade(
  id: string,
  dataInicioOriginal: string,
  dados: Omit<CriarAtividade, 'agendaId'>,
): Promise<Ocorrencia> {
  return apiRequest<Ocorrencia>(`/atividades/${id}/ocorrencias`, {
    method: 'PUT',
    body: JSON.stringify({ atividadeId: id, dataInicioOriginal, ...dados }),
  })
}

export function excluirAtividade(id: string): Promise<void> {
  return apiRequest<void>(`/atividades/${id}`, { method: 'DELETE' })
}

export function excluirOcorrenciaAtividade(id: string, dataInicioOriginal: string): Promise<void> {
  const params = new URLSearchParams({ dataInicioOriginal })
  return apiRequest<void>(`/atividades/${id}/ocorrencias?${params.toString()}`, {
    method: 'DELETE',
  })
}

export function alterarStatusAtividade(id: string, acao: AcaoStatusAtividade): Promise<Atividade> {
  return apiRequest<Atividade>(`/atividades/${id}/${acao}`, { method: 'PATCH' })
}

async function listarTodasAsPaginas<T>(caminho: string): Promise<T[]> {
  const separator = caminho.includes('?') ? '&' : '?'
  const primeira = await apiRequest<PagedResult<T>>(
    `${caminho}${separator}pagina=1&tamanhoPagina=${pageSize}`,
  )
  const itens = [...primeira.itens]

  for (let pagina = 2; pagina <= primeira.totalPaginas; pagina += 1) {
    const proxima = await apiRequest<PagedResult<T>>(
      `${caminho}${separator}pagina=${pagina}&tamanhoPagina=${pageSize}`,
    )
    itens.push(...proxima.itens)
  }

  return itens
}

function dataLocal(data: Date): string {
  const pad = (valor: number) => String(valor).padStart(2, '0')
  return `${data.getFullYear()}-${pad(data.getMonth() + 1)}-${pad(data.getDate())}`
}
