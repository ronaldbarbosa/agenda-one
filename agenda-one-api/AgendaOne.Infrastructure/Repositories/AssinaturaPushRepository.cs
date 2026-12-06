using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class AssinaturaPushRepository(AppDbContext context) : IAssinaturaPushRepository
{
    public void Adicionar(AssinaturaPush assinatura)
        => context.AssinaturasPush.Add(assinatura);

    public void Remover(AssinaturaPush assinatura)
        => context.AssinaturasPush.Remove(assinatura);

    public Task<AssinaturaPush?> ObterPorEndpointAsync(
        string endpoint,
        CancellationToken cancellationToken = default)
        => context.AssinaturasPush.FirstOrDefaultAsync(
            assinatura => assinatura.Endpoint == endpoint,
            cancellationToken);

    public Task<AssinaturaPush?> ObterPorUsuarioEEndpointAsync(
        Guid usuarioId,
        string endpoint,
        CancellationToken cancellationToken = default)
        => context.AssinaturasPush.FirstOrDefaultAsync(
            assinatura =>
                assinatura.UsuarioId == usuarioId &&
                assinatura.Endpoint == endpoint,
            cancellationToken);

    public async Task<IReadOnlyList<AssinaturaPush>> ListarPorUsuariosAsync(
        IReadOnlyCollection<Guid> usuarioIds,
        CancellationToken cancellationToken = default)
    {
        if (usuarioIds.Count == 0)
        {
            return Array.Empty<AssinaturaPush>();
        }

        return await context.AssinaturasPush
            .Where(assinatura => usuarioIds.Contains(assinatura.UsuarioId))
            .ToListAsync(cancellationToken);
    }
}
