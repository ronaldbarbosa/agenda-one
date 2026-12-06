import type { Agenda, Atividade, CriarAgenda, CriarAtividade } from '../../types'

export function agenda(overrides: Partial<Agenda> = {}): Agenda {
  return {
    id: 'agenda-1',
    usuarioId: 'u1',
    titulo: 'Trabalho',
    descricao: null,
    permiteFeriados: false,
    notificarCompartilhados: false,
    duracaoMinimaAtividade: null,
    duracaoMaximaAtividade: null,
    ativo: true,
    ...overrides,
  }
}

export function atividade(overrides: Partial<Atividade> = {}): Atividade {
  return {
    id: 'at-1',
    agendaId: 'agenda-1',
    titulo: 'Reunião',
    descricao: null,
    dataInicio: '2026-12-04T14:00:00.000Z',
    dataFim: '2026-12-04T15:00:00.000Z',
    status: 1,
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    ocorrencias: null,
    recorrente: false,
    ...overrides,
  }
}

export const dadosAgenda: CriarAgenda = {
  titulo: 'Trabalho',
  descricao: null,
  permiteFeriados: false,
  notificarCompartilhados: false,
  duracaoMinimaAtividade: null,
  duracaoMaximaAtividade: null,
}

export const dadosAtividade: CriarAtividade = {
  agendaId: 'agenda-1',
  titulo: 'Reunião',
  descricao: null,
  dataInicio: '2026-12-04T14:00:00.000Z',
  dataFim: '2026-12-04T15:00:00.000Z',
  permiteConflito: false,
  antecedenciaNotificacaoMinutos: null,
}
