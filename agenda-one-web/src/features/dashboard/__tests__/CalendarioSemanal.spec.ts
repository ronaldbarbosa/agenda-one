import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import CalendarioSemanal from '../components/CalendarioSemanal.vue'
import type { AtividadeNaSemana } from '../utils'
import { chaveDaData, gerarDiasDaSemana } from '../utils'
import { stubs } from './componentStubs'

const inicioSemana = new Date(2026, 10, 30)
const dias = gerarDiasDaSemana(inicioSemana)
const feriado = { data: chaveDaData(dias[2]!), nome: 'Feriado local' }

function atividade(overrides: Partial<AtividadeNaSemana> = {}): AtividadeNaSemana {
  return {
    chave: 'at-1',
    id: 'at-1',
    titulo: 'Reunião',
    descricao: null,
    inicio: new Date(2026, 11, 1, 9, 0),
    fim: new Date(2026, 11, 1, 10, 0),
    status: 2,
    dataInicioOriginal: '2026-12-01T09:00:00.000Z',
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    recorrente: false,
    ...overrides,
  }
}

function montar(overrides: Record<string, unknown> = {}) {
  return mount(CalendarioSemanal, {
    props: {
      inicioSemana,
      dias,
      atividades: [atividade()],
      feriados: [feriado],
      permiteFeriados: false,
      carregando: false,
      podeGerenciar: true,
      salvando: false,
      ...overrides,
    },
    global: { stubs },
  })
}

describe('CalendarioSemanal', () => {
  it('exibe semana, feriados, atividades e bloqueios', () => {
    const wrapper = montar({
      atividades: [
        atividade(),
        atividade({
          chave: 'at-2',
          id: 'at-2',
          titulo: 'Conflito',
          inicio: new Date(2026, 11, 1, 9, 30),
          fim: new Date(2026, 11, 1, 10, 30),
        }),
      ],
    })

    expect(wrapper.text()).toContain('30 de nov. – 6 de dez. de 2026')
    expect(wrapper.text()).toContain('Feriado local')
    expect(wrapper.text()).toContain('Reunião')
    expect(wrapper.text()).toContain('Conflito')
    expect(wrapper.text()).toContain('Confirmada')
    expect(wrapper.findAll('.activity-block')).toHaveLength(2)
    expect(wrapper.find('.holiday-blocked').exists()).toBe(true)
    expect(wrapper.find('.calendar-hint').exists()).toBe(true)
  })

  it('emite navegação e criação em horário livre', async () => {
    const wrapper = montar()

    await wrapper.findAll('button').find((item) => item.text() === 'Hoje')!.trigger('click')
    await wrapper.find('[aria-label="Semana anterior"]').trigger('click')
    await wrapper.find('[aria-label="Próxima semana"]').trigger('click')
    await wrapper.findAll('.time-slot')[0]!.trigger('click')

    expect(wrapper.emitted('hoje')).toHaveLength(1)
    expect(wrapper.emitted('anterior')).toHaveLength(1)
    expect(wrapper.emitted('proxima')).toHaveLength(1)
    expect(wrapper.emitted('novoHorario')?.[0]).toEqual([dias[0], 0])
  })

  it('libera horários quando a agenda permite feriados', () => {
    const wrapper = montar({ permiteFeriados: true })

    expect(wrapper.find('.holiday-blocked').exists()).toBe(false)
    expect(wrapper.findAll('.time-slot').some((item) => item.attributes('disabled') === '')).toBe(
      false,
    )
  })

  it('mostra carregamento mantendo a grade montada e oculta ações sem permissão', async () => {
    const wrapper = montar({ carregando: true })

    expect(wrapper.text()).toContain('Carregando atividades…')
    expect(wrapper.find('.calendar-loading').exists()).toBe(true)
    expect(wrapper.find('.calendar-grid').exists()).toBe(true)
    expect(wrapper.find('.calendar-hint').exists()).toBe(true)

    await wrapper.setProps({ carregando: false, podeGerenciar: false })
    expect(wrapper.find('.calendar-loading').exists()).toBe(false)
    expect(wrapper.find('details').exists()).toBe(false)
  })

  it('encaminha alteração de status do menu', async () => {
    const wrapper = montar()

    await wrapper.findAll('button').find((item) => item.text() === 'Concluir')!.trigger('click')

    expect(wrapper.emitted('alterarStatus')).toEqual([['at-1', 'conclusao']])
  })

  it('usa a própria data inicial quando a lista de dias está vazia e limita fim à meia-noite', () => {
    const vazio = montar({ dias: [] })
    expect(vazio.find('h2').text()).toContain('2026')

    const meiaNoite = montar({
      atividades: [
        atividade({
          inicio: new Date(2026, 11, 1, 23, 30),
          fim: new Date(2026, 11, 2, 0, 0),
        }),
      ],
    })
    expect(meiaNoite.findAll('.activity-block')).toHaveLength(1)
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
    expect(status.find('.activity-block.status-3').exists()).toBe(true)
    expect(status.find('.activity-block.status-4').exists()).toBe(true)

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

    expect(wrapper.emitted('editar')?.[0]?.[0]).toMatchObject(recorrente)
    expect(wrapper.emitted('excluir')?.[0]?.[0]).toMatchObject(recorrente)
    expect(wrapper.emitted('gerenciarRecorrencia')?.[0]?.[0]).toMatchObject(recorrente)
    expect(wrapper.emitted('encerrarRecorrencia')?.[0]?.[0]).toMatchObject(recorrente)
  })

  it('permite arrastar atividade para outro dia e horário mantendo a duração', async () => {
    const wrapper = montar()
    const tracks = wrapper.findAll('.day-track')
    tracks.forEach((track, indice) => {
      Object.defineProperty(track.element, 'getBoundingClientRect', {
        value: () => ({
          left: indice * 120,
          right: (indice + 1) * 120,
          top: 0,
          bottom: 1344,
          width: 120,
          height: 1344,
        }),
      })
    })

    const bloco = wrapper.find('.activity-block')
    Object.defineProperty(bloco.element, 'getBoundingClientRect', {
      value: () => ({
        left: 120,
        right: 240,
        top: 9 * 56,
        bottom: 10 * 56,
        width: 120,
        height: 56,
      }),
    })

    // Arrasta da terça 09:00 para quinta (índice 3) às 14:30 (14.5 * 56 = 812)
    bloco.element.dispatchEvent(
      new MouseEvent('pointerdown', { bubbles: true, button: 0, clientX: 150, clientY: 9 * 56 + 10 }),
    )
    window.dispatchEvent(
      new MouseEvent('pointermove', { bubbles: true, clientX: 3 * 120 + 40, clientY: 14.5 * 56 + 10 }),
    )
    await wrapper.vm.$nextTick()
    expect(wrapper.find('.activity-drop-preview').exists()).toBe(true)

    window.dispatchEvent(new MouseEvent('pointerup', { bubbles: true }))

    const emitido = wrapper.emitted('moverAtividade')?.[0] as [AtividadeNaSemana, Date, Date]
    expect(emitido).toBeDefined()
    expect(emitido[0].id).toBe('at-1')
    expect(emitido[1].getDate()).toBe(dias[3]!.getDate())
    expect(emitido[1].getHours()).toBe(14)
    expect(emitido[1].getMinutes()).toBe(30)
    expect(emitido[2].getTime() - emitido[1].getTime()).toBe(60 * 60 * 1000)
  })

  it('não move atividade ao soltar em feriado bloqueado', async () => {
    const wrapper = montar()
    const tracks = wrapper.findAll('.day-track')
    tracks.forEach((track, indice) => {
      Object.defineProperty(track.element, 'getBoundingClientRect', {
        value: () => ({
          left: indice * 120,
          right: (indice + 1) * 120,
          top: 0,
          bottom: 1344,
          width: 120,
          height: 1344,
        }),
      })
    })

    const bloco = wrapper.find('.activity-block')
    Object.defineProperty(bloco.element, 'getBoundingClientRect', {
      value: () => ({ left: 120, right: 240, top: 504, bottom: 560, width: 120, height: 56 }),
    })

    // Índice 2 é o feriado configurado no fixture
    bloco.element.dispatchEvent(
      new MouseEvent('pointerdown', { bubbles: true, button: 0, clientX: 150, clientY: 514 }),
    )
    window.dispatchEvent(
      new MouseEvent('pointermove', { bubbles: true, clientX: 2 * 120 + 40, clientY: 600 }),
    )
    await wrapper.vm.$nextTick()
    expect(wrapper.find('.activity-drop-preview.blocked').exists()).toBe(true)

    window.dispatchEvent(new MouseEvent('pointerup', { bubbles: true }))
    expect(wrapper.emitted('moverAtividade')).toBeUndefined()
  })
})
