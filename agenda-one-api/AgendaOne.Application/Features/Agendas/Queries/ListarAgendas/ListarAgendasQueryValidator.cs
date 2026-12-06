using FluentValidation;

namespace AgendaOne.Application.Features.Agendas.Queries.ListarAgendas;

public sealed class ListarAgendasQueryValidator : AbstractValidator<ListarAgendasQuery>
{
    public ListarAgendasQueryValidator()
    {
        RuleFor(query => query.Titulo)
            .MaximumLength(150).WithMessage("O título deve ter no máximo 150 caracteres.");

        RuleFor(query => query.Pagina)
            .GreaterThanOrEqualTo(1).WithMessage("A página deve ser maior ou igual a 1.");

        RuleFor(query => query.TamanhoPagina)
            .InclusiveBetween(1, 100)
            .WithMessage("O tamanho da página deve estar entre 1 e 100.");
    }
}
