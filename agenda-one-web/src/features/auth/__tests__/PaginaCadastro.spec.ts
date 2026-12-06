import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { defineComponent } from 'vue'
import PaginaCadastro from '../pages/PaginaCadastro.vue'
import { useAuthStore } from '../stores/authStore'

const mocks = vi.hoisted(() => ({
  replace: vi.fn<(...args: unknown[]) => unknown>(),
  push: vi.fn<(...args: unknown[]) => unknown>(),
  criarConta: vi.fn<(...args: unknown[]) => unknown>(),
  limparErro: vi.fn<() => void>(),
}))

vi.mock('vue-router', () => ({
  useRouter: () => ({ replace: mocks.replace, push: mocks.push }),
}))

vi.mock('../composables/useAuth', () => ({
  useAuth: () => ({
    carregando: { value: false },
    erro: { value: '' },
    criarConta: mocks.criarConta,
    limparErro: mocks.limparErro,
  }),
}))

const FormularioCadastroStub = defineComponent({
  name: 'FormularioCadastro',
  emits: ['submit', 'login', 'update:email'],
  template: `
    <div>
      <input class="email" :value="email" @input="$emit('update:email', $event.target.value)" />
      <button class="criar" @click="$emit('submit', { nome: 'Maria', email: 'maria@teste.com', senha: 'senha' })">Criar</button>
      <button class="login" @click="$emit('login')">Entrar</button>
    </div>
  `,
  props: {
    email: { type: String, default: '' },
  },
})

function montar() {
  return mount(PaginaCadastro, {
    global: {
      plugins: [createPinia()],
      stubs: {
        LayoutComMarca: { template: '<div><slot /></div>' },
        FormularioCadastro: FormularioCadastroStub,
      },
    },
  })
}

describe('PaginaCadastro', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    vi.clearAllMocks()
  })

  it('redireciona para login após cadastro com sucesso', async () => {
    mocks.criarConta.mockResolvedValue(true)
    const wrapper = montar()

    await wrapper.find('.criar').trigger('click')
    await flushPromises()

    expect(mocks.criarConta).toHaveBeenCalledWith({
      nome: 'Maria',
      email: 'maria@teste.com',
      senha: 'senha',
    })
    expect(mocks.replace).toHaveBeenCalledWith({
      name: 'login',
      query: { cadastro: 'sucesso' },
    })
  })

  it('não redireciona quando o cadastro falha', async () => {
    mocks.criarConta.mockResolvedValue(false)
    const wrapper = montar()

    await wrapper.find('.criar').trigger('click')
    await flushPromises()

    expect(mocks.replace).not.toHaveBeenCalled()
  })

  it('vai para login limpando o erro', async () => {
    const wrapper = montar()

    await wrapper.find('.login').trigger('click')

    expect(mocks.limparErro).toHaveBeenCalled()
    expect(mocks.push).toHaveBeenCalledWith({ name: 'login' })
  })

  it('compartilha email com o store', async () => {
    const wrapper = montar()
    const auth = useAuthStore()
    await wrapper.find('.email').setValue('novo@teste.com')

    expect(auth.email).toBe('novo@teste.com')
  })
})
