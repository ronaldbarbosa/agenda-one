import { beforeEach, describe, expect, it, vi } from 'vitest'
import type {
  Agenda,
  AgendaCompartilhamento,
  Atividade,
  Ocorrencia,
  Recorrencia,
} from '../../types'

vi.mock('../../api/dashboardApi', () => ({
  alterarStatusAtividade: vi.fn<(...args: unknown[]) => unknown>(),
  alterarAtivacaoAgenda: vi.fn<(...args: unknown[]) => unknown>(),
  atualizarRecorrencia: vi.fn<(...args: unknown[]) => unknown>(),
  atualizarAgenda: vi.fn<(...args: unknown[]) => unknown>(),
  atualizarAtividade: vi.fn<(...args: unknown[]) => unknown>(),
  atualizarOcorrenciaAtividade: vi.fn<(...args: unknown[]) => unknown>(),
  criarAgenda: vi.fn<(...args: unknown[]) => unknown>(),
  criarAtividade: vi.fn<(...args: unknown[]) => unknown>(),
  excluirAtividade: vi.fn<(...args: unknown[]) => unknown>(),
  excluirAgenda: vi.fn<(...args: unknown[]) => unknown>(),
  encerrarRecorrencia: vi.fn<(...args: unknown[]) => unknown>(),
  excluirOcorrenciaAtividade: vi.fn<(...args: unknown[]) => unknown>(),
  listarFeriados: vi.fn<(...args: unknown[]) => unknown>(),
  listarAgendas: vi.fn<(...args: unknown[]) => unknown>(),
  listarCompartilhamentos: vi.fn<(...args: unknown[]) => unknown>(),
  listarAtividades: vi.fn<(...args: unknown[]) => unknown>(),
  obterRecorrencia: vi.fn<(...args: unknown[]) => unknown>(),
  compartilharAgenda: vi.fn<(...args: unknown[]) => unknown>(),
  revogarCompartilhamento: vi.fn<(...args: unknown[]) => unknown>(),
}))

import * as api from '../../api/dashboardApi'
import { useDashboard } from '../useDashboard'

function agenda(overrides: Partial<Agenda> = {}): Agenda {
  return {
    id: 'agenda-1',
    usuarioId: 'u1',
    titulo: 'Trabalho',
    descricao: null,
    permiteFeriados: false,
    notificarCompartilhados: false,
    duracaoMinimaAtividade: null,
    duracaoMaximaAtividade: null,
    ativo: true,
    ...overrides,
  }
}

function ocorrencia(overrides: Partial<Ocorrencia> = {}): Ocorrencia {
  return {
    dataInicioOriginal: '2026-12-04T14:00:00.000Z',
    dataInicio: '2026-12-04T14:00:00.000Z',
    dataFim: '2026-12-04T15:00:00.000Z',
    titulo: 'Reunião',
    descricao: null,
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    ...overrides,
  }
}

function atividade(overrides: Partial<Atividade> = {}): Atividade {
  return {
    id: 'at-1',
    agendaId: 'agenda-1',
    titulo: 'Reunião',
    descricao: null,
    dataInicio: '2026-12-04T14:00:00.000Z',
    dataFim: '2026-12-04T15:00:00.000Z',
    status: 1,
    permiteConflito: false,
    antecedenciaNotificacaoMinutos: null,
    ocorrencias: null,
    recorrente: false,
    ...overrides,
  }
}

const dadosAgenda = {
  titulo: 'Trabalho',
  descricao: null,
  permiteFeriados: false,
  notificarCompartilhados: false,
  duracaoMinimaAtividade: null,
  duracaoMaximaAtividade: null,
}

const dadosAtividade = {
  agendaId: 'agenda-1',
  titulo: 'Reunião',
  descricao: null,
  dataInicio: '2026-12-04T14:00:00.000Z',
  dataFim: '2026-12-04T15:00:00.000Z',
  permiteConflito: false,
  antecedenciaNotificacaoMinutos: null,
}

describe('useDashboard', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('carrega agendas e registra erro', async () => {
    vi.mocked(api.listarAgendas).mockResolvedValue([agenda()])
    const dashboard = useDashboard()

    await expect(dashboard.carregarAgendas()).resolves.toBe(true)
    expect(dashboard.agendas.value).toHaveLength(1)
    expect(dashboard.erro.value).toBe('')

    vi.mocked(api.listarAgendas).mockRejectedValue(new Error('falha'))
    await expect(dashboard.carregarAgendas()).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha')
  })

  it('limpa atividades quando a agenda não é informada', async () => {
    const dashboard = useDashboard()
    dashboard.atividades.value = [atividade()]
    dashboard.carregandoAtividades.value = true

    await dashboard.carregarAtividades('', new Date('2026-12-01'), new Date('2026-12-07'))

    expect(dashboard.atividades.value).toEqual([])
    expect(dashboard.carregandoAtividades.value).toBe(false)
    expect(api.listarAtividades).not.toHaveBeenCalled()
  })

  it('ignora resposta antiga ao carregar atividades', async () => {
    let resolverAntigo!: (valor: Atividade[]) => void
    const antigo = new Promise<Atividade[]>((resolve) => (resolverAntigo = resolve))
    vi.mocked(api.listarAtividades)
      .mockImplementationOnce(() => antigo)
      .mockResolvedValueOnce([atividade({ id: 'novo' })])

    const dashboard = useDashboard()
    const primeira = dashboard.carregarAtividades(
      'agenda-1',
      new Date('2026-12-01'),
      new Date('2026-12-07'),
    )
    await dashboard.carregarAtividades(
      'agenda-1',
      new Date('2026-12-08'),
      new Date('2026-12-14'),
    )
    resolverAntigo([atividade({ id: 'antigo' })])
    await primeira

    expect(dashboard.atividades.value.map((item) => item.id)).toEqual(['novo'])
  })

  it('registra erro ao carregar atividades', async () => {
    vi.mocked(api.listarAtividades).mockRejectedValue(new Error('falha'))
    const dashboard = useDashboard()
    dashboard.atividades.value = [atividade()]

    await dashboard.carregarAtividades(
      'agenda-1',
      new Date('2026-12-01'),
      new Date('2026-12-07'),
    )

    expect(dashboard.atividades.value).toEqual([])
    expect(dashboard.erro.value).toBe('falha')
    expect(dashboard.carregandoAtividades.value).toBe(false)
  })

  it('carrega feriados e ignora resposta antiga', async () => {
    let resolverAntigo!: (valor: { data: string; nome: string }[]) => void
    const antigo = new Promise<{ data: string; nome: string }[]>((resolve) => {
      resolverAntigo = resolve
    })
    vi.mocked(api.listarFeriados)
      .mockImplementationOnce(() => antigo)
      .mockResolvedValueOnce([{ data: '2026-12-25', nome: 'Natal' }])
    const dashboard = useDashboard()

    const primeira = dashboard.carregarFeriados(new Date('2026-12-01'), new Date('2026-12-31'))
    await dashboard.carregarFeriados(new Date('2027-01-01'), new Date('2027-01-31'))
    resolverAntigo([{ data: '2026-12-24', nome: 'Véspera' }])
    await primeira

    expect(dashboard.feriados.value).toEqual([{ data: '2026-12-25', nome: 'Natal' }])
    expect(dashboard.erroFeriados.value).toBe('')
  })

  it('registra erro ao carregar feriados', async () => {
    vi.mocked(api.listarFeriados).mockRejectedValue(new Error('falha feriados'))
    const dashboard = useDashboard()
    dashboard.feriados.value = [{ data: '2026-12-25', nome: 'Natal' }]

    await dashboard.carregarFeriados(new Date('2026-12-01'), new Date('2026-12-31'))

    expect(dashboard.feriados.value).toEqual([])
    expect(dashboard.erroFeriados.value).toBe('falha feriados')
  })

  it('cria e edita agenda', async () => {
    vi.mocked(api.criarAgenda).mockResolvedValue(agenda())
    vi.mocked(api.atualizarAgenda).mockResolvedValue(agenda({ titulo: 'Estudos' }))
    const dashboard = useDashboard()

    const criada = await dashboard.salvarAgenda(dadosAgenda)
    const editada = await dashboard.editarAgenda('agenda-1', {
      ...dadosAgenda,
      titulo: 'Estudos',
    })

    expect(criada?.id).toBe('agenda-1')
    expect(editada?.titulo).toBe('Estudos')
    expect(dashboard.agendas.value).toEqual([agenda({ titulo: 'Estudos' })])
  })

  it('registra erro ao criar e editar agenda', async () => {
    vi.mocked(api.criarAgenda).mockRejectedValue(new Error('falha criar'))
    vi.mocked(api.atualizarAgenda).mockRejectedValue(new Error('falha editar'))
    const dashboard = useDashboard()

    await expect(dashboard.salvarAgenda(dadosAgenda)).resolves.toBeNull()
    expect(dashboard.erro.value).toBe('falha criar')
    await expect(dashboard.editarAgenda('agenda-1', dadosAgenda)).resolves.toBeNull()
    expect(dashboard.erro.value).toBe('falha editar')
  })

  it('altera ativação da agenda', async () => {
    vi.mocked(api.alterarAtivacaoAgenda).mockResolvedValue(agenda({ ativo: false }))
    const dashboard = useDashboard()
    dashboard.agendas.value = [agenda()]

    const resultado = await dashboard.definirAgendaAtiva('agenda-1', false)

    expect(resultado?.ativo).toBe(false)
    expect(dashboard.agendas.value[0]?.ativo).toBe(false)
  })

  it('registra erro ao alterar ativação da agenda', async () => {
    vi.mocked(api.alterarAtivacaoAgenda).mockRejectedValue(new Error('falha ativação'))
    const dashboard = useDashboard()

    await expect(dashboard.definirAgendaAtiva('agenda-1', false)).resolves.toBeNull()
    expect(dashboard.erro.value).toBe('falha ativação')
  })

  it('remove agenda e limpa atividades', async () => {
    vi.mocked(api.excluirAgenda).mockResolvedValue(undefined)
    const dashboard = useDashboard()
    dashboard.agendas.value = [agenda()]
    dashboard.atividades.value = [atividade()]

    const ok = await dashboard.removerAgenda('agenda-1')

    expect(ok).toBe(true)
    expect(dashboard.agendas.value).toEqual([])
    expect(dashboard.atividades.value).toEqual([])
  })

  it('registra erro ao remover agenda', async () => {
    vi.mocked(api.excluirAgenda).mockRejectedValue(new Error('falha remover'))
    const dashboard = useDashboard()

    await expect(dashboard.removerAgenda('agenda-1')).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha remover')
  })

  it('carrega compartilhamentos', async () => {
    const compartilhamento: AgendaCompartilhamento = {
      id: 'c1',
      agendaId: 'agenda-1',
      usuarioId: 'u2',
      email: 'joao@teste.com',
      ativo: true,
    }
    vi.mocked(api.listarCompartilhamentos).mockResolvedValue([compartilhamento])
    const dashboard = useDashboard()

    await expect(dashboard.carregarCompartilhamentos('agenda-1')).resolves.toEqual([
      compartilhamento,
    ])
  })

  it('registra erro ao carregar compartilhamentos', async () => {
    vi.mocked(api.listarCompartilhamentos).mockRejectedValue(new Error('falha compartilhar'))
    const dashboard = useDashboard()

    await expect(dashboard.carregarCompartilhamentos('agenda-1')).resolves.toBeNull()
    expect(dashboard.erro.value).toBe('falha compartilhar')
  })

  it('compartilha e revoga acesso à agenda', async () => {
    vi.mocked(api.compartilharAgenda).mockResolvedValue({
      id: 'c1',
      agendaId: 'agenda-1',
      usuarioId: 'u2',
      email: 'joao@teste.com',
      ativo: true,
    })
    vi.mocked(api.revogarCompartilhamento).mockResolvedValue(undefined)
    const dashboard = useDashboard()

    await expect(
      dashboard.compartilharComUsuario('agenda-1', 'joao@teste.com'),
    ).resolves.toBe(true)
    await expect(
      dashboard.revogarAcessoAgenda('agenda-1', 'joao@teste.com'),
    ).resolves.toBe(true)
  })

  it('registra erro ao compartilhar e revogar acesso', async () => {
    vi.mocked(api.compartilharAgenda).mockRejectedValue(new Error('falha compartilhar'))
    vi.mocked(api.revogarCompartilhamento).mockRejectedValue(new Error('falha revogar'))
    const dashboard = useDashboard()

    await expect(
      dashboard.compartilharComUsuario('agenda-1', 'joao@teste.com'),
    ).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha compartilhar')
    await expect(
      dashboard.revogarAcessoAgenda('agenda-1', 'joao@teste.com'),
    ).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha revogar')
  })

  it('carrega, salva e encerra recorrência', async () => {
    const recorrencia: Recorrencia = {
      id: 'r1',
      atividadeId: 'at-1',
      tipoRecorrencia: 2,
      dataFim: '2026-12-31',
      ativo: true,
    }
    vi.mocked(api.obterRecorrencia).mockResolvedValue(recorrencia)
    vi.mocked(api.atualizarRecorrencia).mockResolvedValue(recorrencia)
    vi.mocked(api.encerrarRecorrencia).mockResolvedValue(undefined)
    const dashboard = useDashboard()

    await expect(dashboard.carregarRecorrencia('at-1')).resolves.toEqual(recorrencia)
    await expect(
      dashboard.salvarRecorrencia('at-1', { tipoRecorrencia: 2, dataFim: '2026-12-31' }),
    ).resolves.toBe(true)
    await expect(dashboard.encerrarSerieRecorrente('at-1')).resolves.toBe(true)
  })

  it('registra erro ao carregar, salvar e encerrar recorrência', async () => {
    vi.mocked(api.obterRecorrencia).mockRejectedValue(new Error('falha obter'))
    vi.mocked(api.atualizarRecorrencia).mockRejectedValue(new Error('falha salvar'))
    vi.mocked(api.encerrarRecorrencia).mockRejectedValue(new Error('falha encerrar'))
    const dashboard = useDashboard()

    await expect(dashboard.carregarRecorrencia('at-1')).resolves.toBeNull()
    expect(dashboard.erro.value).toBe('falha obter')
    await expect(
      dashboard.salvarRecorrencia('at-1', { tipoRecorrencia: 2, dataFim: '2026-12-31' }),
    ).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha salvar')
    await expect(dashboard.encerrarSerieRecorrente('at-1')).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha encerrar')
  })

  it('cria atividade com recorrência', async () => {
    vi.mocked(api.criarAtividade).mockResolvedValue(atividade())
    const dashboard = useDashboard()

    const ok = await dashboard.salvarAtividade(dadosAtividade, undefined, {
      tipoRecorrencia: 2,
      dataFim: '2026-12-31',
    })

    expect(ok).toBe(true)
    expect(api.criarAtividade).toHaveBeenCalledWith(dadosAtividade, {
      tipoRecorrencia: 2,
      dataFim: '2026-12-31',
    })
    expect(dashboard.atividades.value).toHaveLength(1)
  })

  it('edita atividade preservando recorrência e ocorrências', async () => {
    const original = atividade({
      recorrente: true,
      ocorrencias: [ocorrencia()],
    })
    vi.mocked(api.atualizarAtividade).mockResolvedValue(
      atividade({ titulo: 'Reunião atualizada', recorrente: false, ocorrencias: null }),
    )
    const dashboard = useDashboard()
    dashboard.atividades.value = [original]

    const ok = await dashboard.salvarAtividade(
      { ...dadosAtividade, titulo: 'Reunião atualizada' },
      'at-1',
    )

    expect(ok).toBe(true)
    expect(dashboard.atividades.value[0]).toMatchObject({
      titulo: 'Reunião atualizada',
      recorrente: true,
      ocorrencias: [ocorrencia()],
    })
  })

  it('registra erro ao salvar atividade', async () => {
    vi.mocked(api.criarAtividade).mockRejectedValue(new Error('falha atividade'))
    const dashboard = useDashboard()

    await expect(dashboard.salvarAtividade(dadosAtividade)).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha atividade')
  })

  it('altera status da atividade', async () => {
    vi.mocked(api.alterarStatusAtividade).mockResolvedValue(atividade({ status: 2 }))
    const dashboard = useDashboard()
    dashboard.atividades.value = [atividade()]

    await expect(dashboard.mudarStatusAtividade('at-1', 'confirmacao')).resolves.toBe(true)
    expect(dashboard.atividades.value[0]?.status).toBe(2)
  })

  it('registra erro ao alterar status da atividade', async () => {
    vi.mocked(api.alterarStatusAtividade).mockRejectedValue(new Error('falha status'))
    const dashboard = useDashboard()

    await expect(dashboard.mudarStatusAtividade('at-1', 'confirmacao')).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha status')
  })

  it('salva ocorrência substituindo a original', async () => {
    const original = ocorrencia({ titulo: 'Original' })
    const atualizada = ocorrencia({ titulo: 'Atualizada' })
    vi.mocked(api.atualizarOcorrenciaAtividade).mockResolvedValue(atualizada)
    const dashboard = useDashboard()
    dashboard.atividades.value = [
      atividade({ recorrente: true, ocorrencias: [original, ocorrencia({ dataInicioOriginal: 'outra' })] }),
    ]

    const ok = await dashboard.salvarOcorrencia(
      'at-1',
      original.dataInicioOriginal,
      dadosAtividade,
    )

    expect(ok).toBe(true)
    expect(dashboard.atividades.value[0]?.ocorrencias).toEqual([
      ocorrencia({ dataInicioOriginal: 'outra' }),
      atualizada,
    ])
  })

  it('salva ocorrência quando a atividade não está na lista', async () => {
    vi.mocked(api.atualizarOcorrenciaAtividade).mockResolvedValue(ocorrencia())
    const dashboard = useDashboard()

    await expect(
      dashboard.salvarOcorrencia('at-1', ocorrencia().dataInicioOriginal, dadosAtividade),
    ).resolves.toBe(true)
    expect(dashboard.atividades.value).toEqual([])
  })

  it('registra erro ao salvar ocorrência', async () => {
    vi.mocked(api.atualizarOcorrenciaAtividade).mockRejectedValue(new Error('falha ocorrência'))
    const dashboard = useDashboard()

    await expect(
      dashboard.salvarOcorrencia('at-1', ocorrencia().dataInicioOriginal, dadosAtividade),
    ).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha ocorrência')
  })

  it('remove atividade e ocorrência', async () => {
    vi.mocked(api.excluirAtividade).mockResolvedValue(undefined)
    vi.mocked(api.excluirOcorrenciaAtividade).mockResolvedValue(undefined)
    const dashboard = useDashboard()
    dashboard.atividades.value = [
      atividade({ recorrente: true, ocorrencias: [ocorrencia()] }),
      atividade({ id: 'at-2' }),
    ]

    await expect(dashboard.removerOcorrencia('at-1', ocorrencia().dataInicioOriginal)).resolves.toBe(
      true,
    )
    expect(dashboard.atividades.value[0]?.ocorrencias).toEqual([])
    await expect(dashboard.removerAtividade('at-2')).resolves.toBe(true)
    expect(dashboard.atividades.value.map((item) => item.id)).toEqual(['at-1'])
  })

  it('registra erro ao remover atividade e ocorrência', async () => {
    vi.mocked(api.excluirAtividade).mockRejectedValue(new Error('falha excluir'))
    vi.mocked(api.excluirOcorrenciaAtividade).mockRejectedValue(new Error('falha ocorrência'))
    const dashboard = useDashboard()

    await expect(dashboard.removerAtividade('at-1')).resolves.toBe(false)
    expect(dashboard.erro.value).toBe('falha excluir')
    await expect(dashboard.removerOcorrencia('at-1', ocorrencia().dataInicioOriginal)).resolves.toBe(
      false,
    )
    expect(dashboard.erro.value).toBe('falha ocorrência')
  })

  it('atualiza apenas os itens afetados e trata ocorrências nulas', async () => {
    const outraAgenda = agenda({ id: 'agenda-2', titulo: 'Pessoal' })
    vi.mocked(api.atualizarAgenda).mockResolvedValue(agenda({ titulo: 'Editada' }))
    vi.mocked(api.alterarAtivacaoAgenda).mockResolvedValue(agenda({ ativo: false }))
    const dashboard = useDashboard()
    dashboard.agendas.value = [agenda(), outraAgenda]

    await dashboard.editarAgenda('agenda-1', dadosAgenda)
    expect(dashboard.agendas.value[1]).toEqual(outraAgenda)
    await dashboard.definirAgendaAtiva('agenda-1', false)
    expect(dashboard.agendas.value[1]).toEqual(outraAgenda)

    vi.mocked(api.atualizarOcorrenciaAtividade).mockResolvedValue(ocorrencia())
    dashboard.atividades.value = [
      atividade({ recorrente: true, ocorrencias: null }),
      atividade({ id: 'at-2' }),
    ]
    await dashboard.salvarOcorrencia('at-1', ocorrencia().dataInicioOriginal, dadosAtividade)
    expect(dashboard.atividades.value[0]?.ocorrencias).toEqual([ocorrencia()])
    expect(dashboard.atividades.value[1]?.id).toBe('at-2')

    vi.mocked(api.excluirOcorrenciaAtividade).mockResolvedValue(undefined)
    dashboard.atividades.value = [
      atividade(),
      atividade({ id: 'at-2', recorrente: true, ocorrencias: null }),
    ]
    await dashboard.removerOcorrencia('at-2', ocorrencia().dataInicioOriginal)
    expect(dashboard.atividades.value[1]?.ocorrencias).toEqual([])
    expect(dashboard.atividades.value[0]?.id).toBe('at-1')

    vi.mocked(api.alterarStatusAtividade).mockResolvedValue(
      atividade({ id: 'at-1', status: 2 }),
    )
    await dashboard.mudarStatusAtividade('at-1', 'confirmacao')
    expect(dashboard.atividades.value[1]?.id).toBe('at-2')
  })

  it('limpa o erro e usa mensagem padrão para erro desconhecido', async () => {
    vi.mocked(api.listarAgendas).mockRejectedValue('falha')
    const dashboard = useDashboard()

    await dashboard.carregarAgendas()
    expect(dashboard.erro.value).toBe('Ocorreu um erro. Tente novamente.')
    dashboard.limparErro()
    expect(dashboard.erro.value).toBe('')
  })
})
