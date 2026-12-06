using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IAtividadeOcorrenciaRepository
{
    void Adicionar(AtividadeOcorrencia ocorrencia);

    Task<AtividadeOcorrencia?> ObterAsync(
        Guid atividadeId,
        DateTime dataInicioOriginal,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AtividadeOcorrencia>> ListarPorAtividadesAsync(
        IReadOnlyCollection<Guid> atividadeIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AtividadeOcorrencia>> ListarParaAtualizacaoAsync(
        Guid atividadeId,
        CancellationToken cancellationToken = default);
}
