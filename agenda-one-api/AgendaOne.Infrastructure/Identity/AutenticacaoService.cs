using AgendaOne.Application.Abstractions.Services;
using Microsoft.AspNetCore.Identity;

namespace AgendaOne.Infrastructure.Identity;

public sealed class AutenticacaoService(UserManager<AppUser> userManager) : IAutenticacaoService
{
    public async Task CriarCredencialAsync(
        Guid usuarioId,
        string email,
        string senha,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O usuário é obrigatório.", nameof(usuarioId));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("O email é obrigatório.", nameof(email));
        }

        if (string.IsNullOrWhiteSpace(senha))
        {
            throw new ArgumentException("A senha é obrigatória.", nameof(senha));
        }

        var appUser = new AppUser
        {
            Id = usuarioId,
            UserName = email,
            Email = email
        };

        var resultado = await userManager.CreateAsync(appUser, senha);

        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultado.Errors.Select(erro => erro.Description)));
        }
    }

    public async Task<Guid?> AutenticarAsync(
        string email,
        string senha,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            return null;
        }

        var appUser = await userManager.FindByEmailAsync(email);

        if (appUser is null)
        {
            return null;
        }

        var senhaValida = await userManager.CheckPasswordAsync(appUser, senha);

        return senhaValida ? appUser.Id : null;
    }

    public async Task AlterarSenhaAsync(
        Guid usuarioId,
        string senhaAtual,
        string novaSenha,
        CancellationToken cancellationToken = default)
    {
        var appUser = await userManager.FindByIdAsync(usuarioId.ToString());

        if (appUser is null)
        {
            throw new InvalidOperationException("Usuário não encontrado.");
        }

        var resultado = await userManager.ChangePasswordAsync(appUser, senhaAtual, novaSenha);

        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultado.Errors.Select(erro => erro.Description)));
        }
    }

    public async Task AlterarEmailAsync(
        Guid usuarioId,
        string email,
        CancellationToken cancellationToken = default)
    {
        if (usuarioId == Guid.Empty)
        {
            throw new ArgumentException("O usuário é obrigatório.", nameof(usuarioId));
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("O email é obrigatório.", nameof(email));
        }

        var appUser = await userManager.FindByIdAsync(usuarioId.ToString());

        if (appUser is null)
        {
            throw new InvalidOperationException("Usuário não encontrado.");
        }

        appUser.Email = email;
        appUser.UserName = email;

        var resultado = await userManager.UpdateAsync(appUser);

        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", resultado.Errors.Select(erro => erro.Description)));
        }
    }
}
