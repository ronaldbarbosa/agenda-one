using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Queries.ObterPerfil;

public sealed class ObterPerfilQueryHandler(
    IUsuarioRepository usuarioRepository,
    IUsuarioAtual usuarioAtual)
    : IRequestHandler<ObterPerfilQuery, UsuarioDto>
{
    public async Task<UsuarioDto> Handle(
        ObterPerfilQuery request,
        CancellationToken cancellationToken)
    {
        var usuarioId = usuarioAtual.UsuarioId
            ?? throw new UnauthorizedAccessException("Usuário não autenticado.");

        var usuario = await usuarioRepository.ObterPorIdAsync(usuarioId, cancellationToken)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        return usuario.ParaDto();
    }
}
