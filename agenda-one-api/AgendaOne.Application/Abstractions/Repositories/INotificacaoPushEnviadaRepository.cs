using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface INotificacaoPushEnviadaRepository
{
    void Adicionar(NotificacaoPushEnviada notificacao);

    Task<bool> ExisteAsync(
        Guid assinaturaPushId,
        Guid atividadeId,
        DateTime dataInicioOriginal,
        DateTime dataInicioNotificada,
        CancellationToken cancellationToken = default);

    Task<int> RemoverEnviadasAntesAsync(
        DateTime limite,
        CancellationToken cancellationToken = default);
}
