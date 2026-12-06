using FluentValidation;

namespace AgendaOne.Application.Features.Usuarios.Commands.Login;

public class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(command => command.Email)
            .NotEmpty().WithMessage("O email é obrigatório")
            .EmailAddress().WithMessage("Email inválido")
            .MaximumLength(256).WithMessage("O email deve ter no máximo 256 caracteres");

        RuleFor(command => command.Senha)
            .NotEmpty().WithMessage("A senha é obrigatória");
    }
}
