using FluentValidation;

namespace AgendaOne.Application.Features.Expurgo.Commands.ExpurgarDados;

public sealed class ExpurgarDadosCommandValidator : AbstractValidator<ExpurgarDadosCommand>
{
    public ExpurgarDadosCommandValidator()
    {
        RuleFor(command => command.RetencaoDias)
            .GreaterThanOrEqualTo(0)
            .WithMessage("O período de retenção não pode ser negativo.");

        RuleFor(command => command.TamanhoLote)
            .GreaterThan(0)
            .WithMessage("O tamanho do lote deve ser maior que zero.");
    }
}
