using AgendaOne.Api.Models;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Notificacoes.Commands.RegistrarAssinaturaPush;
using AgendaOne.Application.Features.Notificacoes.Commands.RemoverAssinaturaPush;
using AgendaOne.Application.Features.Notificacoes.Queries.ObterConfiguracaoNotificacoesPush;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
[Authorize]
[Route("notificacoes")]
public sealed class NotificacoesController(ISender sender) : ControllerBase
{
    [HttpGet("configuracao")]
    [ProducesResponseType<ConfiguracaoNotificacoesPushDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ConfiguracaoNotificacoesPushDto>> Configuracao(
        CancellationToken cancellationToken)
        => Ok(await sender.Send(new ObterConfiguracaoNotificacoesPushQuery(), cancellationToken));

    [HttpPost("assinaturas")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Registrar(
        RegistrarAssinaturaPushCommand command,
        CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }

    [HttpDelete("assinaturas")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Remover(
        RemoverAssinaturaPushCommand command,
        CancellationToken cancellationToken)
    {
        await sender.Send(command, cancellationToken);
        return NoContent();
    }
}
