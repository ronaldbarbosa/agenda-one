using FluentValidation;

namespace AgendaOne.Application.Features.Notificacoes.Commands.RegistrarAssinaturaPush;

public sealed class RegistrarAssinaturaPushCommandValidator : AbstractValidator<RegistrarAssinaturaPushCommand>
{
    private static readonly string[] DominiosPermitidos =
    [
        "fcm.googleapis.com",
        "push.services.mozilla.com",
        "push.apple.com",
        "notify.windows.com"
    ];

    public RegistrarAssinaturaPushCommandValidator()
    {
        RuleFor(command => command.Endpoint)
            .NotEmpty().WithMessage("O endpoint é obrigatório.")
            .Must(endpoint =>
                Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
                uri.Scheme == Uri.UriSchemeHttps)
            .WithMessage("O endpoint da assinatura deve usar HTTPS.")
            .Must(endpoint =>
                Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
                DominioPermitido(uri.Host))
            .WithMessage("O endpoint da assinatura deve pertencer a um serviço de push conhecido.");

        RuleFor(command => command.ChavePublica)
            .NotEmpty().WithMessage("A chave pública é obrigatória.");

        RuleFor(command => command.ChaveAutenticacao)
            .NotEmpty().WithMessage("A chave de autenticação é obrigatória.");
    }

    private static bool DominioPermitido(string host)
        => DominiosPermitidos.Any(dominio =>
            host.Equals(dominio, StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith("." + dominio, StringComparison.OrdinalIgnoreCase));
}
