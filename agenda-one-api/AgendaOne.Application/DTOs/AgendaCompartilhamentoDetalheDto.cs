namespace AgendaOne.Application.DTOs;

public sealed record AgendaCompartilhamentoDetalheDto(
    Guid Id,
    Guid AgendaId,
    Guid UsuarioId,
    string Email,
    bool Ativo);
