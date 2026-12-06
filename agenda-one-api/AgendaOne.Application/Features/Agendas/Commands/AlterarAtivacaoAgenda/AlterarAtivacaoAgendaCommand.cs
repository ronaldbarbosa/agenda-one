using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.AlterarAtivacaoAgenda;

public sealed record AlterarAtivacaoAgendaCommand(Guid Id, bool Ativo) : IRequest<AgendaDto>;
