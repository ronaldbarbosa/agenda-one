using FluentValidation;

namespace AgendaOne.Application.Features.Recorrencias.Commands.AtualizarRecorrencia;

public sealed class AtualizarRecorrenciaCommandValidator
    : AbstractValidator<AtualizarRecorrenciaCommand>
{
    public AtualizarRecorrenciaCommandValidator()
    {
        RuleFor(command => command.AtividadeId)
            .NotEmpty().WithMessage("A atividade é obrigatória.");

        RuleFor(command => command.TipoRecorrencia)
            .IsInEnum().WithMessage("O tipo de recorrência é inválido.");

        RuleFor(command => command.DataFim)
            .NotEmpty().WithMessage("A data de fim da recorrência é obrigatória.");
    }
}
