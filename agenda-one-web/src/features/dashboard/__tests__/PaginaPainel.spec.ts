import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { beforeEach, describe, expect, it, vi, type Mocked } from 'vitest'
import { defineComponent } from 'vue'
import PaginaPainel from '../pages/PaginaPainel.vue'
import { useDashboard } from '../composables/useDashboard'
import { useAuthStore } from '../../auth/stores/authStore'
import { saveSession } from '../../../shared/lib/session'
import type { Agenda, Atividade, Recorrencia } from '../types'
import { expandirAtividades } from '../utils'
import { stubs } from './componentStubs'

const mocks = vi.hoisted(() => ({
  replace: vi.fn<(...args: unknown[]) => unknown>(),
  push: vi.fn<(...args: unknown[]) => unknown>(),
}))

vi.mock('vue-router', () => ({
  useRouter: () => ({ replace: mocks.replace, push: mocks.push }),
}))

vi.mock('../composables/useDashboard', async () => {
  const { ref } = await import('vue')
  const agendas = ref([
    {
      id: 'agenda-1',
      usuarioId: '1',
      titulo: 'Trabalho',
      descricao: null,
      permiteFeriados: false,
      notificarCompartilhados: false,
      duracaoMinimaAtividade: null,
      duracaoMaximaAtividade: null,
      ativo: true,
    },
  ])
  const atividades = ref([])
  const feriados = ref([])
  const erroFeriados = ref('')
  const carregandoAgendas = ref(false)
  const carregandoAtividades = ref(false)
  const salvando = ref(false)
  const erro = ref('')
  const api = {
    agendas,
    atividades,
    feriados,
    erroFeriados,
    carregandoAgendas,
    carregandoAtividades,
    salvando,
    erro,
    carregarAgendas: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    carregarAtividades: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(undefined),
    carregarFeriados: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(undefined),
    salvarAgenda: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(null),
    editarAgenda: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(null),
    definirAgendaAtiva: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    removerAgenda: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    carregarCompartilhamentos: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue([]),
    compartilharComUsuario: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    revogarAcessoAgenda: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    carregarRecorrencia: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(null),
    salvarRecorrencia: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    encerrarSerieRecorrente: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    salvarAtividade: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    salvarOcorrencia: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    mudarStatusAtividade: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    removerAtividade: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    removerOcorrencia: vi.fn<(...args: unknown[]) => unknown>().mockResolvedValue(true),
    limparErro: vi.fn<(...args: unknown[]) => unknown>(),
  }
  return { useDashboard: () => api }
})

function criarApiMock() {
  return useDashboard() as unknown as Mocked<ReturnType<typeof useDashboard>>
}

const agendaBase: Agenda = {
  id: 'agenda-1',
  usuarioId: '1',
  titulo: 'Trabalho',
  descricao: null,
  permiteFeriados: false,
  notificarCompartilhados: false,
  duracaoMinimaAtividade: null,
  duracaoMaximaAtividade: null,
  ativo: true,
}

function criarAgenda(overrides: Partial<Agenda> = {}): Agenda {
  return { ...agendaBase, ...overrides }
}

function criarAtividade(overrides: Partial<Atividade> = {}): Atividade {
  const inicio = new Date()
  inicio.setHours(10, 0, 0, 0)
  return {
    id: 'at-1',
    agendaId: 'agenda-1',
    titulo: 'Reunião',
    descricao: 'Planejamento semanal',
    dataInicio: inicio.toISOString(),
    dataFim: new Date(inicio.getTime() + 60 * 60 * 1000).toISOString(),
    status: 1,
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: 10,
    ocorrencias: null,
    recorrente: false,
    ...overrides,
  }
}

function criarRecorrente(): Atividade {
  const base = criarAtividade({
    id: 'at-recorrente',
    titulo: 'Série semanal',
    recorrente: true,
  })
  const inicio = new Date(base.dataInicio)
  return {
    ...base,
    ocorrencias: [
      {
        dataInicioOriginal: inicio.toISOString(),
        dataInicio: inicio.toISOString(),
        dataFim: new Date(inicio.getTime() + 60 * 60 * 1000).toISOString(),
        titulo: 'Série semanal',
        descricao: 'Ocorrência da série',
        permiteConflito: false,
        antecedenciaNotificacaoMinutos: null,
      },
    ],
  }
}

const recorrenciaBase: Recorrencia = {
  id: 'r1',
  atividadeId: 'at-recorrente',
  tipoRecorrencia: 2,
  dataFim: '2026-12-31',
  ativo: true,
}

function ocorrenciaDe(atividade: Atividade) {
  return expandirAtividades([atividade])[0]!
}

const CabecalhoStub = defineComponent({
  name: 'CabecalhoPainel',
  props: { usuario: { type: Object, required: true } },
  emits: ['logout', 'abrir-conta'],
  template: `
    <header>
      <button class="logout" @click="$emit('logout')">Sair</button>
      <button class="conta" @click="$emit('abrir-conta')">Conta</button>
    </header>
  `,
})

const CalendarioStub = defineComponent({
  name: 'CalendarioSemanal',
  props: {
    carregando: { type: Boolean, default: false },
    permiteFeriados: { type: Boolean, default: false },
    podeGerenciar: { type: Boolean, default: false },
  },
  emits: [
    'anterior',
    'proxima',
    'hoje',
    'novoHorario',
    'editar',
    'excluir',
    'alterarStatus',
    'gerenciarRecorrencia',
    'encerrarRecorrencia',
  ],
  template: '<div class="calendario-stub" />',
})

const ListaStub = defineComponent({
  name: 'ListaAgendaSemanal',
  props: {
    selecionado: { type: String, default: '' },
    podeGerenciar: { type: Boolean, default: false },
  },
  emits: [
    'anterior',
    'proxima',
    'hoje',
    'selecionarDia',
    'editar',
    'excluir',
    'alterarStatus',
    'gerenciarRecorrencia',
    'encerrarRecorrencia',
  ],
  template: '<div class="lista-stub" />',
})

function dialogoStub(nome: string, classe: string) {
  return defineComponent({
    name: nome,
    props: {
      visible: { type: Boolean, default: false },
      agenda: { type: Object, default: null },
      atividade: { type: Object, default: null },
      recorrencia: { type: Object, default: null },
      titulo: { type: String, default: '' },
      tituloAtividade: { type: String, default: '' },
      horarioInicial: { type: String, default: null },
      acao: { type: String, default: 'editar' },
      escopo: { type: String, default: 'serie' },
      salvando: { type: Boolean, default: false },
      erro: { type: String, default: '' },
      sucesso: { type: String, default: '' },
      compartilhamentos: { type: Array, default: () => [] },
    },
    emits: [
      'update:visible',
      'submit',
      'confirmar',
      'compartilhar',
      'revogar',
      'selecionar',
    ],
    template: `<div class="${classe}" :data-visible="String(visible)" />`,
  })
}

const MenuStub = defineComponent({
  name: 'AgendaMenu',
  props: { model: { type: Array, default: () => [] } },
  setup() {
    return { toggle: vi.fn<(...args: unknown[]) => unknown>() }
  },
  template: '<div class="menu-stub" />',
})

function montar() {
  const pinia = createPinia()
  setActivePinia(pinia)
  saveSession({
    token: 'token',
    expiraEm: new Date(Date.now() + 60_000).toISOString(),
    usuario: { id: '1', nome: 'Maria Silva', email: 'maria@teste.com', ativo: true },
  })
  return mount(PaginaPainel, {
    global: {
      plugins: [pinia],
      stubs: {
        ...stubs,
        CabecalhoPainel: CabecalhoStub,
        CalendarioSemanal: CalendarioStub,
        ListaAgendaSemanal: ListaStub,
        Menu: MenuStub,
        DialogoAgenda: dialogoStub('DialogoAgenda', 'dialogo-agenda'),
        DialogoAtividade: dialogoStub('DialogoAtividade', 'dialogo-atividade'),
        DialogoExcluirAgenda: dialogoStub('DialogoExcluirAgenda', 'dialogo-excluir-agenda'),
        DialogoCompartilhamentosAgenda: dialogoStub(
          'DialogoCompartilhamentosAgenda',
          'dialogo-compartilhamentos',
        ),
        DialogoRecorrencia: dialogoStub('DialogoRecorrencia', 'dialogo-recorrencia'),
        DialogoEncerrarRecorrencia: dialogoStub(
          'DialogoEncerrarRecorrencia',
          'dialogo-encerrar-recorrencia',
        ),
        DialogoEscopoAtividade: dialogoStub('DialogoEscopoAtividade', 'dialogo-escopo'),
        DialogoExcluirAtividade: dialogoStub('DialogoExcluirAtividade', 'dialogo-excluir-atividade'),
      },
    },
  })
}

function textoBotao(wrapper: ReturnType<typeof mount>, texto: string) {
  return wrapper.findAll('button').find((item) => item.text() === texto)!
}

type OpcaoMenu = { label?: string; command?: () => void; disabled?: boolean }

function opcoesDoMenu(wrapper: ReturnType<typeof mount>) {
  return wrapper.findComponent(MenuStub).props('model') as OpcaoMenu[]
}

function acionarMenu(wrapper: ReturnType<typeof mount>, label: string) {
  const opcao = opcoesDoMenu(wrapper).find((item) => item.label === label)
  expect(opcao).toBeDefined()
  opcao!.command?.()
}

describe('PaginaPainel', () => {
  beforeEach(() => {
    const store = new Map<string, string>()
    vi.stubGlobal('localStorage', {
      getItem: (key: string) => store.get(key) ?? null,
      setItem: (key: string, value: string) => void store.set(key, String(value)),
      removeItem: (key: string) => void store.delete(key),
      clear: () => store.clear(),
    })
    vi.clearAllMocks()
    const api = criarApiMock()
    api.agendas.value = [criarAgenda()]
    api.atividades.value = []
    api.feriados.value = []
    api.erroFeriados.value = ''
    api.carregandoAgendas.value = false
    api.carregandoAtividades.value = false
    api.salvando.value = false
    api.erro.value = ''
    vi.mocked(api.carregarAgendas).mockResolvedValue(true)
  })

  it('carrega agendas, semana e abre diálogos', async () => {
    const api = criarApiMock()
    const wrapper = montar()
    await flushPromises()

    expect(api.carregarAgendas).toHaveBeenCalledOnce()
    expect(api.carregarAtividades).toHaveBeenCalled()
    expect(api.carregarFeriados).toHaveBeenCalled()
    expect(wrapper.text()).toContain('Olá, Maria.')
    expect(wrapper.find('.calendario-stub').exists()).toBe(true)

    await textoBotao(wrapper, 'Nova atividade').trigger('click')
    expect(wrapper.find('.dialogo-atividade').attributes('data-visible')).toBe('true')

    await textoBotao(wrapper, 'Nova agenda').trigger('click')
    expect(wrapper.find('.dialogo-agenda').attributes('data-visible')).toBe('true')

    await textoBotao(wrapper, 'Lista do dia').trigger('click')
    expect(wrapper.find('.lista-stub').exists()).toBe(true)
    expect(wrapper.find('.calendario-stub').exists()).toBe(false)
  })

  it('mostra carregamento, vazio e erro de agendas', async () => {
    const api = criarApiMock()
    const wrapper = montar()
    await flushPromises()

    api.carregandoAgendas.value = true
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Carregando suas agendas…')

    api.carregandoAgendas.value = false
    api.agendas.value = []
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Comece criando uma agenda')
    await textoBotao(wrapper, 'Criar minha primeira agenda').trigger('click')
    expect(wrapper.findComponent({ name: 'DialogoAgenda' }).attributes('data-visible')).toBe(
      'true',
    )

    api.erro.value = 'falha'
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Comece criando uma agenda')
  })

  it('exibe avisos de agenda inativa e compartilhada', async () => {
    const api = criarApiMock()
    const wrapper = montar()
    await flushPromises()

    api.agendas.value = [{ ...api.agendas.value[0]!, ativo: false }]
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Esta agenda está inativa')

    api.agendas.value = [{ ...api.agendas.value[0]!, ativo: true, usuarioId: 'outro' }]
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Esta agenda foi compartilhada com você')
  })

  it('sai da conta e navega para minha conta', async () => {
    const wrapper = montar()
    await flushPromises()
    const auth = useAuthStore()

    await wrapper.find('.conta').trigger('click')
    expect(mocks.push).toHaveBeenCalledWith({ name: 'minha-conta' })

    await wrapper.find('.logout').trigger('click')
    await flushPromises()
    expect(auth.autenticado).toBe(false)
    expect(mocks.replace).toHaveBeenCalledWith({ name: 'login' })
  })

  it('cria uma agenda pelo diálogo', async () => {
    const api = criarApiMock()
    const novaAgenda = criarAgenda({ id: 'agenda-2', titulo: 'Pessoal' })
    api.salvarAgenda.mockResolvedValue(novaAgenda)
    const wrapper = montar()
    await flushPromises()

    await textoBotao(wrapper, 'Nova agenda').trigger('click')
    const dialogo = wrapper.findComponent({ name: 'DialogoAgenda' })
    expect(dialogo.attributes('data-visible')).toBe('true')

    const dados = {
      titulo: 'Pessoal',
      descricao: null,
      permiteFeriados: false,
      duracaoMinimaAtividade: null,
      duracaoMaximaAtividade: null,
      notificarCompartilhados: false,
    }
    dialogo.vm.$emit('submit', dados)
    await flushPromises()

    expect(api.salvarAgenda).toHaveBeenCalledWith(dados)
    expect(dialogo.attributes('data-visible')).toBe('false')
  })

  it('executa as opções do menu da agenda ativa', async () => {
    const api = criarApiMock()
    const wrapper = montar()
    await flushPromises()

    expect(opcoesDoMenu(wrapper).map((opcao) => opcao.label)).toEqual([
      'Editar agenda',
      'Gerenciar compartilhamentos',
      'Desativar agenda',
      undefined,
      'Excluir agenda',
    ])

    await textoBotao(wrapper, 'Gerenciar').trigger('click')

    const dialogoAgenda = wrapper.findComponent({ name: 'DialogoAgenda' })
    acionarMenu(wrapper, 'Editar agenda')
    await wrapper.vm.$nextTick()
    expect(dialogoAgenda.props('agenda')).toMatchObject({ id: 'agenda-1' })
    api.editarAgenda.mockResolvedValue(criarAgenda({ titulo: 'Trabalho editado' }))
    dialogoAgenda.vm.$emit('submit', {
      titulo: 'Trabalho editado',
      descricao: null,
      permiteFeriados: false,
      duracaoMinimaAtividade: null,
      duracaoMaximaAtividade: null,
      notificarCompartilhados: false,
    })
    await flushPromises()
    expect(api.editarAgenda).toHaveBeenCalledWith('agenda-1', expect.objectContaining({
      titulo: 'Trabalho editado',
    }))

    api.carregarCompartilhamentos.mockResolvedValue([])
    acionarMenu(wrapper, 'Gerenciar compartilhamentos')
    await flushPromises()
    expect(api.carregarCompartilhamentos).toHaveBeenCalledWith('agenda-1')
    expect(wrapper.findComponent({ name: 'DialogoCompartilhamentosAgenda' }).attributes(
      'data-visible',
    )).toBe('true')

    acionarMenu(wrapper, 'Desativar agenda')
    expect(api.definirAgendaAtiva).toHaveBeenCalledWith('agenda-1', false)

    acionarMenu(wrapper, 'Excluir agenda')
    await wrapper.vm.$nextTick()
    const dialogoExcluir = wrapper.findComponent({ name: 'DialogoExcluirAgenda' })
    expect(dialogoExcluir.attributes('data-visible')).toBe('true')
    api.removerAgenda.mockResolvedValue(true)
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(api.removerAgenda).toHaveBeenCalledWith('agenda-1')
    expect(dialogoExcluir.attributes('data-visible')).toBe('false')
  })

  it('reativa a agenda inativa e mantém a exclusão aberta em caso de falha', async () => {
    const api = criarApiMock()
    api.agendas.value = [criarAgenda({ ativo: false })]
    const wrapper = montar()
    await flushPromises()

    expect(opcoesDoMenu(wrapper).map((opcao) => opcao.label)).toEqual([
      'Reativar agenda',
      'Editar ou excluir: reative a agenda primeiro',
    ])
    acionarMenu(wrapper, 'Reativar agenda')
    expect(api.definirAgendaAtiva).toHaveBeenCalledWith('agenda-1', true)

    api.agendas.value = [criarAgenda()]
    await wrapper.vm.$nextTick()
    acionarMenu(wrapper, 'Excluir agenda')
    api.removerAgenda.mockResolvedValue(false)
    const dialogoExcluir = wrapper.findComponent({ name: 'DialogoExcluirAgenda' })
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(dialogoExcluir.attributes('data-visible')).toBe('true')

    api.agendas.value = []
    await wrapper.vm.$nextTick()
    api.removerAgenda.mockResolvedValue(true)
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(dialogoExcluir.attributes('data-visible')).toBe('false')
    expect(wrapper.text()).toContain('Comece criando uma agenda')
  })

  it('compartilha, revoga e trata falhas no compartilhamento', async () => {
    const api = criarApiMock()
    const compartilhamentos = [
      {
        id: 'c1',
        agendaId: 'agenda-1',
        usuarioId: '2',
        email: 'joao@teste.com',
        ativo: true,
      },
    ]
    api.carregarCompartilhamentos.mockResolvedValue(compartilhamentos)
    api.compartilharComUsuario.mockResolvedValue(true)
    api.revogarAcessoAgenda.mockResolvedValue(true)
    const wrapper = montar()
    await flushPromises()

    acionarMenu(wrapper, 'Gerenciar compartilhamentos')
    await flushPromises()
    const dialogo = wrapper.findComponent({ name: 'DialogoCompartilhamentosAgenda' })
    expect(dialogo.props('compartilhamentos')).toEqual(compartilhamentos)

    dialogo.vm.$emit('compartilhar', 'novo@teste.com')
    await flushPromises()
    expect(api.compartilharComUsuario).toHaveBeenCalledWith('agenda-1', 'novo@teste.com')
    expect(dialogo.props('sucesso')).toContain('novo@teste.com')

    dialogo.vm.$emit('revogar', 'joao@teste.com')
    await flushPromises()
    expect(api.revogarAcessoAgenda).toHaveBeenCalledWith('agenda-1', 'joao@teste.com')
    expect(dialogo.props('sucesso')).toContain('joao@teste.com')

    api.compartilharComUsuario.mockResolvedValue(false)
    dialogo.vm.$emit('compartilhar', 'falha@teste.com')
    await flushPromises()
    expect(dialogo.props('sucesso')).toBe('')

    api.revogarAcessoAgenda.mockResolvedValue(false)
    dialogo.vm.$emit('revogar', 'falha@teste.com')
    await flushPromises()
    expect(dialogo.props('sucesso')).toBe('')
  })

  it('aceita respostas nulas ao carregar compartilhamentos', async () => {
    const api = criarApiMock()
    api.carregarCompartilhamentos.mockResolvedValue(null)
    api.compartilharComUsuario.mockResolvedValue(true)
    api.revogarAcessoAgenda.mockResolvedValue(true)
    const wrapper = montar()
    await flushPromises()

    acionarMenu(wrapper, 'Gerenciar compartilhamentos')
    await flushPromises()
    const dialogo = wrapper.findComponent({ name: 'DialogoCompartilhamentosAgenda' })
    expect(dialogo.props('compartilhamentos')).toEqual([])

    dialogo.vm.$emit('compartilhar', 'novo@teste.com')
    await flushPromises()
    expect(dialogo.props('compartilhamentos')).toEqual([])

    dialogo.vm.$emit('revogar', 'novo@teste.com')
    await flushPromises()
    expect(dialogo.props('compartilhamentos')).toEqual([])
  })

  it('edita, exclui e altera o status de uma atividade simples', async () => {
    const api = criarApiMock()
    const atividade = criarAtividade()
    const ocorrencia = ocorrenciaDe(atividade)
    const wrapper = montar()
    await flushPromises()
    api.atividades.value = [atividade]
    await wrapper.vm.$nextTick()

    const calendario = wrapper.findComponent(CalendarioStub)
    const dialogoAtividade = wrapper.findComponent({ name: 'DialogoAtividade' })
    const formulario = {
      agendaId: 'agenda-1',
      titulo: 'Reunião editada',
      descricao: null,
      dataInicio: atividade.dataInicio,
      dataFim: atividade.dataFim,
      permiteConflito: true,
      antecedenciaNotificacaoMinutos: 5,
      recorrencia: null,
    }

    calendario.vm.$emit('editar', ocorrencia)
    await wrapper.vm.$nextTick()
    expect(dialogoAtividade.props('atividade')).toMatchObject({ id: 'at-1' })

    api.salvarAtividade.mockResolvedValue(true)
    dialogoAtividade.vm.$emit('submit', formulario)
    await flushPromises()
    expect(api.salvarAtividade).toHaveBeenCalledWith(
      expect.objectContaining({ titulo: 'Reunião editada' }),
      'at-1',
      null,
    )

    await textoBotao(wrapper, 'Nova atividade').trigger('click')
    dialogoAtividade.vm.$emit('submit', { ...formulario, titulo: 'Nova reunião' })
    await flushPromises()
    expect(api.salvarAtividade).toHaveBeenLastCalledWith(
      expect.objectContaining({ titulo: 'Nova reunião' }),
      undefined,
      null,
    )

    calendario.vm.$emit('alterarStatus', 'at-1', 'conclusao')
    expect(api.mudarStatusAtividade).toHaveBeenCalledWith('at-1', 'conclusao')

    calendario.vm.$emit('novoHorario', new Date(2026, 11, 3), 14)
    await wrapper.vm.$nextTick()
    expect(dialogoAtividade.props('horarioInicial')).toBe('2026-12-03T14:00')

    calendario.vm.$emit('editar', { ...ocorrencia, id: 'inexistente' })
    calendario.vm.$emit('excluir', { ...ocorrencia, id: 'inexistente' })
    await wrapper.vm.$nextTick()

    calendario.vm.$emit('excluir', ocorrencia)
    await wrapper.vm.$nextTick()
    const dialogoExcluir = wrapper.findComponent({ name: 'DialogoExcluirAtividade' })
    expect(dialogoExcluir.attributes('data-visible')).toBe('true')

    api.removerAtividade.mockResolvedValue(false)
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(dialogoExcluir.attributes('data-visible')).toBe('true')

    api.removerAtividade.mockResolvedValue(true)
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(api.removerAtividade).toHaveBeenCalledWith('at-1')
    expect(dialogoExcluir.attributes('data-visible')).toBe('false')
  })

  it('gerencia série, ocorrência e recorrência de atividade recorrente', async () => {
    const api = criarApiMock()
    const atividade = criarRecorrente()
    const ocorrencia = ocorrenciaDe(atividade)
    const wrapper = montar()
    await flushPromises()
    api.atividades.value = [atividade]
    await wrapper.vm.$nextTick()

    const calendario = wrapper.findComponent(CalendarioStub)
    const escopo = wrapper.findComponent({ name: 'DialogoEscopoAtividade' })
    const dialogoAtividade = wrapper.findComponent({ name: 'DialogoAtividade' })
    const formulario = {
      agendaId: 'agenda-1',
      titulo: 'Série editada',
      descricao: null,
      dataInicio: atividade.dataInicio,
      dataFim: atividade.dataFim,
      permiteConflito: false,
      antecedenciaNotificacaoMinutos: null,
      recorrencia: null,
    }

    calendario.vm.$emit('editar', ocorrencia)
    await wrapper.vm.$nextTick()
    expect(escopo.attributes('data-visible')).toBe('true')
    expect(escopo.props('acao')).toBe('editar')
    escopo.vm.$emit('selecionar', 'serie')
    await wrapper.vm.$nextTick()
    expect(dialogoAtividade.props('atividade')).toMatchObject({ id: 'at-recorrente' })

    api.salvarAtividade.mockResolvedValue(true)
    dialogoAtividade.vm.$emit('submit', formulario)
    await flushPromises()
    expect(api.salvarAtividade).toHaveBeenCalledWith(
      expect.objectContaining({ titulo: 'Série editada' }),
      'at-recorrente',
      null,
    )

    calendario.vm.$emit('editar', ocorrencia)
    await wrapper.vm.$nextTick()
    escopo.vm.$emit('selecionar', 'ocorrencia')
    await wrapper.vm.$nextTick()
    expect(dialogoAtividade.props('atividade')).toMatchObject({
      dataInicio: ocorrencia.inicio.toISOString(),
      titulo: ocorrencia.titulo,
    })

    api.salvarOcorrencia.mockResolvedValue(true)
    dialogoAtividade.vm.$emit('submit', { ...formulario, titulo: 'Ocorrência editada' })
    await flushPromises()
    expect(api.salvarOcorrencia).toHaveBeenCalledWith(
      'at-recorrente',
      ocorrencia.dataInicioOriginal,
      expect.objectContaining({ titulo: 'Ocorrência editada' }),
    )

    api.carregarRecorrencia.mockResolvedValue(recorrenciaBase)
    calendario.vm.$emit('gerenciarRecorrencia', ocorrencia)
    await flushPromises()
    const dialogoRecorrencia = wrapper.findComponent({ name: 'DialogoRecorrencia' })
    expect(dialogoRecorrencia.attributes('data-visible')).toBe('true')
    expect(dialogoRecorrencia.props('recorrencia')).toEqual(recorrenciaBase)

    api.salvarRecorrencia.mockResolvedValue(true)
    dialogoRecorrencia.vm.$emit('submit', { tipoRecorrencia: 3, dataFim: '2027-01-31' })
    await flushPromises()
    expect(api.salvarRecorrencia).toHaveBeenCalledWith('at-recorrente', {
      tipoRecorrencia: 3,
      dataFim: '2027-01-31',
    })
    expect(dialogoRecorrencia.attributes('data-visible')).toBe('false')

    calendario.vm.$emit('encerrarRecorrencia', ocorrencia)
    await wrapper.vm.$nextTick()
    const dialogoEncerrar = wrapper.findComponent({ name: 'DialogoEncerrarRecorrencia' })
    expect(dialogoEncerrar.attributes('data-visible')).toBe('true')
    api.encerrarSerieRecorrente.mockResolvedValue(true)
    dialogoEncerrar.vm.$emit('confirmar')
    await flushPromises()
    expect(api.encerrarSerieRecorrente).toHaveBeenCalledWith('at-recorrente')
    expect(dialogoEncerrar.attributes('data-visible')).toBe('false')

    calendario.vm.$emit('excluir', ocorrencia)
    await wrapper.vm.$nextTick()
    expect(escopo.props('acao')).toBe('excluir')
    escopo.vm.$emit('selecionar', 'serie')
    await wrapper.vm.$nextTick()
    const dialogoExcluir = wrapper.findComponent({ name: 'DialogoExcluirAtividade' })
    expect(dialogoExcluir.props('escopo')).toBe('serie')
    api.removerAtividade.mockResolvedValue(true)
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(api.removerAtividade).toHaveBeenCalledWith('at-recorrente')

    calendario.vm.$emit('excluir', ocorrencia)
    await wrapper.vm.$nextTick()
    escopo.vm.$emit('selecionar', 'ocorrencia')
    await wrapper.vm.$nextTick()
    expect(dialogoExcluir.props('escopo')).toBe('ocorrencia')
    api.removerOcorrencia.mockResolvedValue(true)
    dialogoExcluir.vm.$emit('confirmar')
    await flushPromises()
    expect(api.removerOcorrencia).toHaveBeenCalledWith(
      'at-recorrente',
      ocorrencia.dataInicioOriginal,
    )
  })

  it('mantém o escopo de exclusão sem ocorrência selecionada', async () => {
    const api = criarApiMock()
    const atividade = criarRecorrente()
    const ocorrencia = ocorrenciaDe(atividade)
    const wrapper = montar()
    await flushPromises()
    api.atividades.value = [atividade]
    await wrapper.vm.$nextTick()

    const calendario = wrapper.findComponent(CalendarioStub)
    const escopo = wrapper.findComponent({ name: 'DialogoEscopoAtividade' })
    const dialogoExcluir = wrapper.findComponent({ name: 'DialogoExcluirAtividade' })

    calendario.vm.$emit('excluir', ocorrencia)
    await wrapper.vm.$nextTick()
    escopo.vm.$emit('selecionar', 'serie')
    await wrapper.vm.$nextTick()
    escopo.vm.$emit('selecionar', 'ocorrencia')
    await wrapper.vm.$nextTick()

    expect(dialogoExcluir.props('escopo')).toBe('ocorrencia')
  })

  it('trata recorrência indisponível e falhas ao salvar e encerrar', async () => {
    const api = criarApiMock()
    const atividade = criarRecorrente()
    const ocorrencia = ocorrenciaDe(atividade)
    const wrapper = montar()
    await flushPromises()
    api.atividades.value = [atividade]
    await wrapper.vm.$nextTick()
    const calendario = wrapper.findComponent(CalendarioStub)

    api.carregarRecorrencia.mockResolvedValue(null)
    calendario.vm.$emit('gerenciarRecorrencia', ocorrencia)
    await flushPromises()
    expect(wrapper.findComponent({ name: 'DialogoRecorrencia' }).attributes(
      'data-visible',
    )).toBe('false')

    api.carregarRecorrencia.mockResolvedValue(recorrenciaBase)
    calendario.vm.$emit('gerenciarRecorrencia', ocorrencia)
    await flushPromises()
    const dialogoRecorrencia = wrapper.findComponent({ name: 'DialogoRecorrencia' })
    api.salvarRecorrencia.mockResolvedValue(false)
    dialogoRecorrencia.vm.$emit('submit', { tipoRecorrencia: 2, dataFim: '2027-01-31' })
    await flushPromises()
    expect(dialogoRecorrencia.attributes('data-visible')).toBe('true')

    calendario.vm.$emit('encerrarRecorrencia', ocorrencia)
    await wrapper.vm.$nextTick()
    const dialogoEncerrar = wrapper.findComponent({ name: 'DialogoEncerrarRecorrencia' })
    api.encerrarSerieRecorrente.mockResolvedValue(false)
    dialogoEncerrar.vm.$emit('confirmar')
    await flushPromises()
    expect(dialogoEncerrar.attributes('data-visible')).toBe('true')
  })

  it('navega entre semanas, alterna visualização e exibe avisos', async () => {
    const api = criarApiMock()
    const wrapper = montar()
    await flushPromises()
    const calendario = wrapper.findComponent(CalendarioStub)
    const chamadasIniciais = api.carregarAtividades.mock.calls.length
    const semanaInicial = api.carregarAtividades.mock.calls.at(-1)?.[1] as Date

    calendario.vm.$emit('proxima')
    await flushPromises()
    expect(api.carregarAtividades.mock.calls.length).toBeGreaterThan(chamadasIniciais)
    const semanaSeguinte = api.carregarAtividades.mock.calls.at(-1)?.[1] as Date
    expect(semanaSeguinte.getTime()).not.toBe(semanaInicial.getTime())

    calendario.vm.$emit('anterior')
    calendario.vm.$emit('hoje')
    await flushPromises()

    api.erroFeriados.value = 'Feriados indisponíveis'
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Não foi possível carregar os feriados desta semana')

    await textoBotao(wrapper, 'Lista do dia').trigger('click')
    const lista = wrapper.findComponent(ListaStub)
    expect(lista.exists()).toBe(true)
    lista.vm.$emit('selecionarDia', '2026-12-03')
    await wrapper.vm.$nextTick()
    expect(lista.props('selecionado')).toBe('2026-12-03')
    lista.vm.$emit('alterarStatus', 'at-1', 'cancelamento')
    expect(api.mudarStatusAtividade).toHaveBeenCalledWith('at-1', 'cancelamento')

    await textoBotao(wrapper, 'Grade horária').trigger('click')
    expect(wrapper.findComponent(CalendarioStub).exists()).toBe(true)

    api.erro.value = 'Erro geral'
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Erro geral')
  })

  it('tenta carregar as agendas novamente após falha', async () => {
    const api = criarApiMock()
    api.carregarAgendas.mockResolvedValueOnce(false)
    const wrapper = montar()
    await flushPromises()

    api.erro.value = 'Falha ao carregar'
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Não foi possível carregar suas agendas')

    api.agendas.value = [criarAgenda()]
    api.carregarAgendas.mockResolvedValueOnce(true)
    await textoBotao(wrapper, 'Tentar novamente').trigger('click')
    await flushPromises()

    expect(wrapper.text()).toContain('Olá, Maria.')
    expect(api.carregarAgendas).toHaveBeenCalledTimes(2)
  })

  it('seleciona agenda e exibe o estado sem seleção', async () => {
    const api = criarApiMock()
    api.agendas.value = [criarAgenda(), criarAgenda({ id: 'agenda-2', titulo: 'Pessoal' })]
    const wrapper = montar()
    await flushPromises()

    await wrapper.find('#agenda-selecionada').setValue('agenda-2')
    await flushPromises()
    expect(api.carregarAtividades).toHaveBeenLastCalledWith(
      'agenda-2',
      expect.any(Date),
      expect.any(Date),
    )
    expect(wrapper.text()).toContain('Pessoal')

    wrapper.findComponent({ name: 'SelectStub' }).vm.$emit('update:modelValue', '')
    await wrapper.vm.$nextTick()
    expect(wrapper.text()).toContain('Escolha uma agenda')
    expect(wrapper.find('.choose-agenda').exists()).toBe(true)
  })

  it('ignora comandos quando não há agenda ou atividade selecionada', async () => {
    const api = criarApiMock()
    const wrapper = montar()
    await flushPromises()
    const opcoes = opcoesDoMenu(wrapper)

    const dialogoExcluirAgenda = wrapper.findComponent({ name: 'DialogoExcluirAgenda' })
    const dialogoCompartilhar = wrapper.findComponent({ name: 'DialogoCompartilhamentosAgenda' })
    const dialogoRecorrencia = wrapper.findComponent({ name: 'DialogoRecorrencia' })
    const dialogoEncerrar = wrapper.findComponent({ name: 'DialogoEncerrarRecorrencia' })
    const dialogoEscopo = wrapper.findComponent({ name: 'DialogoEscopoAtividade' })
    const dialogoExcluirAtividade = wrapper.findComponent({ name: 'DialogoExcluirAtividade' })

    dialogoExcluirAgenda.vm.$emit('confirmar')
    dialogoExcluirAtividade.vm.$emit('confirmar')
    dialogoRecorrencia.vm.$emit('submit', { tipoRecorrencia: 2, dataFim: '2026-12-31' })
    dialogoEncerrar.vm.$emit('confirmar')
    dialogoEscopo.vm.$emit('selecionar', 'serie')
    await flushPromises()

    expect(api.removerAgenda).not.toHaveBeenCalled()
    expect(api.removerAtividade).not.toHaveBeenCalled()
    expect(api.salvarRecorrencia).not.toHaveBeenCalled()
    expect(api.encerrarSerieRecorrente).not.toHaveBeenCalled()

    api.agendas.value = [criarAgenda({ ativo: false })]
    await wrapper.vm.$nextTick()
    opcoes.find((opcao) => opcao.label === 'Editar agenda')?.command?.()
    opcoes.find((opcao) => opcao.label === 'Excluir agenda')?.command?.()
    opcoes.find((opcao) => opcao.label === 'Gerenciar compartilhamentos')?.command?.()
    await wrapper.vm.$nextTick()
    expect(dialogoExcluirAgenda.attributes('data-visible')).toBe('false')
    expect(dialogoCompartilhar.attributes('data-visible')).toBe('false')

    api.agendas.value = []
    await wrapper.vm.$nextTick()
    dialogoCompartilhar.vm.$emit('compartilhar', 'x@teste.com')
    dialogoCompartilhar.vm.$emit('revogar', 'x@teste.com')
    await flushPromises()
    expect(api.compartilharComUsuario).not.toHaveBeenCalled()
    expect(api.revogarAcessoAgenda).not.toHaveBeenCalled()
  })

  it('ignora recorrência de atividade simples e falhas ao salvar', async () => {
    const api = criarApiMock()
    const simples = criarAtividade()
    const wrapper = montar()
    await flushPromises()
    api.atividades.value = [simples]
    await wrapper.vm.$nextTick()

    const calendario = wrapper.findComponent(CalendarioStub)
    const ocorrencia = ocorrenciaDe(simples)
    calendario.vm.$emit('gerenciarRecorrencia', ocorrencia)
    calendario.vm.$emit('encerrarRecorrencia', ocorrencia)
    calendario.vm.$emit('gerenciarRecorrencia', { ...ocorrencia, id: 'inexistente' })
    await flushPromises()
    expect(api.carregarRecorrencia).not.toHaveBeenCalled()

    api.salvarAgenda.mockResolvedValue(null)
    await textoBotao(wrapper, 'Nova agenda').trigger('click')
    const dialogoAgenda = wrapper.findComponent({ name: 'DialogoAgenda' })
    dialogoAgenda.vm.$emit('submit', {
      titulo: 'Falha',
      descricao: null,
      permiteFeriados: false,
      duracaoMinimaAtividade: null,
      duracaoMaximaAtividade: null,
      notificarCompartilhados: false,
    })
    await flushPromises()
    expect(dialogoAgenda.attributes('data-visible')).toBe('true')

    api.salvarAtividade.mockResolvedValue(false)
    await textoBotao(wrapper, 'Nova atividade').trigger('click')
    const dialogoAtividade = wrapper.findComponent({ name: 'DialogoAtividade' })
    dialogoAtividade.vm.$emit('submit', {
      agendaId: 'agenda-1',
      titulo: 'Falha',
      descricao: null,
      dataInicio: simples.dataInicio,
      dataFim: simples.dataFim,
      permiteConflito: false,
      antecedenciaNotificacaoMinutos: null,
      recorrencia: null,
    })
    await flushPromises()
    expect(dialogoAtividade.attributes('data-visible')).toBe('true')
  })

  it('encaminha eventos da visualização em lista', async () => {
    const wrapper = montar()
    await flushPromises()
    await textoBotao(wrapper, 'Lista do dia').trigger('click')
    const lista = wrapper.findComponent(ListaStub)
    const ocorrencia = ocorrenciaDe(criarAtividade())

    lista.vm.$emit('anterior')
    lista.vm.$emit('proxima')
    lista.vm.$emit('hoje')
    lista.vm.$emit('editar', ocorrencia)
    lista.vm.$emit('excluir', ocorrencia)
    lista.vm.$emit('gerenciarRecorrencia', ocorrencia)
    lista.vm.$emit('encerrarRecorrencia', ocorrencia)
    await wrapper.vm.$nextTick()

    expect(wrapper.findComponent(CalendarioStub).exists()).toBe(false)
  })

  it('fecha todos os diálogos pelo evento de visibilidade', async () => {
    const wrapper = montar()
    await flushPromises()
    const nomes = [
      'DialogoAgenda',
      'DialogoExcluirAgenda',
      'DialogoCompartilhamentosAgenda',
      'DialogoRecorrencia',
      'DialogoEncerrarRecorrencia',
      'DialogoAtividade',
      'DialogoEscopoAtividade',
      'DialogoExcluirAtividade',
    ]

    for (const nome of nomes) {
      wrapper.findComponent({ name: nome }).vm.$emit('update:visible', true)
    }
    await wrapper.vm.$nextTick()
    for (const nome of nomes) {
      expect(wrapper.findComponent({ name: nome }).attributes('data-visible')).toBe('true')
    }

    for (const nome of nomes) {
      wrapper.findComponent({ name: nome }).vm.$emit('update:visible', false)
    }
    await wrapper.vm.$nextTick()
    for (const nome of nomes) {
      expect(wrapper.findComponent({ name: nome }).attributes('data-visible')).toBe('false')
    }
  })

  it('mantém o tipo de visualização salvo após recarregar a página', async () => {
    const wrapper = montar()
    await flushPromises()

    expect(wrapper.find('.calendario-stub').exists()).toBe(true)

    await textoBotao(wrapper, 'Lista do dia').trigger('click')
    expect(wrapper.find('.lista-stub').exists()).toBe(true)
    expect(localStorage.getItem('agenda-one:visualizacao-calendario')).toBe('lista-diaria')

    wrapper.unmount()

    const recarregado = montar()
    await flushPromises()
    expect(recarregado.find('.lista-stub').exists()).toBe(true)
  })

  it('salva novo horário ao mover atividade simples ou recorrente no calendário', async () => {
    const api = criarApiMock()
    const simples = criarAtividade({ id: 'at-simples' })
    const recorrente = criarRecorrente()
    api.atividades.value = [simples, recorrente]

    const wrapper = montar()
    await flushPromises()

    const calendario = wrapper.findComponent(CalendarioStub)
    const novoInicio = new Date('2026-12-10T14:00:00.000Z')
    const novoFim = new Date('2026-12-10T15:00:00.000Z')

    calendario.vm.$emit('moverAtividade', ocorrenciaDe(simples), novoInicio, novoFim)
    await flushPromises()

    expect(api.salvarAtividade).toHaveBeenCalledWith(
      expect.objectContaining({
        agendaId: 'agenda-1',
        titulo: simples.titulo,
        dataInicio: novoInicio.toISOString(),
        dataFim: novoFim.toISOString(),
      }),
      'at-simples',
    )

    const ocorrenciaRecorrente = ocorrenciaDe(recorrente)
    calendario.vm.$emit('moverAtividade', ocorrenciaRecorrente, novoInicio, novoFim)
    await flushPromises()

    expect(api.salvarOcorrencia).toHaveBeenCalledWith(
      'at-recorrente',
      ocorrenciaRecorrente.dataInicioOriginal,
      expect.objectContaining({
        agendaId: 'agenda-1',
        titulo: ocorrenciaRecorrente.titulo,
        dataInicio: novoInicio.toISOString(),
        dataFim: novoFim.toISOString(),
      }),
    )
  })
})
