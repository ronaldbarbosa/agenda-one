using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using MediatR;

namespace AgendaOne.Application.Features.Notificacoes.Commands.RemoverAssinaturaPush;

public sealed class RemoverAssinaturaPushCommandHandler(
    IAssinaturaPushRepository assinaturaRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<RemoverAssinaturaPushCommand, Unit>
{
    public async Task<Unit> Handle(
        RemoverAssinaturaPushCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var assinatura = await assinaturaRepository.ObterPorUsuarioEEndpointAsync(
            usuarioId,
            request.Endpoint,
            cancellationToken);

        if (assinatura is not null)
        {
            assinaturaRepository.Remover(assinatura);
            await unitOfWork.SalvarAlteracoesAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
