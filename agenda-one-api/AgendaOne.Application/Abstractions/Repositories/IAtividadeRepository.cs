using AgendaOne.Domain.Entities;
using AgendaOne.Domain.Enums;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IAtividadeRepository
{
    void Adicionar(Atividade atividade);

    Task<Atividade?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Atividade?> ObterParaAtualizacaoAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Atividade>> ListarPorAgendaAsync(
        Guid agendaId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Atividade>> ListarParaConsultaAsync(
        Guid agendaId,
        StatusAtividade? status,
        string? titulo,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Atividade>> ListarParaConflitoAsync(
        Guid agendaId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Atividade>> ListarParaNotificacaoAsync(
        CancellationToken cancellationToken = default);
}
