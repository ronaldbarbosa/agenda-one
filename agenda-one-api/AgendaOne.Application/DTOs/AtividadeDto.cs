using AgendaOne.Domain.Enums;

namespace AgendaOne.Application.DTOs;

public sealed record AtividadeDto(
    Guid Id,
    Guid AgendaId,
    string Titulo,
    string? Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    StatusAtividade Status,
    bool PermiteConflito,
    int? AntecedenciaNotificacaoMinutos,
    DateTime CriadoEm,
    DateTime? AtualizadoEm,
    IReadOnlyList<OcorrenciaDto> Ocorrencias,
    bool Recorrente = false);
