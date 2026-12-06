using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Queries.ObterAtividade;

public sealed class ObterAtividadeQueryHandler(
    IAtividadeRepository atividadeRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IAtividadeOcorrenciaRepository ocorrenciaRepository,
    IAgendaRepository agendaRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ObterAtividadeQuery, AtividadeDto>
{
    public async Task<AtividadeDto> Handle(
        ObterAtividadeQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var atividade = await atividadeRepository.ObterPorIdAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Atividade não encontrada.");

        var possuiAcesso = await agendaRepository.PossuiAcessoAsync(
            atividade.AgendaId,
            usuarioId,
            cancellationToken);

        if (!possuiAcesso)
        {
            throw new KeyNotFoundException("Atividade não encontrada.");
        }

        var recorrencia = await recorrenciaRepository.ObterPorAtividadeAsync(
            atividade.Id,
            cancellationToken);
        var excecoes = await ocorrenciaRepository.ListarPorAtividadesAsync(
            [atividade.Id],
            cancellationToken);

        var ocorrencias = ObterOcorrencias(
            atividade,
            recorrencia,
            request.DataInicio,
            request.DataFim,
            excecoes);

        return atividade.ParaDto(ocorrencias, recorrencia?.Ativo == true);
    }

    private static IReadOnlyList<OcorrenciaDto>? ObterOcorrencias(
        Atividade atividade,
        RecorrenciaAtividade? recorrencia,
        DateTime? dataInicio,
        DateTime? dataFim,
        IReadOnlyCollection<AtividadeOcorrencia> excecoes)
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
