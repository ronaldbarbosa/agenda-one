using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.AtualizarUsuario;

public sealed class AtualizarUsuarioCommandHandler(
    IUsuarioRepository usuarioRepository,
    IUnitOfWork unitOfWork,
    IUsuarioAtual usuarioAtual,
    IAutenticacaoService autenticacaoService)
    : IRequestHandler<AtualizarUsuarioCommand, UsuarioDto>
{
    public async Task<UsuarioDto> Handle(
        AtualizarUsuarioCommand request,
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

        var email = request.Email.Trim();
        var emailAlterado = !string.Equals(usuario.Email, email, StringComparison.OrdinalIgnoreCase);

        usuario.AtualizarNome(request.Nome);

        if (emailAlterado)
        {
            usuario.AtualizarEmail(email);
            await autenticacaoService.AlterarEmailAsync(usuario.Id, email, cancellationToken);
        }

        await unitOfWork.SalvarAlteracoesAsync(cancellationToken);

        return usuario.ParaDto();
    }
}
