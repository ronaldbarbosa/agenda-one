using AgendaOne.Domain.Enums;

namespace AgendaOne.Application.DTOs;

public sealed record RecorrenciaDto(
    Guid Id,
    Guid AtividadeId,
    TipoRecorrencia TipoRecorrencia,
    DateTime DataFim,
    bool Ativo);
