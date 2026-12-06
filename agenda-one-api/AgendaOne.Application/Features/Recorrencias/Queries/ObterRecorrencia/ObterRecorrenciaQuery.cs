using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Queries.ObterRecorrencia;

public sealed record ObterRecorrenciaQuery(Guid AtividadeId) : IRequest<RecorrenciaDto>;
