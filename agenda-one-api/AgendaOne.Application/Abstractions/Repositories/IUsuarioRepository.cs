using AgendaOne.Domain.Entities;

namespace AgendaOne.Application.Abstractions.Repositories;

public interface IUsuarioRepository
{
    void Adicionar(Usuario usuario);

    Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Usuario?> ObterParaAtualizacaoAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken = default);
}
