namespace AgendaOne.Application.DTOs;

public sealed record AgendaCompartilhamentoDto(
    Guid Id,
    Guid AgendaId,
    Guid UsuarioId,
    bool Ativo);
