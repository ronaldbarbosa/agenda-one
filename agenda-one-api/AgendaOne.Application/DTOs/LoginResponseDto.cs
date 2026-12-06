namespace AgendaOne.Application.DTOs;

public sealed record LoginResponseDto(
    string Token,
    DateTime ExpiraEm,
    string TokenRenovacao,
    DateTime RenovacaoExpiraEm,
    UsuarioDto Usuario);
