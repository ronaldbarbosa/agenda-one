using FluentValidation;

namespace AgendaOne.Application.Features.Atividades.Queries.ObterAtividade;

public sealed class ObterAtividadeQueryValidator : AbstractValidator<ObterAtividadeQuery>
{
    public ObterAtividadeQueryValidator()
    {
        RuleFor(query => query.Id)
            .NotEmpty().WithMessage("A atividade é obrigatória.");

        RuleFor(query => query)
            .Must(query => query.DataInicio.HasValue == query.DataFim.HasValue)
            .WithMessage("Informe a data de início e a data de fim juntas.");

        RuleFor(query => query)
            .Must(query =>
                !query.DataInicio.HasValue ||
                !query.DataFim.HasValue ||
                query.DataFim.Value >= query.DataInicio.Value)
            .WithMessage("A data de fim do período deve ser maior ou igual à data de início.");
    }
}
