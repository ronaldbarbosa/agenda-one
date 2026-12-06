using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IAgendaRepository
{
    void Adicionar(Agenda agenda);

    Task<(IReadOnlyList<Agenda> Itens, int Total)> ListarAsync(
        Guid usuarioId,
        string? titulo,
        bool? ativo,
        int pagina,
        int tamanhoPagina,
        CancellationToken cancellationToken = default);

    Task<Agenda?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Agenda?> ObterParaAtualizacaoAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> PossuiAcessoAsync(
        Guid agendaId,
        Guid usuarioId,
        CancellationToken cancellationToken = default);
}
