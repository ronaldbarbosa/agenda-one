using AgendaOne.Application.Abstractions.Repositories;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using MediatR;

namespace AgendaOne.Application.Features.Usuarios.Commands.Login;

public sealed class LoginCommandHandler(
    IAutenticacaoService autenticacaoService,
    IUsuarioRepository usuarioRepository,
    ITokenService tokenService)
    : IRequestHandler<LoginCommand, LoginResponseDto>
{
    public async Task<LoginResponseDto> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var usuarioId = await autenticacaoService.AutenticarAsync(
            request.Email,
            request.Senha,
            cancellationToken)
            ?? throw new UnauthorizedAccessException("Email ou senha inválidos.");

        var usuario = await usuarioRepository.ObterPorIdAsync(usuarioId, cancellationToken)
            ?? throw new KeyNotFoundException("Usuário não encontrado.");

        var token = tokenService.GerarToken(usuario.Id, usuario.Email);

        return new LoginResponseDto(
            token.Token,
            token.ExpiraEm,
            token.TokenRenovacao,
            token.RenovacaoExpiraEm,
            usuario.ParaDto());
    }
}
