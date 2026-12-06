using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.AlterarAtivacaoUsuario;

public sealed class AlterarAtivacaoUsuarioCommandHandler(
    IUsuarioRepository usuarioRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<AlterarAtivacaoUsuarioCommand, UsuarioDto>
{
    public async Task<UsuarioDto> Handle(
        AlterarAtivacaoUsuarioCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var usuario = await usuarioRepository.ObterParaAtualizacaoAsync(usuarioId, cancellationToken)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        if (request.Ativo)
        {
            usuario.Ativar();
        }
        else
        {
            usuario.Inativar();
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return usuario.ParaDto();
    }
}
