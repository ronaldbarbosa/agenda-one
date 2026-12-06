using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class AtividadeRepository(AppDbContext context) : IAtividadeRepository
{
    public void Adicionar(Atividade atividade)
        => context.Atividades.Add(atividade);

    public Task<Atividade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Atividades
            .AsNoTracking()
            .FirstOrDefaultAsync(atividade => atividade.Id == id && !atividade.FoiExcluido, cancellationToken);

    public Task<Atividade?> ObterParaAtualizacaoAsync(
        Guid id,
        CancellationToken cancellationToken = default)
        => context.Atividades
            .FirstOrDefaultAsync(atividade => atividade.Id == id && !atividade.FoiExcluido, cancellationToken);

    public async Task<IReadOnlyList<Atividade>> ListarPorAgendaAsync(
        Guid agendaId,
        CancellationToken cancellationToken = default)
        => await context.Atividades
            .Where(atividade => atividade.AgendaId == agendaId && !atividade.FoiExcluido)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Atividade>> ListarParaConsultaAsync(
        Guid agendaId,
        StatusAtividade? status,
        string? titulo,
        CancellationToken cancellationToken = default)
    {
        var consulta = context.Atividades
            .AsNoTracking()
            .Where(atividade => atividade.AgendaId == agendaId && !atividade.FoiExcluido);

        if (status is not null)
        {
            consulta = consulta.Where(atividade => atividade.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(titulo))
        {
            consulta = consulta.Where(atividade => EF.Functions.ILike(atividade.Titulo, $"%{titulo}%"));
        }

        return await consulta
            .OrderBy(atividade => atividade.DataInicio)
            .ThenBy(atividade => atividade.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Atividade>> ListarParaConflitoAsync(
        Guid agendaId,
        CancellationToken cancellationToken = default)
        => await context.Atividades
            .AsNoTracking()
            .Where(atividade => atividade.AgendaId == agendaId && !atividade.FoiExcluido)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Atividade>> ListarParaNotificacaoAsync(
        CancellationToken cancellationToken = default)
        => await context.Atividades
            .AsNoTracking()
            .Where(atividade =>
                !atividade.FoiExcluido &&
                atividade.Status != StatusAtividade.Cancelado &&
                atividade.Status != StatusAtividade.Concluido)
            .ToListAsync(cancellationToken);
}
