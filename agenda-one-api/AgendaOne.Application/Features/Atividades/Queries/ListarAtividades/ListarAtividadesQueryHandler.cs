using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Queries.ListarAtividades;

public sealed class ListarAtividadesQueryHandler(
    IAtividadeRepository atividadeRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ListarAtividadesQuery, PagedResult<AtividadeDto>>
{
    public async Task<PagedResult<AtividadeDto>> Handle(
        ListarAtividadesQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var possuiAcesso = await agendaRepository.PossuiAcessoAsync(
            request.AgendaId,
            usuarioId,
            cancellationToken);

        if (!possuiAcesso)
        {
            throw new KeyNotFoundException("Agenda não encontrada.");
        }

        var atividades = await atividadeRepository.ListarParaConsultaAsync(
            request.AgendaId,
            request.Status,
            request.Titulo,
            cancellationToken);

        var recorrenciasPorAtividade = await ObterRecorrenciasAsync(
            atividades,
            cancellationToken);
        var excecoesPorAtividade = await ObterExcecoesAsync(atividades, cancellationToken);

        var periodoInformado = request.DataInicio.HasValue && request.DataFim.HasValue;

        var atividadesFiltradas = periodoInformado
            ? atividades
                .Where(atividade => AtividadeOcorrencias.PossuiOcorrenciaNoPeriodo(
                    atividade,
                    recorrenciasPorAtividade.GetValueOrDefault(atividade.Id),
                    request.DataInicio!.Value,
                    request.DataFim!.Value,
                    excecoesPorAtividade.GetValueOrDefault(atividade.Id)))
                .ToList()
            : atividades;

        var total = atividadesFiltradas.Count;

        var itens = atividadesFiltradas
            .Skip((request.Pagina - 1) * request.TamanhoPagina)
            .Take(request.TamanhoPagina)
            .Select(atividade => atividade.ParaDto(
                ObterOcorrencias(
                    atividade,
                    recorrenciasPorAtividade.GetValueOrDefault(atividade.Id),
                    request.DataInicio,
                    request.DataFim,
                    excecoesPorAtividade.GetValueOrDefault(atividade.Id)),
                recorrenciasPorAtividade.GetValueOrDefault(atividade.Id)?.Ativo == true))
            .ToList();

        return new PagedResult<AtividadeDto>(
            itens,
            request.Pagina,
            request.TamanhoPagina,
            total);
    }

    private async Task<IReadOnlyDictionary<Guid, RecorrenciaAtividade>> ObterRecorrenciasAsync(
        IReadOnlyList<Atividade> atividades,
        CancellationToken cancellationToken)
    {
        if (atividades.Count == 0)
        {
            return new Dictionary<Guid, RecorrenciaAtividade>();
        }

        var recorrencias = await recorrenciaRepository.ListarPorAtividadesAsync(
            atividades.Select(atividade => atividade.Id).ToList(),
            cancellationToken);

        return recorrencias.ToDictionary(recorrencia => recorrencia.AtividadeId);
    }

    private async Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<AtividadeOcorrencia>>> ObterExcecoesAsync(
        IReadOnlyList<Atividade> atividades,
        CancellationToken cancellationToken)
    {
        if (atividades.Count == 0)
        {
            return new Dictionary<Guid, IReadOnlyCollection<AtividadeOcorrencia>>();
        }

        var excecoes = await ocorrenciaRepository.ListarPorAtividadesAsync(
            atividades.Select(atividade => atividade.Id).ToList(),
            cancellationToken);

        return excecoes
            .GroupBy(excecao => excecao.AtividadeId)
            .ToDictionary(grupo => grupo.Key, grupo => (IReadOnlyCollection<AtividadeOcorrencia>)grupo.ToList());
    }

    private static IReadOnlyList<OcorrenciaDto>? ObterOcorrencias(
        Atividade atividade,
        RecorrenciaAtividade? recorrencia,
        DateTime? dataInicio,
        DateTime? dataFim,
        IReadOnlyCollection<AtividadeOcorrencia>? excecoes)
    {
        if (recorrencia is null || !dataInicio.HasValue || !dataFim.HasValue)
        {
            return null;
        }

        return AtividadeOcorrencias.GerarDtoNoPeriodo(
            atividade,
            recorrencia,
            dataInicio.Value,
            dataFim.Value,
            excecoes);
    }
}
