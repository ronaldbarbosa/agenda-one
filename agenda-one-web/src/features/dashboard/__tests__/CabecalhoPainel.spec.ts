import { mount } from '@vue/test-utils'
import { describe, expect, it } from 'vitest'
import CabecalhoPainel from '../components/CabecalhoPainel.vue'

const usuario = { id: '1', nome: 'maria', email: 'maria@teste.com', ativo: true }

describe('CabecalhoPainel', () => {
  it('exibe usuário e emite ações do menu', async () => {
    const wrapper = mount(CabecalhoPainel, { props: { usuario } })

    expect(wrapper.text()).toContain('maria')
    expect(wrapper.find('.user-avatar').text()).toBe('M')
    expect(wrapper.find('.account-trigger').attributes('aria-label')).toBe(
      'Abrir menu da conta de maria',
    )

    const botoes = wrapper.findAll('.account-dropdown button')
    await botoes[0]!.trigger('click')
    await botoes[1]!.trigger('click')

    expect(wrapper.emitted('abrir-conta')).toHaveLength(1)
    expect(wrapper.emitted('logout')).toHaveLength(1)
  })
})
