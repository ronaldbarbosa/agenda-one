import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import MenuAcoesAtividade from '../components/MenuAcoesAtividade.vue'
import type { AtividadeNaSemana } from '../utils'

function atividade(overrides: Partial<AtividadeNaSemana> = {}): AtividadeNaSemana {
  return {
    chave: 'at-1-2026-12-04T14:00:00.000Z',
    id: 'at-1',
    titulo: 'Reunião',
    descricao: null,
    inicio: new Date('2026-12-04T14:00:00.000Z'),
    fim: new Date('2026-12-04T15:00:00.000Z'),
    status: 1,
    dataInicioOriginal: '2026-12-04T14:00:00.000Z',
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    recorrente: false,
    ...overrides,
  }
}

function montar(item: AtividadeNaSemana, disabled = false) {
  return mount(MenuAcoesAtividade, { props: { atividade: item, disabled } })
}

function botao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

describe('MenuAcoesAtividade', () => {
  it('emite ações de uma atividade não recorrente agendada', async () => {
    const item = atividade()
    const wrapper = montar(item)

    await wrapper.find('summary').trigger('click')
    expect(wrapper.find('details').attributes()).toHaveProperty('open')

    await botao(wrapper, 'Editar').trigger('click')
    await botao(wrapper, 'Confirmar').trigger('click')
    await botao(wrapper, 'Cancelar atividade').trigger('click')
    await botao(wrapper, 'Excluir').trigger('click')

    expect(wrapper.emitted('editar')).toEqual([[item]])
    expect(wrapper.emitted('alterarStatus')).toEqual([
      ['at-1', 'confirmacao'],
      ['at-1', 'cancelamento'],
    ])
    expect(wrapper.emitted('excluir')).toEqual([[item]])
  })

  it('emite ações de série para atividade recorrente confirmada', async () => {
    const item = atividade({ id: 'at-2', recorrente: true, status: 2 })
    const wrapper = montar(item)

    await botao(wrapper, 'Concluir série').trigger('click')
    await botao(wrapper, 'Cancelar série').trigger('click')
    await botao(wrapper, 'Editar recorrência').trigger('click')
    await botao(wrapper, 'Encerrar série').trigger('click')

    expect(wrapper.emitted('alterarStatus')).toEqual([
      ['at-2', 'conclusao'],
      ['at-2', 'cancelamento'],
    ])
    expect(wrapper.emitted('gerenciarRecorrencia')).toEqual([[item]])
    expect(wrapper.emitted('encerrarRecorrencia')).toEqual([[item]])
  })

  it('respeita o estado desabilitado', () => {
    const wrapper = montar(atividade(), true)

    expect(wrapper.find('summary').attributes('aria-disabled')).toBe('true')
    expect(wrapper.find('summary').attributes('tabindex')).toBe('-1')
    expect(wrapper.findAll('button').every((item) => item.attributes('disabled') !== undefined)).toBe(
      true,
    )
  })

  it('fecha ao clicar fora do menu ou pressionar Escape', async () => {
    const wrapper = montar(atividade(), false)
    const details = wrapper.find('details').element as HTMLDetailsElement

    await wrapper.find('summary').trigger('click')
    expect(details.open).toBe(true)

    document.body.click()
    expect(details.open).toBe(false)

    await wrapper.find('summary').trigger('click')
    expect(details.open).toBe(true)

    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))
    expect(details.open).toBe(false)

    wrapper.unmount()
  })
})
