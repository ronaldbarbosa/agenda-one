using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Exceptions;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.ExcluirAgenda;

public sealed class ExcluirAgendaCommandHandler(
    IAgendaRepository agendaRepository,
    IAtividadeRepository atividadeRepository,
    IRecorrenciaAtividadeRepository recorrenciaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ExcluirAgendaCommand, Unit>
{
    public async Task<Unit> Handle(
        ExcluirAgendaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterParaAtualizacaoAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode remover a agenda.");
        }

        if (!agenda.Ativo)
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        var atividades = await atividadeRepository.ListarPorAgendaAsync(agenda.Id, cancellationToken);
        var atividadesIds = atividades.Select(atividade => atividade.Id).ToList();

        var recorrencias = await recorrenciaRepository.ListarPorAtividadesAsync(
            atividadesIds,
            cancellationToken);

        foreach (var recorrencia in recorrencias)
        {
            recorrencia.Excluir();
        }

        foreach (var atividade in atividades)
        {
            atividade.Excluir();
        }

        agenda.Excluir();

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return Unit.Value;
    }
}
