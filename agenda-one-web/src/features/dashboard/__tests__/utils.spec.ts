import { describe, expect, it } from 'vitest'
import type { Atividade } from '../types'
import {
  chaveDaData,
  expandirAtividades,
  formatarHora,
  formatarPeriodo,
  gerarDiasDaSemana,
  segundaDaSemana,
} from '../utils'

function atividade(overrides: Partial<Atividade> = {}): Atividade {
  return {
    id: 'atividade-1',
    agendaId: 'agenda-1',
    titulo: 'Atividade',
    descricao: null,
    dataInicio: '2026-12-04T14:00:00.000Z',
    dataFim: '2026-12-04T14:30:00.000Z',
    status: 1,
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    ocorrencias: null,
    recorrente: false,
    ...overrides,
  }
}

describe('utilitários do calendário', () => {
  it('gera a segunda-feira da semana e sete dias consecutivos', () => {
    const segunda = segundaDaSemana(new Date(2026, 11, 4, 16, 45))
    const dias = gerarDiasDaSemana(segunda)

    expect(segunda).toEqual(new Date(2026, 10, 30, 0, 0, 0, 0))
    expect(dias).toHaveLength(7)
    expect(dias.map(chaveDaData)).toEqual([
      '2026-11-30',
      '2026-12-01',
      '2026-12-02',
      '2026-12-03',
      '2026-12-04',
      '2026-12-05',
      '2026-12-06',
    ])
  })

  it('formata a chave local da data com mês e dia preenchidos', () => {
    expect(chaveDaData(new Date(2026, 0, 5))).toBe('2026-01-05')
  })

  it('expande ocorrências recorrentes e ordena todas pelo início', () => {
    const resultado = expandirAtividades([
      atividade({
        id: 'recorrente',
        recorrente: true,
        ocorrencias: [
          {
            dataInicioOriginal: '2026-12-05T14:00:00.000Z',
            dataInicio: '2026-12-05T14:00:00.000Z',
            dataFim: '2026-12-05T14:30:00.000Z',
            titulo: 'Segundo encontro',
            descricao: null,
            permiteConflito: false,
            antecedenciaNotificacaoMinutos: 10,
          },
          {
            dataInicioOriginal: '2026-12-03T14:00:00.000Z',
            dataInicio: '2026-12-03T14:00:00.000Z',
            dataFim: '2026-12-03T14:30:00.000Z',
            titulo: 'Primeiro encontro',
            descricao: 'Detalhes',
            permiteConflito: true,
            antecedenciaNotificacaoMinutos: null,
          },
        ],
      }),
      atividade({ id: 'avulsa', titulo: 'Atividade avulsa', dataInicio: '2026-12-04T12:00:00.000Z' }),
    ])

    expect(resultado.map(({ titulo }) => titulo)).toEqual([
      'Primeiro encontro',
      'Atividade avulsa',
      'Segundo encontro',
    ])
    expect(resultado[0]).toMatchObject({
      id: 'recorrente',
      chave: 'recorrente-2026-12-03T14:00:00.000Z',
      recorrente: true,
      permiteConflito: true,
    })
    expect(resultado[1]).toMatchObject({ id: 'avulsa', recorrente: false })
  })

  it('formata hora e lida com recorrente sem ocorrências', () => {
    expect(formatarHora(new Date(2026, 11, 4, 14, 30))).toBe('14:30')
    expect(expandirAtividades([atividade({ recorrente: true, ocorrencias: null })])).toEqual([])
  })

  it('formata um período dentro do mesmo mês e entre meses diferentes', () => {
    expect(formatarPeriodo(new Date(2026, 11, 1), new Date(2026, 11, 7))).toBe(
      '1–7 de dezembro de 2026',
    )
    expect(formatarPeriodo(new Date(2026, 10, 30), new Date(2026, 11, 6))).toContain('30 de nov.')
  })
})
