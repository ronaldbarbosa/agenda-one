using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Agendas.Commands.CompartilharAgenda;

public sealed class CompartilharAgendaCommandHandler(
    IAgendaRepository agendaRepository,
    IUsuarioRepository usuarioRepository,
    IAgendaCompartilhamentoRepository compartilhamentoRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<CompartilharAgendaCommand, AgendaCompartilhamentoDto>
{
    public async Task<AgendaCompartilhamentoDto> Handle(
        CompartilharAgendaCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var agenda = await agendaRepository.ObterParaAtualizacaoAsync(request.Id, cancellationToken)
            ?? throw new KeyNotFoundException("Agenda não encontrada.");

        if (agenda.UsuarioId != usuarioId)
        {
            throw new ForbiddenException("Somente o dono pode compartilhar a agenda.");
        }

        if (!agenda.Ativo)
        {
            throw new InvalidOperationException("Agenda inativa não permite edição.");
        }

        var email = request.Email.Trim();

        var convidado = await usuarioRepository.ObterPorEmailAsync(email, cancellationToken)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        if (convidado.Id == usuarioId)
        {
            throw new InvalidOperationException("Não é possível compartilhar a agenda consigo mesmo.");
        }

        var compartilhamento = await compartilhamentoRepository.ObterAsync(
            agenda.Id,
            convidado.Id,
            cancellationToken);

        if (compartilhamento is not null)
        {
            if (compartilhamento.Ativo)
            {
                return compartilhamento.ParaDto();
            }

            compartilhamento.Ativar();
        }
        else
        {
            compartilhamento = new AgendaCompartilhamento(agenda.Id, convidado.Id);
            compartilhamentoRepository.Adicionar(compartilhamento);
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return compartilhamento.ParaDto();
    }
}
