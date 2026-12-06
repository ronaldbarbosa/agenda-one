using FluentValidation;

namespace AgendaOne.Application.Features.Atividades.Queries.ListarAtividades;

public sealed class ListarAtividadesQueryValidator : AbstractValidator<ListarAtividadesQuery>
{
    public ListarAtividadesQueryValidator()
    {
        RuleFor(query => query.AgendaId)
            .NotEmpty().WithMessage("A agenda é obrigatória.");

        RuleFor(query => query.Titulo)
            .MaximumLength(150).WithMessage("O título deve ter no máximo 150 caracteres.");

        RuleFor(query => query.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("A página deve ser maior ou igual a 1.");

        RuleFor(query => query.TamanhoPagina)
            .InclusiveBetween(1, 100)
            .WithMessage("O tamanho da página deve estar entre 1 e 100.");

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
