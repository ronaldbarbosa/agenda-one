using AgendaOne.Api.Models;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Recorrencias.Commands.AtualizarRecorrencia;
using AgendaOne.Application.Features.Recorrencias.Commands.CriarRecorrencia;
using AgendaOne.Application.Features.Recorrencias.Commands.EncerrarRecorrencia;
using AgendaOne.Application.Features.Recorrencias.Queries.ObterRecorrencia;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
[Authorize]
public class RecorrenciaController(
    ISender sender,
    ILogger<RecorrenciaController> logger) : ControllerBase
{
    [HttpGet("atividades/{atividadeId:guid}/recorrencia")]
    [ProducesResponseType<RecorrenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecorrenciaDto>> Obter(
        Guid atividadeId,
        CancellationToken ct)
        => Ok(await sender.Send(new ObterRecorrenciaQuery(atividadeId), ct));

    [HttpPost("atividades/{atividadeId:guid}/recorrencia")]
    [ProducesResponseType<RecorrenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RecorrenciaDto>> Criar(
        Guid atividadeId,
        CriarRecorrenciaCommand command,
        CancellationToken ct)
    {
        var recorrencia = await sender.Send(command with { AtividadeId = atividadeId }, ct);
        logger.LogInformation("Recorrência criada para a atividade {AtividadeId}.", atividadeId);
        return Ok(recorrencia);
    }

    [HttpPut("atividades/{atividadeId:guid}/recorrencia")]
    [ProducesResponseType<RecorrenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<RecorrenciaDto>> Atualizar(
        Guid atividadeId,
        AtualizarRecorrenciaCommand command,
        CancellationToken ct)
    {
        var recorrencia = await sender.Send(command with { AtividadeId = atividadeId }, ct);
        logger.LogInformation("Recorrência atualizada para a atividade {AtividadeId}.", atividadeId);
        return Ok(recorrencia);
    }

    [HttpDelete("atividades/{atividadeId:guid}/recorrencia")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Encerrar(Guid atividadeId, CancellationToken ct)
    {
        await sender.Send(new EncerrarRecorrenciaCommand(atividadeId), ct);
        logger.LogInformation("Recorrência encerrada para a atividade {AtividadeId}.", atividadeId);

        return NoContent();
    }
}
