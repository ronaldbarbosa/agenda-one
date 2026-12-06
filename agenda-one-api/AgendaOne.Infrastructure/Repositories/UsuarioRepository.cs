using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Repositories;

public class UsuarioRepository(AppDbContext context) : IUsuarioRepository
{
    public void Adicionar(Usuario usuario)
        => context.Usuarios.Add(usuario);

    public Task<Usuario?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(usuario => usuario.Id == id && !usuario.FoiExcluido, cancellationToken);

    public Task<Usuario?> ObterParaAtualizacaoAsync(Guid id, CancellationToken cancellationToken = default)
        => context.Usuarios
            .FirstOrDefaultAsync(usuario => usuario.Id == id && !usuario.FoiExcluido, cancellationToken);

    public Task<Usuario?> ObterPorEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var emailNormalizado = email.Trim().ToLower();

        return context.Usuarios
            .AsNoTracking()
            .FirstOrDefaultAsync(
                usuario => !usuario.FoiExcluido && usuario.Email.ToLower() == emailNormalizado,
                cancellationToken);
    }
}
