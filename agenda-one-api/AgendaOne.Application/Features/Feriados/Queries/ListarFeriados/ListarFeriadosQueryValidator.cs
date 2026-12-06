using FluentValidation;

namespace AgendaOne.Application.Features.Feriados.Queries.ListarFeriados;

public sealed class ListarFeriadosQueryValidator : AbstractValidator<ListarFeriadosQuery>
{
    public ListarFeriadosQueryValidator()
    {
        RuleFor(query => query.DataInicio)
            .NotEqual(default(DateOnly))
            .WithMessage("A data de início é obrigatória.");

        RuleFor(query => query.DataFim)
            .NotEqual(default(DateOnly))
            .WithMessage("A data de fim é obrigatória.");

        RuleFor(query => query)
            .Must(query => query.DataFim >= query.DataInicio)
            .WithMessage("A data de fim deve ser maior ou igual à data de início.");

        RuleFor(query => query)
            .Must(query => query.DataFim.DayNumber - query.DataInicio.DayNumber <= 30)
            .WithMessage("Informe um período válido de até 31 dias.");
    }
}
