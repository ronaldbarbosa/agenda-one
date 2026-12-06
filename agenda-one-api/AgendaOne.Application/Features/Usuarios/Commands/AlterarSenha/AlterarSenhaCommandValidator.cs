using FluentValidation;

namespace AgendaOne.Application.Features.Usuarios.Commands.AlterarSenha;

public class AlterarSenhaCommandValidator : AbstractValidator<AlterarSenhaCommand>
{
    public AlterarSenhaCommandValidator()
    {
        RuleFor(command => command.SenhaAtual)
            .NotEmpty().WithMessage("A senha atual é obrigatória");

        RuleFor(command => command.NovaSenha)
            .NotEmpty().WithMessage("A nova senha é obrigatória");
    }
}
