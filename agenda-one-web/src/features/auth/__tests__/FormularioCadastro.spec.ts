import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import FormularioCadastro from '../components/FormularioCadastro.vue'
import { stubs } from '../../dashboard/__tests__/componentStubs'

function montar(props: Record<string, unknown> = {}) {
  return mount(FormularioCadastro, {
    props: {
      email: '',
      carregando: false,
      erro: '',
      ...props,
    },
    global: { stubs },
  })
}

describe('FormularioCadastro', () => {
  it('envia os dados quando as senhas coincidem', async () => {
    const wrapper = montar({ email: 'maria@teste.com' })
    await wrapper.find('#nome-cadastro').setValue('Maria')
    await wrapper.find('#senha-cadastro').setValue('segredo')
    await wrapper.find('#confirmar-senha').setValue('segredo')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')?.[0]?.[0]).toEqual({
      nome: 'Maria',
      email: 'maria@teste.com',
      senha: 'segredo',
    })
  })

  it('bloqueia envio quando as senhas não coincidem', async () => {
    const wrapper = montar()
    await wrapper.find('#senha-cadastro').setValue('segredo')
    await wrapper.find('#confirmar-senha').setValue('outra')
    await wrapper.find('form').trigger('submit')

    expect(wrapper.text()).toContain('As senhas não coincidem.')
    expect(wrapper.find('button[type="submit"]').attributes('disabled')).toBeDefined()
    expect(wrapper.emitted('submit')).toBeUndefined()
  })

  it('emite alteração de email, erro e evento de login', async () => {
    const wrapper = montar({ erro: 'Email já cadastrado.' })

    await wrapper.find('#email-cadastro').setValue('novo@teste.com')
    await wrapper.find('.text-button').trigger('click')

    expect(wrapper.emitted('update:email')?.[0]).toEqual(['novo@teste.com'])
    expect(wrapper.text()).toContain('Email já cadastrado.')
    expect(wrapper.emitted('login')).toHaveLength(1)
  })

  it('indica visualmente quando a senha atende aos requisitos', async () => {
    const wrapper = montar()

    expect(wrapper.text()).toContain('Requisitos para criar sua senha')
    expect(wrapper.find('.password-requirements-box').classes()).not.toContain('is-valid')

    await wrapper.find('#senha-cadastro').setValue('abc')
    expect(wrapper.find('.password-requirements-box').classes()).not.toContain('is-valid')

    await wrapper.find('#senha-cadastro').setValue('Senha1!')
    expect(wrapper.text()).toContain('Senha atende aos requisitos')
    expect(wrapper.find('.password-requirements-box').classes()).toContain('is-valid')
    expect(wrapper.findAll('.password-requirements li.met')).toHaveLength(5)
  })
})
