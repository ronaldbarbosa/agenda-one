using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.AtualizarOcorrencia;

public sealed record AtualizarOcorrenciaCommand(
    Guid AtividadeId,
    DateTime DataInicioOriginal,
    string Titulo,
    string? Descricao,
    DateTime DataInicio,
    DateTime DataFim,
    bool PermiteConflito,
    int? AntecedenciaNotificacaoMinutos) : IRequest<OcorrenciaDto>;
