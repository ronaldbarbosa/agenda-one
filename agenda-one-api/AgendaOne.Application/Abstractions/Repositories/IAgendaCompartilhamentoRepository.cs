using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IAgendaCompartilhamentoRepository
{
    void Adicionar(AgendaCompartilhamento compartilhamento);

    Task<AgendaCompartilhamento?> ObterAsync(
        Guid agendaId,
        Guid usuarioId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AgendaCompartilhamento>> ListarPorAgendaAsync(
        Guid agendaId,
        CancellationToken cancellationToken = default);
}
