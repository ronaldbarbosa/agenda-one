using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ConcluirAtividade;

public sealed record ConcluirAtividadeCommand(Guid Id) : IRequest<AtividadeDto>;
