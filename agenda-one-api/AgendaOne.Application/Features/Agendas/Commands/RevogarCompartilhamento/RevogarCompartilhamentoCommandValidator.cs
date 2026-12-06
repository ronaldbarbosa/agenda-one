using FluentValidation;

namespace AgendaOne.Application.Features.Agendas.Commands.RevogarCompartilhamento;

public sealed class RevogarCompartilhamentoCommandValidator
    : AbstractValidator<RevogarCompartilhamentoCommand>
{
    public RevogarCompartilhamentoCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty().WithMessage("A agenda é obrigatória.");

        RuleFor(command => command.Email)
            .NotEmpty().WithMessage("O email é obrigatório.")
            .EmailAddress().WithMessage("Email inválido.")
            .MaximumLength(256).WithMessage("O email deve ter no máximo 256 caracteres.");
    }
}
