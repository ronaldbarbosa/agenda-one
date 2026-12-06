using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Exceptions;
using AgendaOne.Domain.Entities;
using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Commands.RegistrarAssinaturaPush;

public sealed class RegistrarAssinaturaPushCommandHandler(
    IAssinaturaPushRepository assinaturaRepository,
    INotificacoesPushConfiguracao configuracao,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<RegistrarAssinaturaPushCommand, Unit>
{
    public async Task<Unit> Handle(
        RegistrarAssinaturaPushCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        if (!configuracao.Habilitado)
        {
            throw new ServicoIndisponivelException("As notificações push não estão habilitadas.");
        }

        var assinatura = await assinaturaRepository.ObterPorEndpointAsync(
            request.Endpoint,
            cancellationToken);

        if (assinatura is null)
        {
            assinaturaRepository.Adicionar(
                new AssinaturaPush(usuarioId, request.Endpoint, request.ChavePublica, request.ChaveAutenticacao));
        }
        else
        {
            assinatura.Atualizar(
                usuarioId,
                request.Endpoint,
                request.ChavePublica,
                request.ChaveAutenticacao);
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
        return Unit.Value;
    }
}
