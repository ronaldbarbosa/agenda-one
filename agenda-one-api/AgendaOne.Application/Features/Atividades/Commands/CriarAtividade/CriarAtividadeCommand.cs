using AgendaOne.Application.DTOs;
using AgendaOne.Domain.Enums;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.CriarAtividade;

public sealed record CriarAtividadeCommand(
    Guid AgendaId,
    string Titulo,
    string? Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    bool PermiteConflito,
    int? AntecedenciaNotificacaoMinutos,
    TipoRecorrencia? TipoRecorrencia = null,
    DateTime? DataFimRecorrencia = null) : IRequest<AtividadeDto>;
