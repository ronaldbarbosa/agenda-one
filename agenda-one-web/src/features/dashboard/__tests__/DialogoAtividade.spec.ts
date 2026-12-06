import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import DialogoAtividade from '../components/DialogoAtividade.vue'
import type { Agenda, Atividade } from '../types'
import { DialogStub, stubs } from './componentStubs'

const inicioFuturo = new Date(Date.now() + 7 * 24 * 60 * 60 * 1000)
inicioFuturo.setSeconds(0, 0)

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

const atividade: Atividade = {
  id: 'at-1',
  agendaId: 'agenda-1',
  titulo: 'Original',
  descricao: 'Descrição original',
  dataInicio: inicioFuturo.toISOString(),
  dataFim: new Date(inicioFuturo.getTime() + 60 * 60 * 1000).toISOString(),
  status: 1,
  permiteConflito: true,
  antecedenciaNotificacaoMinutos: 10,
  ocorrencias: null,
  recorrente: false,
}

async function montar(overrides: Record<string, unknown> = {}) {
  const wrapper = mount(DialogoAtividade, {
    props: {
      visible: false,
      agenda,
      atividade: null,
      horarioInicial: inicioFuturo.toISOString(),
      inicioMinimo: null,
      inicioMaximo: null,
      salvando: false,
      erro: '',
      ...overrides,
    },
    global: { stubs },
  })
  await wrapper.setProps({ visible: true })
  return wrapper
}

function botao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

describe('DialogoAtividade', () => {
  it('cria atividade recorrente com valores padrão', async () => {
    const wrapper = await montar()

    expect(wrapper.text()).toContain('Adicione uma atividade em Trabalho.')
    expect(wrapper.find('#atividade-titulo').attributes('value')).toBe('')

    await wrapper.find('#atividade-titulo').setValue('  Planejamento  ')
    await wrapper.find('#atividade-descricao').setValue('  Detalhes  ')
    await wrapper.find('#atividade-recorrente').setValue(true)
    expect(wrapper.text()).toContain('Ocorrências em feriados nacionais serão ignoradas')
    await wrapper.find('#atividade-frequencia').setValue('3')
    await wrapper.find('form').trigger('submit')

    const enviado = wrapper.emitted('submit')?.[0]?.[0]
    expect(enviado).toMatchObject({
      agendaId: 'agenda-1',
      titulo: 'Planejamento',
      descricao: 'Detalhes',
      permiteConflito: false,
      antecedenciaNotificacaoMinutos: null,
    })
    expect(enviado?.dataInicio).toBe(inicioFuturo.toISOString())
    expect(enviado?.recorrencia).toMatchObject({ tipoRecorrencia: 3 })
    expect(enviado?.recorrencia?.dataFim).toBeTruthy()
  })

  it('edita atividade existente e permite cancelar', async () => {
    const wrapper = await montar({ atividade })

    expect(wrapper.text()).toContain('Edite uma atividade em Trabalho.')
    expect((wrapper.find('#atividade-titulo').element as HTMLInputElement).value).toBe('Original')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toMatchObject({
      titulo: 'Original',
      descricao: 'Descrição original',
      permiteConflito: true,
      antecedenciaNotificacaoMinutos: 10,
      recorrencia: null,
    })

    await botao(wrapper, 'Cancelar').trigger('click')
    expect(wrapper.emitted('update:visible')).toEqual([[false]])
  })

  it('bloqueia duração fora dos limites e início no passado', async () => {
    const wrapper = await montar({
      agenda: {
        ...agenda,
        duracaoMinimaAtividade: '01:00:00',
        duracaoMaximaAtividade: '02:00:00',
      },
    })
    await wrapper.find('#atividade-titulo').setValue('Reunião')
    const inicio = new Date(Date.now() + 7 * 24 * 60 * 60 * 1000)
    await wrapper.find('#atividade-inicio').setValue(inicio.toISOString())
    await wrapper
      .find('#atividade-fim')
      .setValue(new Date(inicio.getTime() + 30 * 60 * 1000).toISOString())
    await wrapper.find('form').trigger('submit')

    expect(wrapper.text()).toContain('A duração precisa ficar entre 60 e 120 minutos.')
    expect(wrapper.emitted('submit')).toBeUndefined()
    expect(botao(wrapper, 'Criar atividade').attributes('disabled')).toBeDefined()

    await wrapper.setProps({ visible: false })
    await wrapper.setProps({ horarioInicial: new Date(Date.now() - 60_000).toISOString(), visible: true })
    expect(wrapper.text()).toContain('O início precisa estar no futuro.')
  })

  it('não renderiza formulário sem agenda e exibe erro', async () => {
    const wrapper = await montar({ agenda: null, erro: 'Falha ao salvar' })

    expect(wrapper.find('form').exists()).toBe(false)
    expect(wrapper.text()).not.toContain('Falha ao salvar')
  })

  it('valida fim anterior, limites individuais e durações inválidas', async () => {
    const inicio = new Date(Date.now() + 7 * 24 * 60 * 60 * 1000)

    const minima = await montar({
      agenda: { ...agenda, duracaoMinimaAtividade: '01:00:00' },
    })
    await minima.find('#atividade-titulo').setValue('Reunião')
    await minima.find('#atividade-inicio').setValue(inicio.toISOString())
    await minima
      .find('#atividade-fim')
      .setValue(new Date(inicio.getTime() - 30 * 60 * 1000).toISOString())
    expect(minima.text()).toContain('A data de fim precisa ser posterior à de início.')

    await minima
      .find('#atividade-fim')
      .setValue(new Date(inicio.getTime() + 30 * 60 * 1000).toISOString())
    expect(minima.text()).toContain('A duração mínima é de 60 minutos.')

    const maxima = await montar({
      agenda: { ...agenda, duracaoMaximaAtividade: '00:30:00' },
    })
    await maxima.find('#atividade-titulo').setValue('Reunião')
    await maxima.find('#atividade-inicio').setValue(inicio.toISOString())
    await maxima
      .find('#atividade-fim')
      .setValue(new Date(inicio.getTime() + 60 * 60 * 1000).toISOString())
    expect(maxima.text()).toContain('A duração máxima é de 30 minutos.')

    const invalida = await montar({
      agenda: {
        ...agenda,
        duracaoMinimaAtividade: 'inválido',
        duracaoMaximaAtividade: 'inválido',
      },
    })
    await invalida.find('#atividade-titulo').setValue('Reunião')
    await invalida.find('#atividade-inicio').setValue(inicio.toISOString())
    await invalida
      .find('#atividade-fim')
      .setValue(new Date(inicio.getTime() + 60 * 60 * 1000).toISOString())
    expect(invalida.text()).toContain('A duração precisa ficar entre 0 e 0 minutos.')
  })

  it('ajusta recorrência, exibe erro e envia os campos editados', async () => {
    const wrapper = await montar({ horarioInicial: null, erro: 'Falha ao salvar' })

    expect(wrapper.text()).toContain('Falha ao salvar')
    await wrapper.find('#atividade-recorrente').setValue(true)
    expect(wrapper.text()).toContain('A última data escolhida é inclusiva.')
    await wrapper.find('#atividade-frequencia').setValue('4')

    const inicio = new Date(Date.now() + 60 * 24 * 60 * 60 * 1000)
    await wrapper.find('#atividade-titulo').setValue('Planejamento')
    await wrapper.find('#atividade-inicio').setValue(inicio.toISOString())
    await wrapper
      .find('#atividade-fim')
      .setValue(new Date(inicio.getTime() + 60 * 60 * 1000).toISOString())
    await wrapper.find('#atividade-lembrete').setValue('15')
    await wrapper.find('#atividade-conflito').setValue(true)
    const fimRecorrencia = new Date(inicio.getTime() + 30 * 24 * 60 * 60 * 1000)
    await wrapper.find('#atividade-fim-recorrencia').setValue(fimRecorrencia.toISOString())
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toMatchObject({
      titulo: 'Planejamento',
      permiteConflito: true,
      antecedenciaNotificacaoMinutos: 15,
      recorrencia: { tipoRecorrencia: 4 },
    })

    wrapper.findComponent(DialogStub).vm.$emit('update:visible', false)
    expect(wrapper.emitted('update:visible')).toEqual([[false]])
  })
})
