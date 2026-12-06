using AgendaOne.Api.Models;
using AgendaOne.Application.Abstractions;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Usuarios.Commands.AlterarAtivacaoUsuario;
using AgendaOne.Application.Features.Usuarios.Commands.AlterarSenha;
using AgendaOne.Application.Features.Usuarios.Commands.AtualizarUsuario;
using AgendaOne.Application.Features.Usuarios.Commands.CriarUsuario;
using AgendaOne.Application.Features.Usuarios.Commands.ExcluirUsuario;
using AgendaOne.Application.Features.Usuarios.Queries.ObterPerfil;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
public class UsuarioController(
    ISender sender,
    IUsuarioAtual usuarioAtual,
    ILogger<UsuarioController> logger) : ControllerBase
{
    [HttpPost("usuarios")]
    [AllowAnonymous]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<UsuarioDto>> Criar(CriarUsuarioCommand command, CancellationToken ct)
    {
        var usuario = await sender.Send(command, ct);
        logger.LogInformation("Conta criada para o usuário {UsuarioId}.", usuario.Id);
        return Ok(usuario);
    }

    [HttpGet("usuarios/perfil")]
    [Authorize]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDto>> ObterPerfil(CancellationToken ct)
        => Ok(await sender.Send(new ObterPerfilQuery(), ct));

    [HttpPut("usuarios/perfil")]
    [Authorize]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<UsuarioDto>> AtualizarPerfil(AtualizarUsuarioCommand command, CancellationToken ct)
    {
        var usuario = await sender.Send(command, ct);
        logger.LogInformation("Perfil atualizado para o usuário {UsuarioId}.", usuario.Id);
        return Ok(usuario);
    }

    [HttpPatch("usuarios/ativacao")]
    [Authorize]
    [ProducesResponseType<UsuarioDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UsuarioDto>> AlterarAtivacao(AlterarAtivacaoUsuarioCommand command, CancellationToken ct)
    {
        var usuario = await sender.Send(command, ct);
        logger.LogInformation(
            "Estado da conta alterado para {Ativo} para o usuário {UsuarioId}.",
            usuario.Ativo,
            usuario.Id);
        return Ok(usuario);
    }

    [HttpDelete("usuarios/perfil")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Excluir(CancellationToken ct)
    {
        await sender.Send(new ExcluirUsuarioCommand(), ct);
        logger.LogInformation("Conta excluída para o usuário {UsuarioId}.", usuarioAtual.UsuarioId);

        return NoContent();
    }

    [HttpPut("usuarios/senha")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AlterarSenha(AlterarSenhaCommand command, CancellationToken ct)
    {
        await sender.Send(command, ct);
        logger.LogInformation("Senha alterada para o usuário {UsuarioId}.", usuarioAtual.UsuarioId);

        return NoContent();
    }
}
