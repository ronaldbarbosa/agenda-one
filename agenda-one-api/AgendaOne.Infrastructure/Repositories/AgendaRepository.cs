using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class AgendaRepository(AppDbContext context) : IAgendaRepository
{
    public void Adicionar(Agenda agenda) => context.Agendas.Add(agenda);

    public async Task<(IReadOnlyList<Agenda> Itens, int Total)> ListarAsync(
        Guid usuarioId,
        string? titulo,
        bool? ativo,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken = default)
    {
        var query = context.Agendas
            .AsNoTracking()
            .Where(agenda => !agenda.FoiExcluido)
            .Where(agenda =>
                agenda.UsuarioId == usuarioId ||
                context.AgendaCompartilhamentos.Any(compartilhamento =>
                    compartilhamento.AgendaId == agenda.Id &&
                    compartilhamento.UsuarioId == usuarioId &&
                    compartilhamento.Ativo &&
                    !compartilhamento.FoiExcluido));

        if (!string.IsNullOrWhiteSpace(titulo))
        {
            var termo = $"%{titulo.Trim()}%";
            query = query.Where(agenda => EF.Functions.ILike(agenda.Titulo, termo));
        }

        if (ativo.HasValue)
        {
            query = query.Where(agenda => agenda.Ativo == ativo.Value);
        }

        var total = await query.CountAsync(cancellationToken);

        var itens = await query
            .OrderBy(agenda => agenda.Titulo)
            .Skip((pagina - 1) * tamanhoPagina)
            .Take(tamanhoPagina)
            .ToListAsync(cancellationToken);

        return (itens, total);
    }

    public Task<Agenda?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Agendas
            .AsNoTracking()
            .FirstOrDefaultAsync(agenda => agenda.Id == id && !agenda.FoiExcluido, cancellationToken);

    public Task<Agenda?> ObterParaAtualizacaoAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Agendas
            .FirstOrDefaultAsync(agenda => agenda.Id == id && !agenda.FoiExcluido, cancellationToken);

    public Task<bool> PossuiAcessoAsync(
        Guid agendaId,
        Guid usuarioId,
        CancellationToken cancellationToken = default)
        => context.Agendas.AnyAsync(
            agenda =>
                agenda.Id == agendaId &&
                !agenda.FoiExcluido &&
                (agenda.UsuarioId == usuarioId ||
                 context.AgendaCompartilhamentos.Any(compartilhamento =>
                     compartilhamento.AgendaId == agenda.Id &&
                     compartilhamento.UsuarioId == usuarioId &&
                     compartilhamento.Ativo &&
                     !compartilhamento.FoiExcluido)),
            cancellationToken);
}
