using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IRecorrenciaAtividadeRepository
{
    void Adicionar(RecorrenciaAtividade recorrencia);

    Task<RecorrenciaAtividade?> ObterPorAtividadeAsync(
        Guid atividadeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecorrenciaAtividade>> ListarPorAtividadesAsync(
        IReadOnlyCollection<Guid> atividadeIds,
        CancellationToken cancellationToken = default);
}
