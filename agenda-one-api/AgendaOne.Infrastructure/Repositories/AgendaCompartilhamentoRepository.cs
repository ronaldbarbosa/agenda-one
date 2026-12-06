using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class AgendaCompartilhamentoRepository(AppDbContext context) : IAgendaCompartilhamentoRepository
{
    public void Adicionar(AgendaCompartilhamento compartilhamento)
        => context.AgendaCompartilhamentos.Add(compartilhamento);

    public Task<AgendaCompartilhamento?> ObterAsync(
        Guid agendaId,
        Guid usuarioId,
        CancellationToken cancellationToken = default)
        => context.AgendaCompartilhamentos
            .FirstOrDefaultAsync(
                compartilhamento =>
                    compartilhamento.AgendaId == agendaId &&
                    compartilhamento.UsuarioId == usuarioId &&
                    !compartilhamento.FoiExcluido,
                cancellationToken);

    public async Task<IReadOnlyList<AgendaCompartilhamento>> ListarPorAgendaAsync(
        Guid agendaId,
        CancellationToken cancellationToken = default)
        => await context.AgendaCompartilhamentos
            .AsNoTracking()
            .Where(compartilhamento =>
                compartilhamento.AgendaId == agendaId && !compartilhamento.FoiExcluido)
            .OrderBy(compartilhamento => compartilhamento.CriadoEm)
            .ToListAsync(cancellationToken);
}
