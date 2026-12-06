using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.AtualizarAgenda;

public sealed record AtualizarAgendaCommand(
    Guid Id,
    string Titulo,
    string? Descricao,
    bool PermiteFeriados,
    TimeSpan? DuracaoMinimaAtividade,
    TimeSpan? DuracaoMaximaAtividade,
    bool NotificarCompartilhados = false) : IRequest<AgendaDto>;
