using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.CriarAgenda;

public sealed record CriarAgendaCommand(
    string Titulo,
    string? Descricao,
    bool PermiteFeriados,
    TimeSpan? DuracaoMinimaAtividade = null,
    TimeSpan? DuracaoMaximaAtividade = null,
    bool NotificarCompartilhados = false) : IRequest<AgendaDto>;
