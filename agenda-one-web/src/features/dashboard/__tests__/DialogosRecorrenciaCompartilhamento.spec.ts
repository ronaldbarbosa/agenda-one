import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import DialogoCompartilhamentosAgenda from '../components/DialogoCompartilhamentosAgenda.vue'
import DialogoRecorrencia from '../components/DialogoRecorrencia.vue'
import type { Agenda, AgendaCompartilhamento, Recorrencia } from '../types'
import { DialogStub, stubs } from './componentStubs'

const agenda: Agenda = {
  id: 'agenda-1',
  usuarioId: 'u1',
  titulo: 'Trabalho',
  descricao: null,
  permiteFeriados: false,
  notificarCompartilhados: false,
  duracaoMinimaAtividade: null,
  duracaoMaximaAtividade: null,
  ativo: true,
}

const recorrencia: Recorrencia = {
  id: 'r1',
  atividadeId: 'at-1',
  tipoRecorrencia: 2,
  dataFim: '2026-12-31',
  ativo: true,
}

function compartilhamento(overrides: Partial<AgendaCompartilhamento>): AgendaCompartilhamento {
  return {
    id: 'c1',
    agendaId: 'agenda-1',
    usuarioId: 'u2',
    email: 'joao@teste.com',
    ativo: true,
    ...overrides,
  }
}

function botao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

describe('DialogoRecorrencia', () => {
  it('preenche recorrência e envia fim do dia', async () => {
    const wrapper = mount(DialogoRecorrencia, {
      props: {
        visible: true,
        recorrencia,
        tituloAtividade: 'Reunião',
        salvando: false,
        erro: '',
      },
      global: { stubs },
    })

    expect(wrapper.text()).toContain('Altere a frequência ou a data final de Reunião.')
    const novaData = new Date(2027, 0, 15)
    await wrapper.find('#recorrencia-frequencia').setValue('4')
    await wrapper.find('#recorrencia-data-fim').setValue(novaData.toISOString())
    await wrapper.find('form').trigger('submit')

    const esperado = new Date(novaData)
    esperado.setHours(23, 59, 59, 999)
    expect(wrapper.emitted('submit')?.[0]?.[0]).toEqual({
      tipoRecorrencia: 4,
      dataFim: esperado.toISOString(),
    })

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false]])
  })

  it('bloqueia envio sem recorrência, cancela e exibe erro', async () => {
    const wrapper = mount(DialogoRecorrencia, {
      props: {
        visible: true,
        recorrencia: null,
        tituloAtividade: 'Reunião',
        salvando: false,
        erro: 'falha',
      },
      global: { stubs },
    })

    await wrapper.find('form').trigger('submit')
    await botao(wrapper, 'Cancelar').trigger('click')

    expect(wrapper.emitted('submit')).toBeUndefined()
    expect(wrapper.emitted('update:visible')).toEqual([[false]])
    expect(wrapper.text()).toContain('falha')
    expect(botao(wrapper, 'Salvar série').attributes('disabled')).toBeDefined()
  })
})

describe('DialogoCompartilhamentosAgenda', () => {
  function montar(overrides: Record<string, unknown> = {}) {
    return mount(DialogoCompartilhamentosAgenda, {
      props: {
        visible: true,
        agenda,
        compartilhamentos: [
          compartilhamento({ id: 'c1', email: 'ativo@teste.com', ativo: true }),
          compartilhamento({ id: 'c2', email: 'inativo@teste.com', ativo: false }),
        ],
        salvando: false,
        erro: '',
        sucesso: '',
        ...overrides,
      },
      global: { stubs },
    })
  }

  it('lista acessos e permite compartilhar e revogar', async () => {
    const wrapper = montar({ erro: 'erro', sucesso: 'sucesso' })

    expect(wrapper.text()).toContain('Acessos concedidos')
    expect(wrapper.text()).toContain('ativo@teste.com')
    expect(wrapper.text()).toContain('Acesso revogado')
    expect(wrapper.text()).toContain('erro')
    expect(wrapper.text()).toContain('sucesso')

    await wrapper.find('#compartilhamento-email').setValue('  novo@teste.com  ')
    await wrapper.find('form').trigger('submit')
    await botao(wrapper, 'Revogar').trigger('click')
    await botao(wrapper, 'Reativar').trigger('click')

    expect(wrapper.emitted('compartilhar')).toEqual([
      ['novo@teste.com'],
      ['inativo@teste.com'],
    ])
    expect(wrapper.emitted('revogar')).toEqual([['ativo@teste.com']])
  })

  it('mostra lista vazia e limpa email ao reabrir', async () => {
    const wrapper = montar({ compartilhamentos: [] })

    expect(wrapper.text()).toContain('Esta agenda ainda não foi compartilhada.')
    await wrapper.find('#compartilhamento-email').setValue('novo@teste.com')
    await wrapper.setProps({ visible: false })
    await wrapper.setProps({ visible: true })

    expect((wrapper.find('#compartilhamento-email').element as HTMLInputElement).value).toBe('')

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false]])
  })
})
