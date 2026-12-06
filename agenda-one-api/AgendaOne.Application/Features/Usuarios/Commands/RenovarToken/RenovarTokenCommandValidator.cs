using FluentValidation;

namespace AgendaOne.Application.Features.Usuarios.Commands.RenovarToken;

public sealed class RenovarTokenCommandValidator : AbstractValidator<RenovarTokenCommand>
{
    public RenovarTokenCommandValidator()
    {
        RuleFor(command => command.TokenRenovacao)
            .NotEmpty()
            .WithMessage("O token de renovação é obrigatório.");
    }
}
