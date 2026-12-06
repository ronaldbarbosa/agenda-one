import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import ListaAgendaSemanal from '../components/ListaAgendaSemanal.vue'
import type { AtividadeNaSemana } from '../utils'
import { chaveDaData, gerarDiasDaSemana } from '../utils'
import { stubs } from './componentStubs'

const inicioSemana = new Date(2026, 10, 30)
const dias = gerarDiasDaSemana(inicioSemana)
const selecionado = chaveDaData(new Date(2026, 11, 4))

function atividade(overrides: Partial<AtividadeNaSemana> = {}): AtividadeNaSemana {
  return {
    chave: 'at-1-2026-12-04',
    id: 'at-1',
    titulo: 'Reunião',
    descricao: 'Planejamento',
    inicio: new Date(2026, 11, 4, 14, 0),
    fim: new Date(2026, 11, 4, 15, 0),
    status: 2,
    dataInicioOriginal: '2026-12-04',
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    recorrente: false,
    ...overrides,
  }
}

function montar(overrides: Record<string, unknown> = {}) {
  return mount(ListaAgendaSemanal, {
    props: {
      inicioSemana,
      dias,
      selecionado,
      atividades: [atividade()],
      feriados: [],
      carregando: false,
      podeGerenciar: true,
      salvando: false,
      ...overrides,
    },
    global: { stubs },
  })
}

describe('ListaAgendaSemanal', () => {
  it('exibe semana, feriado e atividades do dia', () => {
    const wrapper = montar({ feriados: [{ data: selecionado, nome: 'Feriado local' }] })

    expect(wrapper.text()).toContain('30 de nov. – 6 de dez. de 2026')
    expect(wrapper.findAll('.day-button')).toHaveLength(7)
    expect(wrapper.text()).toContain('Feriado local')
    expect(wrapper.text()).toContain('Reunião')
    expect(wrapper.text()).toContain('Planejamento')
    expect(wrapper.find('.tag-stub').text()).toBe('Confirmada')
    expect(wrapper.find('details').exists()).toBe(true)
  })

  it('emite navegação e seleção de dia', async () => {
    const wrapper = montar()

    await wrapper.findAll('.day-button')[0]!.trigger('click')
    await wrapper.find('[aria-label="Semana anterior"]').trigger('click')
    await wrapper.find('[aria-label="Próxima semana"]').trigger('click')
    await wrapper.findAll('button').find((item) => item.text() === 'Hoje')!.trigger('click')

    expect(wrapper.emitted('selecionarDia')?.[0]).toEqual([chaveDaData(dias[0]!)])
    expect(wrapper.emitted('anterior')).toHaveLength(1)
    expect(wrapper.emitted('proxima')).toHaveLength(1)
    expect(wrapper.emitted('hoje')).toHaveLength(1)
  })

  it('mostra carregamento e estado vazio', async () => {
    const wrapper = montar({ atividades: [], carregando: true })

    expect(wrapper.text()).toContain('Carregando atividades…')

    await wrapper.setProps({ carregando: false })
    expect(wrapper.text()).toContain('Nenhuma atividade neste dia.')
  })

  it('oculta ações quando o usuário não pode gerenciar', () => {
    const wrapper = montar({ podeGerenciar: false })

    expect(wrapper.find('details').exists()).toBe(false)
  })

  it('encaminha alteração de status do menu', async () => {
    const wrapper = montar()

    await wrapper.findAll('button').find((item) => item.text() === 'Concluir')!.trigger('click')

    expect(wrapper.emitted('alterarStatus')).toEqual([['at-1', 'conclusao']])
  })

  it('usa a data inicial quando a semana está vazia e trata dia inexistente', () => {
    const vazio = montar({ dias: [], selecionado: '1999-01-01' })
    expect(vazio.find('h2').text()).toContain('2026')
    expect(vazio.text()).toContain('Atividades')
    expect(vazio.text()).toContain('Nenhuma atividade neste dia.')
  })

  it('renderiza os demais status e encaminha todas as ações', async () => {
    const status = montar({
      atividades: [
        atividade({ chave: 'status-3', id: 'status-3', status: 3, titulo: 'Cancelada' }),
        atividade({ chave: 'status-4', id: 'status-4', status: 4, titulo: 'Concluída' }),
        atividade({ chave: 'status-5', id: 'status-5', status: 5 as AtividadeNaSemana['status'], titulo: 'Desconhecida' }),
      ],
    })
    expect(status.text()).toContain('Cancelada')
    expect(status.text()).toContain('Concluída')
    expect(status.text()).toContain('Desconhecida')

    const recorrente = atividade({
      chave: 'recorrente',
      id: 'recorrente',
      titulo: 'Série',
      status: 1,
      recorrente: true,
    })
    const wrapper = montar({ atividades: [recorrente] })

    await wrapper.findAll('button').find((item) => item.text() === 'Editar')!.trigger('click')
    await wrapper.findAll('button').find((item) => item.text() === 'Excluir')!.trigger('click')
    await wrapper
      .findAll('button')
      .find((item) => item.text() === 'Editar recorrência')!
      .trigger('click')
    await wrapper.findAll('button').find((item) => item.text() === 'Encerrar série')!.trigger('click')

    expect(wrapper.emitted('editar')).toEqual([[recorrente]])
    expect(wrapper.emitted('excluir')).toEqual([[recorrente]])
    expect(wrapper.emitted('gerenciarRecorrencia')).toEqual([[recorrente]])
    expect(wrapper.emitted('encerrarRecorrencia')).toEqual([[recorrente]])
  })
})
