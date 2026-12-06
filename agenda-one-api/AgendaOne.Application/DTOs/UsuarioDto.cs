namespace AgendaOne.Application.DTOs;

public sealed record UsuarioDto(Guid Id, string Nome, string Email, bool Ativo);
