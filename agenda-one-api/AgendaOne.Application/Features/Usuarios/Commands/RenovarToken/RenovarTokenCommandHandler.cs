using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.RenovarToken;

public sealed class RenovarTokenCommandHandler(
    IUsuarioRepository usuarioRepository,
    ITokenService tokenService)
    : IRequestHandler<RenovarTokenCommand, LoginResponseDto>
{
    public async Task<LoginResponseDto> Handle(
        RenovarTokenCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = tokenService.ValidarTokenRenovacao(request.TokenRenovacao)
            ?? throw new UnauthorizedAccessException("Token de renovação inválido ou expirado.");

        var usuario = await usuarioRepository.ObterPorIdAsync(usuarioId, cancellationToken)
            ?? throw new UnauthorizedAccessException("Usuário não encontrado.");

        var token = tokenService.GerarToken(usuario.Id, usuario.Email);

        return new LoginResponseDto(
            token.Token,
            token.ExpiraEm,
            token.TokenRenovacao,
            token.RenovacaoExpiraEm,
            usuario.ParaDto());
    }
}
