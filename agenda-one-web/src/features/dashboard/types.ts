export type StatusAtividade = 1 | 2 | 3 | 4
export type AcaoStatusAtividade = 'confirmacao' | 'conclusao' | 'cancelamento'
export type TipoRecorrencia = 1 | 2 | 3 | 4

export interface Agenda {
  id: string
  usuarioId: string
  titulo: string
  descricao: string | null
  permiteFeriados: boolean
  notificarCompartilhados: boolean
  duracaoMinimaAtividade: string | null
  duracaoMaximaAtividade: string | null
  ativo: boolean
}

export interface AgendaCompartilhamento {
  id: string
  agendaId: string
  usuarioId: string
  email: string
  ativo: boolean
}

export interface Recorrencia {
  id: string
  atividadeId: string
  tipoRecorrencia: TipoRecorrencia
  dataFim: string
  ativo: boolean
}

export interface Ocorrencia {
  dataInicioOriginal: string
  dataInicio: string
  dataFim: string
  titulo: string
  descricao: string | null
  permiteConflito: boolean
  antecedenciaNotificacaoMinutos: number | null
}

export interface Atividade {
  id: string
  agendaId: string
  titulo: string
  descricao: string | null
  dataInicio: string
  dataFim: string
  status: StatusAtividade
  permiteConflito: boolean
  antecedenciaNotificacaoMinutos: number | null
  ocorrencias: Ocorrencia[] | null
  recorrente: boolean
}

export interface PagedResult<T> {
  itens: T[]
  pagina: number
  tamanhoPagina: number
  total: number
  totalPaginas: number
}

export interface CriarAgenda {
  titulo: string
  descricao: string | null
  permiteFeriados: boolean
  duracaoMinimaAtividade: string | null
  duracaoMaximaAtividade: string | null
  notificarCompartilhados: boolean
}

export interface CriarAtividade {
  agendaId: string
  titulo: string
  descricao: string | null
  dataInicio: string
  dataFim: string
  permiteConflito: boolean
  antecedenciaNotificacaoMinutos: number | null
}

export interface ConfiguracaoRecorrencia {
  tipoRecorrencia: TipoRecorrencia
  dataFim: string
}

export interface FeriadoNacional {
  data: string
  nome: string
}

export type SalvarAtividade = CriarAtividade & {
  recorrencia: ConfiguracaoRecorrencia | null
}
