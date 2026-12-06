using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Enums;
using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Commands.AtualizarRecorrencia;

public sealed record AtualizarRecorrenciaCommand(
    Guid AtividadeId,
    TipoRecorrencia TipoRecorrencia,
    DateTime DataFim) : IRequest<RecorrenciaDto>;
