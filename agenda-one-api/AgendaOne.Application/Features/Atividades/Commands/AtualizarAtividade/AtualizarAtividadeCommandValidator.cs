using FluentValidation;

namespace AgendaOne.Application.Features.Atividades.Commands.AtualizarAtividade;

public sealed class AtualizarAtividadeCommandValidator : AbstractValidator<AtualizarAtividadeCommand>
{
    public AtualizarAtividadeCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty().WithMessage("A atividade é obrigatória.");

        RuleFor(command => command.Titulo)
            .NotEmpty().WithMessage("O título é obrigatório.")
            .MaximumLength(150).WithMessage("O título deve ter no máximo 150 caracteres.");

        RuleFor(command => command.Descricao)
            .MaximumLength(1000).WithMessage("A descrição deve ter no máximo 1000 caracteres.");

        RuleFor(command => command.DataInicio)
            .NotEmpty().WithMessage("A data de início é obrigatória.");

        RuleFor(command => command.DataFim)
            .NotEmpty().WithMessage("A data de fim é obrigatória.")
            .GreaterThan(command => command.DataInicio)
            .WithMessage("A data de fim deve ser maior que a data de início.");

        RuleFor(command => command.AntecedenciaNotificacaoMinutos)
            .GreaterThanOrEqualTo(0)
            .When(command => command.AntecedenciaNotificacaoMinutos.HasValue)
            .WithMessage("A antecedência da notificação não pode ser negativa.");
    }
}
