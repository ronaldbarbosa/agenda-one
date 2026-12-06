using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ExcluirAtividade;

public sealed record ExcluirAtividadeCommand(Guid Id) : IRequest<Unit>;
