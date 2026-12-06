import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import DialogoEncerrarRecorrencia from '../components/DialogoEncerrarRecorrencia.vue'
import DialogoEscopoAtividade from '../components/DialogoEscopoAtividade.vue'
import DialogoExcluirAgenda from '../components/DialogoExcluirAgenda.vue'
import DialogoExcluirAtividade from '../components/DialogoExcluirAtividade.vue'
import { DialogStub, stubs } from './componentStubs'

function botao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

describe('diálogos de confirmação', () => {
  it('escolhe o escopo de uma atividade recorrente', async () => {
    const wrapper = mount(DialogoEscopoAtividade, {
      props: { visible: true, titulo: 'Reunião', acao: 'editar' },
      global: { stubs },
    })

    expect(wrapper.text()).toContain('Onde deseja aplicar a edição de')
    expect(wrapper.text()).toContain('Editar a série inteira aplica')
    await botao(wrapper, 'Editar somente esta ocorrência').trigger('click')
    await botao(wrapper, 'Editar a série inteira').trigger('click')

    expect(wrapper.emitted('selecionar')).toEqual([['ocorrencia'], ['serie']])

    await wrapper.setProps({ acao: 'excluir' })
    expect(wrapper.text()).toContain('O que deseja excluir de')
    expect(wrapper.text()).not.toContain('Editar a série inteira aplica')

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false]])
  })

  it('confirma e cancela a exclusão da agenda', async () => {
    const wrapper = mount(DialogoExcluirAgenda, {
      props: { visible: true, titulo: 'Trabalho', salvando: false, erro: 'falha' },
      global: { stubs },
    })

    expect(wrapper.text()).toContain('A agenda Trabalho')
    expect(wrapper.text()).toContain('falha')
    await botao(wrapper, 'Manter agenda').trigger('click')
    await botao(wrapper, 'Excluir agenda').trigger('click')

    expect(wrapper.emitted('update:visible')).toEqual([[false]])
    expect(wrapper.emitted('confirmar')).toHaveLength(1)

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false], [false]])
  })

  it('adapta a exclusão para série ou ocorrência', async () => {
    const wrapper = mount(DialogoExcluirAtividade, {
      props: {
        visible: true,
        titulo: 'Reunião',
        escopo: 'ocorrencia',
        salvando: false,
        erro: '',
      },
      global: { stubs },
    })

    expect(wrapper.text()).toContain('Esta ocorrência de Reunião')
    await botao(wrapper, 'Manter atividade').trigger('click')
    await botao(wrapper, 'Excluir ocorrência').trigger('click')

    await wrapper.setProps({ escopo: 'serie', erro: 'falha' })
    expect(wrapper.text()).toContain('toda a série serão removidas')
    expect(wrapper.text()).toContain('falha')

    expect(wrapper.emitted('update:visible')).toEqual([[false]])
    expect(wrapper.emitted('confirmar')).toHaveLength(1)

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false], [false]])
  })

  it('confirma e cancela o encerramento da recorrência', async () => {
    const wrapper = mount(DialogoEncerrarRecorrencia, {
      props: { visible: true, tituloAtividade: 'Reunião', salvando: false, erro: 'falha' },
      global: { stubs },
    })

    expect(wrapper.text()).toContain('A série de Reunião')
    expect(wrapper.text()).toContain('falha')
    await botao(wrapper, 'Manter série').trigger('click')
    await botao(wrapper, 'Encerrar série').trigger('click')

    expect(wrapper.emitted('update:visible')).toEqual([[false]])
    expect(wrapper.emitted('confirmar')).toHaveLength(1)

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false], [false]])
  })
})
