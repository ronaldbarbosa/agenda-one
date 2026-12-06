using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ConfirmarAtividade;

public sealed record ConfirmarAtividadeCommand(Guid Id) : IRequest<AtividadeDto>;
