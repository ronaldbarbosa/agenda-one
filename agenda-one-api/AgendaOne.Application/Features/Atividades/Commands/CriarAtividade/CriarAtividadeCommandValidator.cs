using FluentValidation;
using System;

namespace AgendaOne.Application.Features.Atividades.Commands.CriarAtividade;

public sealed class CriarAtividadeCommandValidator : AbstractValidator<CriarAtividadeCommand>
{
    public CriarAtividadeCommandValidator()
    {
        RuleFor(command => command.AgendaId)
            .NotEmpty().WithMessage("A agenda é obrigatória.");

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

        RuleFor(command => command.TipoRecorrencia)
            .IsInEnum()
            .When(command => command.TipoRecorrencia.HasValue)
            .WithMessage("O tipo de recorrência é inválido.");

        RuleFor(command => command.DataFimRecorrencia)
            .NotNull()
            .When(command => command.TipoRecorrencia.HasValue)
            .WithMessage("A data de fim da recorrência é obrigatória.");

        RuleFor(command => command.TipoRecorrencia)
            .NotNull()
            .When(command => command.DataFimRecorrencia.HasValue)
            .WithMessage("O tipo de recorrência é obrigatório.");

        RuleFor(command => command.DataFimRecorrencia)
            .GreaterThanOrEqualTo(command => command.DataInicio)
            .When(command => command.DataFimRecorrencia.HasValue)
            .WithMessage("A data final da recorrência deve ser igual ou posterior ao início.");
    }
}
