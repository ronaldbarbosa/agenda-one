import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import FormularioLogin from '../components/FormularioLogin.vue'
import { stubs } from '../../dashboard/__tests__/componentStubs'

function montar(props: Record<string, unknown> = {}) {
  return mount(FormularioLogin, {
    props: {
      email: '',
      carregando: false,
      erro: '',
      sucessoCadastro: false,
      ...props,
    },
    global: { stubs },
  })
}

describe('FormularioLogin', () => {
  it('emite alteração de email e dados do formulário', async () => {
    const wrapper = montar({ email: 'maria@teste.com' })
    await wrapper.find('#senha-login').setValue('segredo')
    await wrapper.find('form').trigger('submit')
    expect(wrapper.emitted('submit')?.[0]?.[0]).toEqual({
      email: 'maria@teste.com',
      senha: 'segredo',
    })

    await wrapper.find('#email-login').setValue('novo@teste.com')
    expect(wrapper.emitted('update:email')?.[0]).toEqual(['novo@teste.com'])
  })

  it('exibe mensagens de sucesso e erro', () => {
    const wrapper = montar({ sucessoCadastro: true, erro: 'Credenciais inválidas.' })

    expect(wrapper.text()).toContain('Conta criada. Entre com seu email e senha.')
    expect(wrapper.text()).toContain('Credenciais inválidas.')
  })

  it('emite evento para criar conta', async () => {
    const wrapper = montar()

    await wrapper.find('.text-button').trigger('click')

    expect(wrapper.emitted('cadastro')).toHaveLength(1)
  })
})
