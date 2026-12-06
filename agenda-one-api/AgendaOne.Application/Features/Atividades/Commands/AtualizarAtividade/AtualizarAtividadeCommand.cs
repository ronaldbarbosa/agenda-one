using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.AtualizarAtividade;

public sealed record AtualizarAtividadeCommand(
    Guid Id,
    string Titulo,
    string? Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    bool PermiteConflito,
    int? AntecedenciaNotificacaoMinutos) : IRequest<AtividadeDto>;
