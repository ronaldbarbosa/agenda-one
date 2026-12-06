using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.CancelarAtividade;

public sealed record CancelarAtividadeCommand(Guid Id) : IRequest<AtividadeDto>;
