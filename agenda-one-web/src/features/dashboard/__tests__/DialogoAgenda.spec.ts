import { mount } from '@vue/test-utils'
import { nextTick } from 'vue'
import { describe, expect, it } from 'vitest'
import DialogoAgenda from '../components/DialogoAgenda.vue'
import type { Agenda } from '../types'
import { DialogStub, stubs } from './componentStubs'

const agendaExistente: Agenda = {
  id: 'agenda-1',
  usuarioId: 'usuario-1',
  titulo: 'Trabalho',
  descricao: 'Agenda profissional',
  permiteFeriados: true,
  notificarCompartilhados: true,
  duracaoMinimaAtividade: '00:15:00',
  duracaoMaximaAtividade: '01:30:00',
  ativo: true,
}

function montar(props: Partial<InstanceType<typeof DialogoAgenda>['$props']> = {}) {
  return mount(DialogoAgenda, {
    props: { visible: false, salvando: false, erro: '', ...props },
    global: { stubs },
  })
}

function botao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

describe('DialogoAgenda', () => {
  it('permite criar uma agenda sem limites de duração e deixa lembretes compartilhados desligados', async () => {
    const wrapper = montar()
    await wrapper.setProps({ visible: true })
    await wrapper.find('#agenda-titulo').setValue('  Pessoal  ')
    await wrapper.find('#agenda-descricao').setValue('  Rotina e compromissos  ')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toEqual({
      titulo: 'Pessoal',
      descricao: 'Rotina e compromissos',
      permiteFeriados: false,
      notificarCompartilhados: false,
      duracaoMinimaAtividade: null,
      duracaoMaximaAtividade: null,
    })
  })

  it('preenche os limites ao editar e impede uma duração máxima menor que a mínima', async () => {
    const wrapper = montar({ agenda: agendaExistente })
    await wrapper.setProps({ visible: true })
    await nextTick()

    expect((wrapper.find('#agenda-titulo').element as HTMLInputElement).value).toBe('Trabalho')
    expect((wrapper.find('#duracao-minima').element as HTMLInputElement).value).toBe('15')
    expect((wrapper.find('#duracao-maxima').element as HTMLInputElement).value).toBe('90')
    expect((wrapper.find('#agenda-notificar-compartilhados').element as HTMLInputElement).checked).toBe(
      true,
    )

    await wrapper.find('#duracao-minima').setValue('120')
    expect(wrapper.text()).toContain('A duração máxima deve ser igual ou maior que a mínima.')
    expect(wrapper.find('button[type="submit"]').attributes('disabled')).toBeDefined()
    expect(wrapper.emitted('submit')).toBeUndefined()
  })

  it('valida o título, converte durações e fecha o diálogo', async () => {
    const wrapper = montar({ agenda: agendaExistente, erro: 'Falha ao salvar' })
    await wrapper.setProps({ visible: true })
    await nextTick()
    expect(wrapper.text()).toContain('Falha ao salvar')

    await wrapper.find('#agenda-titulo').setValue('')
    await wrapper.find('form').trigger('submit')
    expect(wrapper.emitted('submit')).toBeUndefined()

    await wrapper.find('#agenda-titulo').setValue('  Equipe  ')
    await wrapper.find('#agenda-descricao').setValue('')
    await wrapper.find('#duracao-minima').setValue('30')
    await wrapper.find('#duracao-maxima').setValue('120')
    await wrapper.find('#permite-feriados').setValue(false)
    await wrapper.find('#agenda-notificar-compartilhados').setValue(false)
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toMatchObject({
      titulo: 'Equipe',
      descricao: null,
      permiteFeriados: false,
      notificarCompartilhados: false,
      duracaoMinimaAtividade: '00:30:00',
      duracaoMaximaAtividade: '02:00:00',
    })

    await botao(wrapper, 'Cancelar').trigger('click')
    await wrapper.setProps({ visible: false })
    await wrapper.setProps({ visible: true })
    await nextTick()
    expect((wrapper.find('#agenda-titulo').element as HTMLInputElement).value).toBe('Trabalho')

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false], [false]])
  })

  it('interpreta durações em dias', async () => {
    const wrapper = montar({
      agenda: {
        ...agendaExistente,
        duracaoMinimaAtividade: '1.02:30:00',
        duracaoMaximaAtividade: '00:00:00',
      },
    })
    await wrapper.setProps({ visible: true })
    await nextTick()

    expect((wrapper.find('#duracao-minima').element as HTMLInputElement).value).toBe('1590')
    expect((wrapper.find('#duracao-maxima').element as HTMLInputElement).value).toBe('0')
  })
})
