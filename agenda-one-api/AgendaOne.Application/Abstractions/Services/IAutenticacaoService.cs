namespace AgendaOne.Application.Abstractions.Services;

public interface IAutenticacaoService
{
    Task CriarCredencialAsync(
        Guid usuarioId,
        string email,
        string senha,
        CancellationToken cancellationToken = default);

    Task<Guid?> AutenticarAsync(
        string email,
        string senha,
        CancellationToken cancellationToken = default);

    Task AlterarSenhaAsync(
        Guid usuarioId,
        string senhaAtual,
        string novaSenha,
        CancellationToken cancellationToken = default);

    Task AlterarEmailAsync(
        Guid usuarioId,
        string email,
        CancellationToken cancellationToken = default);
}
