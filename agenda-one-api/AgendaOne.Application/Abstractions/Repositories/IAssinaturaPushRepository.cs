using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IAssinaturaPushRepository
{
    void Adicionar(AssinaturaPush assinatura);

    void Remover(AssinaturaPush assinatura);

    Task<AssinaturaPush?> ObterPorEndpointAsync(
        string endpoint,
        CancellationToken cancellationToken = default);

    Task<AssinaturaPush?> ObterPorUsuarioEEndpointAsync(
        Guid usuarioId,
        string endpoint,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AssinaturaPush>> ListarPorUsuariosAsync(
        IReadOnlyCollection<Guid> usuarioIds,
        CancellationToken cancellationToken = default);
}
