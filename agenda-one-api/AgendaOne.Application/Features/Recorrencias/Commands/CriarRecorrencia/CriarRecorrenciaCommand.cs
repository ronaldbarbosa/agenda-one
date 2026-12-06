using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Enums;
using MediatR;

namespace AgendaOne.Application.Features.Recorrencias.Commands.CriarRecorrencia;

public sealed record CriarRecorrenciaCommand(
    Guid AtividadeId,
    TipoRecorrencia TipoRecorrencia,
    DateTime DataFim) : IRequest<RecorrenciaDto>;
