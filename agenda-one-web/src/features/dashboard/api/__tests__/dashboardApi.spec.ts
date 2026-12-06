import { beforeEach, describe, expect, it, vi } from 'vitest'

vi.mock('../../../../shared/lib/httpClient', () => ({
  apiRequest: vi.fn<(...args: unknown[]) => unknown>(),
}))

import { apiRequest } from '../../../../shared/lib/httpClient'
import {
  alterarAtivacaoAgenda,
  alterarStatusAtividade,
  atualizarAgenda,
  atualizarAtividade,
  atualizarOcorrenciaAtividade,
  atualizarRecorrencia,
  compartilharAgenda,
  criarAgenda,
  criarAtividade,
  encerrarRecorrencia,
  excluirAgenda,
  excluirAtividade,
  excluirOcorrenciaAtividade,
  listarAgendas,
  listarAtividades,
  listarCompartilhamentos,
  listarFeriados,
  obterRecorrencia,
  revogarCompartilhamento,
} from '../dashboardApi'
import { agenda, atividade, dadosAgenda, dadosAtividade } from './fixtures'

function mockApi(value: unknown) {
  vi.mocked(apiRequest).mockResolvedValueOnce(value as never)
}

describe('dashboardApi', () => {
  beforeEach(() => {
    vi.clearAllMocks()
  })

  it('lista feriados com datas locais', async () => {
    mockApi([{ data: '2026-12-25', nome: 'Natal' }])

    await expect(
      listarFeriados(new Date(2026, 11, 1), new Date(2026, 11, 31)),
    ).resolves.toEqual([{ data: '2026-12-25', nome: 'Natal' }])
    expect(apiRequest).toHaveBeenCalledWith(
      '/feriados?dataInicio=2026-12-01&dataFim=2026-12-31',
    )
  })

  it('lista agendas em todas as páginas', async () => {
    mockApi({
      itens: [agenda({ id: 'a1' })],
      pagina: 1,
      tamanhoPagina: 100,
      total: 2,
      totalPaginas: 2,
    })
    mockApi({
      itens: [agenda({ id: 'a2' })],
      pagina: 2,
      tamanhoPagina: 100,
      total: 2,
      totalPaginas: 2,
    })

    await expect(listarAgendas()).resolves.toEqual([
      agenda({ id: 'a1' }),
      agenda({ id: 'a2' }),
    ])
    expect(apiRequest).toHaveBeenNthCalledWith(1, '/agendas?pagina=1&tamanhoPagina=100')
    expect(apiRequest).toHaveBeenNthCalledWith(2, '/agendas?pagina=2&tamanhoPagina=100')
  })

  it('lista atividades com query ISO e paginação', async () => {
    const inicio = new Date('2026-12-01T00:00:00.000Z')
    const fim = new Date('2026-12-07T23:59:59.000Z')
    mockApi({
      itens: [atividade()],
      pagina: 1,
      tamanhoPagina: 100,
      total: 1,
      totalPaginas: 1,
    })

    await expect(listarAtividades('agenda-1', inicio, fim)).resolves.toEqual([atividade()])
    expect(apiRequest).toHaveBeenCalledWith(
      '/atividades?agendaId=agenda-1&dataInicio=2026-12-01T00%3A00%3A00.000Z&dataFim=2026-12-07T23%3A59%3A59.000Z&pagina=1&tamanhoPagina=100',
    )
  })

  it('executa operações de agenda', async () => {
    mockApi(agenda())
    await criarAgenda(dadosAgenda)
    expect(apiRequest).toHaveBeenLastCalledWith('/agendas', {
      method: 'POST',
      body: JSON.stringify(dadosAgenda),
    })

    mockApi(agenda())
    await atualizarAgenda('agenda-1', dadosAgenda)
    expect(apiRequest).toHaveBeenLastCalledWith('/agendas/agenda-1', {
      method: 'PUT',
      body: JSON.stringify(dadosAgenda),
    })

    mockApi(agenda())
    await alterarAtivacaoAgenda('agenda-1', false)
    expect(apiRequest).toHaveBeenLastCalledWith('/agendas/agenda-1/ativacao', {
      method: 'PATCH',
      body: JSON.stringify({ ativo: false }),
    })

    mockApi(undefined)
    await excluirAgenda('agenda-1')
    expect(apiRequest).toHaveBeenLastCalledWith('/agendas/agenda-1', { method: 'DELETE' })
  })

  it('executa operações de compartilhamento', async () => {
    mockApi([])
    await listarCompartilhamentos('agenda-1')
    expect(apiRequest).toHaveBeenLastCalledWith('/agendas/agenda-1/compartilhamentos')

    mockApi({ id: 'c1' })
    await compartilharAgenda('agenda-1', 'joao@teste.com')
    expect(apiRequest).toHaveBeenLastCalledWith('/agendas/agenda-1/compartilhamentos', {
      method: 'POST',
      body: JSON.stringify({ email: 'joao@teste.com' }),
    })

    mockApi(undefined)
    await revogarCompartilhamento('agenda-1', 'joao@teste.com')
    expect(apiRequest).toHaveBeenLastCalledWith(
      '/agendas/agenda-1/compartilhamentos?email=joao%40teste.com',
      { method: 'DELETE' },
    )
  })

  it('executa operações de recorrência', async () => {
    mockApi({ id: 'r1' })
    await obterRecorrencia('at-1')
    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1/recorrencia')

    mockApi({ id: 'r1' })
    await atualizarRecorrencia('at-1', { tipoRecorrencia: 2, dataFim: '2026-12-31' })
    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1/recorrencia', {
      method: 'PUT',
      body: JSON.stringify({ tipoRecorrencia: 2, dataFim: '2026-12-31' }),
    })

    mockApi(undefined)
    await encerrarRecorrencia('at-1')
    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1/recorrencia', {
      method: 'DELETE',
    })
  })

  it('cria atividade sem e com recorrência', async () => {
    mockApi(atividade())
    await criarAtividade(dadosAtividade)
    expect(apiRequest).toHaveBeenLastCalledWith('/atividades', {
      method: 'POST',
      body: JSON.stringify({
        ...dadosAtividade,
        tipoRecorrencia: null,
        dataFimRecorrencia: null,
      }),
    })

    mockApi(atividade())
    await criarAtividade(dadosAtividade, { tipoRecorrencia: 2, dataFim: '2026-12-31' })
    expect(apiRequest).toHaveBeenLastCalledWith('/atividades', {
      method: 'POST',
      body: JSON.stringify({
        ...dadosAtividade,
        tipoRecorrencia: 2,
        dataFimRecorrencia: '2026-12-31',
      }),
    })
  })

  it('atualiza atividade', async () => {
    const dados = { ...dadosAtividade }
    delete (dados as Partial<typeof dados>).agendaId
    mockApi(atividade())

    await atualizarAtividade('at-1', dados)

    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1', {
      method: 'PUT',
      body: JSON.stringify(dados),
    })
  })

  it('atualiza ocorrência', async () => {
    const dados = { ...dadosAtividade }
    delete (dados as Partial<typeof dados>).agendaId
    mockApi({ dataInicioOriginal: '2026-12-04T14:00:00.000Z' })

    await atualizarOcorrenciaAtividade('at-1', '2026-12-04T14:00:00.000Z', dados)

    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1/ocorrencias', {
      method: 'PUT',
      body: JSON.stringify({
        atividadeId: 'at-1',
        dataInicioOriginal: '2026-12-04T14:00:00.000Z',
        ...dados,
      }),
    })
  })

  it('exclui atividade e ocorrência', async () => {
    mockApi(undefined)
    await excluirAtividade('at-1')
    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1', { method: 'DELETE' })

    mockApi(undefined)
    await excluirOcorrenciaAtividade('at-1', '2026-12-04T14:00:00.000Z')
    expect(apiRequest).toHaveBeenLastCalledWith(
      '/atividades/at-1/ocorrencias?dataInicioOriginal=2026-12-04T14%3A00%3A00.000Z',
      { method: 'DELETE' },
    )
  })

  it('altera status da atividade', async () => {
    mockApi(atividade({ status: 2 }))

    await alterarStatusAtividade('at-1', 'confirmacao')

    expect(apiRequest).toHaveBeenLastCalledWith('/atividades/at-1/confirmacao', {
      method: 'PATCH',
    })
  })
})
