using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.ExcluirUsuario;

public sealed class ExcluirUsuarioCommandHandler(
    IUsuarioRepository usuarioRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ExcluirUsuarioCommand, Unit>
{
    public async Task<Unit> Handle(
        ExcluirUsuarioCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var usuario = await usuarioRepository.ObterParaAtualizacaoAsync(usuarioId, cancellationToken)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        if (!usuario.Ativo)
        {
            throw new InvalidOperationException("Usuário inativo não permite edição.");
        }

        usuario.Excluir();

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return Unit.Value;
    }
}
