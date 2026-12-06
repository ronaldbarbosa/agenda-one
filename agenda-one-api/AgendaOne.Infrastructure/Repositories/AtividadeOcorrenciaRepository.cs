using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class AtividadeOcorrenciaRepository(AppDbContext context) : IAtividadeOcorrenciaRepository
{
    public void Adicionar(AtividadeOcorrencia ocorrencia)
        => context.AtividadeOcorrencias.Add(ocorrencia);

    public Task<AtividadeOcorrencia?> ObterAsync(
        Guid atividadeId,
        DateTime dataInicioOriginal,
        CancellationToken cancellationToken = default)
        => context.AtividadeOcorrencias.FirstOrDefaultAsync(
            ocorrencia => ocorrencia.AtividadeId == atividadeId &&
                ocorrencia.DataInicioOriginal == dataInicioOriginal,
            cancellationToken);

    public async Task<IReadOnlyList<AtividadeOcorrencia>> ListarPorAtividadesAsync(
        IReadOnlyCollection<Guid> atividadeIds,
        CancellationToken cancellationToken = default)
    {
        if (atividadeIds.Count == 0)
        {
            return Array.Empty<AtividadeOcorrencia>();
        }

        return await context.AtividadeOcorrencias
            .AsNoTracking()
            .Where(ocorrencia => atividadeIds.Contains(ocorrencia.AtividadeId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AtividadeOcorrencia>> ListarParaAtualizacaoAsync(
        Guid atividadeId,
        CancellationToken cancellationToken = default)
        => await context.AtividadeOcorrencias
            .Where(ocorrencia => ocorrencia.AtividadeId == atividadeId)
            .ToListAsync(cancellationToken);
}
