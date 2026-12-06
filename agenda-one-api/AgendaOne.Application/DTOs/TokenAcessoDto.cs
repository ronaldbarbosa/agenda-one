namespace AgendaOne.Application.DTOs;

public sealed record TokenAcessoDto(
    string Token,
    DateTime ExpiraEm,
    string TokenRenovacao,
    DateTime RenovacaoExpiraEm);
