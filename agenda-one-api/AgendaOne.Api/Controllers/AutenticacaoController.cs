using AgendaOne.Api.Models;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Usuarios.Commands.Login;
using AgendaOne.Application.Features.Usuarios.Commands.RenovarToken;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
public class AutenticacaoController(
    ISender sender,
    ILogger<AutenticacaoController> logger) : ControllerBase
{
    [HttpPost("autenticacao/login")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Login(LoginCommand command, CancellationToken ct)
    {
        try
        {
            var resposta = await sender.Send(command, ct);
            logger.LogInformation("Login concluído para o usuário {UsuarioId}.", resposta.Usuario.Id);
            return Ok(resposta);
        }
        catch (UnauthorizedAccessException)
        {
            logger.LogWarning("Falha de login por credenciais inválidas.");
            throw;
        }
    }

    [HttpPost("autenticacao/renovar")]
    [AllowAnonymous]
    [ProducesResponseType<LoginResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponseDto>> Renovar(
        RenovarTokenCommand command,
        CancellationToken ct)
    {
        var resposta = await sender.Send(command, ct);
        logger.LogInformation("Token renovado para o usuário {UsuarioId}.", resposta.Usuario.Id);
        return Ok(resposta);
    }
}
