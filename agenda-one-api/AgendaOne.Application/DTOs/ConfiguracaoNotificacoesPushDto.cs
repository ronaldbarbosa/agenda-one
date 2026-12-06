namespace AgendaOne.Application.DTOs;

public sealed record ConfiguracaoNotificacoesPushDto(
    bool Habilitado,
    string? ChavePublica);
