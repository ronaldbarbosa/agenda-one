namespace AgendaOne.Application.DTOs;

public sealed record AgendaDto(
    Guid Id,
    Guid UsuarioId,
    string Titulo,
    string? Descricao,
    bool PermiteFeriados,
    TimeSpan? DuracaoMinimaAtividade,
    TimeSpan? DuracaoMaximaAtividade,
    bool Ativo,
    DateTime CriadoEm,
    DateTime? AtualizadoEm,
    bool NotificarCompartilhados = false);
