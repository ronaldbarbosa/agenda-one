using MediatR;

namespace AgendaOne.Application.Features.Atividades.Commands.ExcluirOcorrencia;

public sealed record ExcluirOcorrenciaCommand(Guid AtividadeId, DateTime DataInicioOriginal) : IRequest<Unit>;
