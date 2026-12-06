using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class RecorrenciaAtividadeRepository(AppDbContext context) : IRecorrenciaAtividadeRepository
{
    public void Adicionar(RecorrenciaAtividade recorrencia)
        => context.RecorrenciaAtividades.Add(recorrencia);

    public Task<RecorrenciaAtividade?> ObterPorAtividadeAsync(
        Guid atividadeId,
        CancellationToken cancellationToken = default)
        => context.RecorrenciaAtividades
            .FirstOrDefaultAsync(
                recorrencia => recorrencia.AtividadeId == atividadeId && !recorrencia.FoiExcluido,
                cancellationToken);

    public async Task<IReadOnlyList<RecorrenciaAtividade>> ListarPorAtividadesAsync(
        IReadOnlyCollection<Guid> atividadeIds,
        CancellationToken cancellationToken = default)
    {
        if (atividadeIds.Count == 0)
        {
            return Array.Empty<RecorrenciaAtividade>();
        }

        return await context.RecorrenciaAtividades
            .Where(recorrencia =>
                atividadeIds.Contains(recorrencia.AtividadeId) && !recorrencia.FoiExcluido)
            .ToListAsync(cancellationToken);
    }
}
