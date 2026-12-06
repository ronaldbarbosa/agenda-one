using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Commands.EncerrarRecorrencia;

public sealed record EncerrarRecorrenciaCommand(Guid AtividadeId) : IRequest<Unit>;
