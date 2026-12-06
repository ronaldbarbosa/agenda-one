namespace AgendaOne.Application.DTOs;

public sealed record OcorrenciaDto(
    DateTime DataInicioOriginal,
    DateTime DataInicio,
    DateTime DataFim,
    string Titulo,
    string? Descricao,
    bool PermiteConflito,
    int? AntecedenciaNotificacaoMinutos);
