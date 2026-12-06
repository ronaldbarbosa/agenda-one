using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public sealed class NotificacaoPushEnviadaRepository(AppDbContext context)
    : INotificacaoPushEnviadaRepository
{
    public void Adicionar(NotificacaoPushEnviada notificacao)
        => context.NotificacoesPushEnviadas.Add(notificacao);

    public Task<bool> ExisteAsync(
        Guid assinaturaPushId,
        Guid atividadeId,
        DateTime dataInicioOriginal,
        DateTime dataInicioNotificada,
        CancellationToken cancellationToken = default)
        => context.NotificacoesPushEnviadas.AnyAsync(
            notificacao =>
                notificacao.AssinaturaPushId == assinaturaPushId &&
                notificacao.AtividadeId == atividadeId &&
                notificacao.DataInicioOriginal == dataInicioOriginal &&
                notificacao.DataInicioNotificada == dataInicioNotificada,
            cancellationToken);

    public Task<int> RemoverEnviadasAntesAsync(
        DateTime limite,
        CancellationToken cancellationToken = default)
        => context.NotificacoesPushEnviadas
            .Where(notificacao => notificacao.EnviadaEm < limite)
            .ExecuteDeleteAsync(cancellationToken);
}
