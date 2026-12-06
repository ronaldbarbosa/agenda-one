using FluentValidation;

namespace AgendaOne.Application.Features.Agendas.Commands.AtualizarAgenda;

public sealed class AtualizarAgendaCommandValidator : AbstractValidator<AtualizarAgendaCommand>
{
    public AtualizarAgendaCommandValidator()
    {
        RuleFor(command => command.Id)
            .NotEmpty().WithMessage("A agenda é obrigatória.");

        RuleFor(command => command.Titulo)
            .NotEmpty().WithMessage("O título é obrigatório.")
            .MaximumLength(150).WithMessage("O título deve ter no máximo 150 caracteres.");

        RuleFor(command => command.Descricao)
            .MaximumLength(1000).WithMessage("A descrição deve ter no máximo 1000 caracteres.");

        RuleFor(command => command.DuracaoMinimaAtividade)
            .GreaterThan(TimeSpan.Zero)
            .When(command => command.DuracaoMinimaAtividade.HasValue)
            .WithMessage("A duração mínima deve ser positiva.");

        RuleFor(command => command.DuracaoMaximaAtividade)
            .GreaterThan(TimeSpan.Zero)
            .When(command => command.DuracaoMaximaAtividade.HasValue)
            .WithMessage("A duração máxima deve ser positiva.");

        RuleFor(command => command.DuracaoMaximaAtividade)
            .GreaterThanOrEqualTo(command => command.DuracaoMinimaAtividade!.Value)
            .When(command => command.DuracaoMinimaAtividade.HasValue &&
                command.DuracaoMaximaAtividade.HasValue)
            .WithMessage("A duração máxima deve ser maior ou igual à duração mínima.");
    }
}
