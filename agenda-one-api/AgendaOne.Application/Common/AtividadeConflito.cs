using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Common;

public static class AtividadeConflito
{
    public static async Task<bool> ExisteAsync(
        IAtividadeRepository atividadeRepository,
        IRecorrenciaAtividadeRepository recorrenciaRepository,
        IAtividadeOcorrenciaRepository ocorrenciaRepository,
        Guid agendaId,
        IReadOnlyList<IntervaloOcorrencia> candidatos,
        Guid? ignorarAtividadeId,
        CancellationToken cancellationToken)
    {
        var atividades = await atividadeRepository.ListarParaConflitoAsync(
            agendaId,
            cancellationToken) ?? Array.Empty<Atividade>();

        var outrasAtividades = atividades
            .Where(atividade => atividade.Id != ignorarAtividadeId)
            .ToList();

        if (outrasAtividades.Count == 0)
        {
            return false;
        }

        var recorrencias = await recorrenciaRepository.ListarPorAtividadesAsync(
            outrasAtividades.Select(atividade => atividade.Id).ToList(),
            cancellationToken) ?? Array.Empty<RecorrenciaAtividade>();

        var recorrenciasPorAtividade = recorrencias
            .ToDictionary(recorrencia => recorrencia.AtividadeId);
        var excecoes = await ocorrenciaRepository.ListarPorAtividadesAsync(
            outrasAtividades.Select(atividade => atividade.Id).ToList(),
            cancellationToken);
        var excecoesPorAtividade = excecoes
            .GroupBy(excecao => excecao.AtividadeId)
            .ToDictionary(
                grupo => grupo.Key,
                grupo => (IReadOnlyCollection<AtividadeOcorrencia>)grupo.ToList());

        return AtividadeOcorrencias.HaConflito(
            candidatos,
            outrasAtividades,
            recorrenciasPorAtividade,
            excecoesPorAtividade);
    }
}
