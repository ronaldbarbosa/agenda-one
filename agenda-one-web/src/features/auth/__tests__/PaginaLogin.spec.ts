import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { defineComponent, nextTick } from 'vue'
import PaginaLogin from '../pages/PaginaLogin.vue'
import { useAuthStore } from '../stores/authStore'

const mocks = vi.hoisted(() => ({
  route: { query: {} as Record<string, string> },
  replace: vi.fn<(...args: unknown[]) => unknown>(),
  push: vi.fn<(...args: unknown[]) => unknown>(),
  entrarNaConta: vi.fn<(...args: unknown[]) => unknown>(),
  limparErro: vi.fn<() => void>(),
}))

vi.mock('vue-router', () => ({
  useRoute: () => mocks.route,
  useRouter: () => ({ replace: mocks.replace, push: mocks.push }),
}))

vi.mock('../composables/useAuth', () => ({
  useAuth: () => ({
    carregando: { value: false },
    erro: { value: '' },
    entrarNaConta: mocks.entrarNaConta,
    limparErro: mocks.limparErro,
  }),
}))

const FormularioLoginStub = defineComponent({
  name: 'FormularioLogin',
  emits: ['submit', 'cadastro', 'update:email'],
  template: `
    <div>
      <input class="email" :value="email" @input="$emit('update:email', $event.target.value)" />
      <button class="entrar" @click="$emit('submit', { email: 'maria@teste.com', senha: 'senha' })">Entrar</button>
      <button class="cadastro" @click="$emit('cadastro')">Cadastro</button>
      <span class="sucesso">{{ String(sucessoCadastro) }}</span>
    </div>
  `,
  props: {
    email: { type: String, default: '' },
    sucessoCadastro: { type: Boolean, default: false },
  },
})

function montar() {
  return mount(PaginaLogin, {
    global: {
      plugins: [createPinia()],
      stubs: {
        LayoutComMarca: { template: '<div><slot /></div>' },
        FormularioLogin: FormularioLoginStub,
      },
    },
  })
}

describe('PaginaLogin', () => {
  beforeEach(() => {
    setActivePinia(createPinia())
    mocks.route.query = {}
    vi.clearAllMocks()
  })

  it('redireciona para o destino interno após entrar', async () => {
    mocks.route.query = { redirect: '/minha-conta' }
    mocks.entrarNaConta.mockResolvedValue(true)
    const wrapper = montar()

    await wrapper.find('.entrar').trigger('click')
    await flushPromises()

    expect(mocks.entrarNaConta).toHaveBeenCalledWith({
      email: 'maria@teste.com',
      senha: 'senha',
    })
    expect(mocks.replace).toHaveBeenCalledWith('/minha-conta')
  })

  it('ignora destinos externos ou malformados', async () => {
    mocks.route.query = { redirect: 'https://externo.test' }
    mocks.entrarNaConta.mockResolvedValue(true)
    const wrapper = montar()

    await wrapper.find('.entrar').trigger('click')
    await flushPromises()

    expect(mocks.replace).toHaveBeenCalledWith({ name: 'dashboard' })
  })

  it('não redireciona quando o login falha', async () => {
    mocks.entrarNaConta.mockResolvedValue(false)
    const wrapper = montar()

    await wrapper.find('.entrar').trigger('click')
    await flushPromises()

    expect(mocks.replace).not.toHaveBeenCalled()
  })

  it('vai para o cadastro limpando o erro', async () => {
    const wrapper = montar()

    await wrapper.find('.cadastro').trigger('click')

    expect(mocks.limparErro).toHaveBeenCalled()
    expect(mocks.push).toHaveBeenCalledWith({ name: 'cadastro' })
  })

  it('mantém email compartilhado com o store', async () => {
    const wrapper = montar()
    const auth = useAuthStore()
    auth.email = 'compartilhado@teste.com'
    await nextTick()

    expect(wrapper.find('.email').element).toHaveProperty('value', 'compartilhado@teste.com')
    await wrapper.find('.email').setValue('novo@teste.com')
    expect(auth.email).toBe('novo@teste.com')
  })

  it('sinaliza sucesso de cadastro pela query', () => {
    mocks.route.query = { cadastro: 'sucesso' }
    const wrapper = montar()

    expect(wrapper.find('.sucesso').text()).toBe('true')
  })
})
