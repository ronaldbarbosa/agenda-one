using AgendaOne.Api.Models;
using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Atividades.Commands.AtualizarAtividade;
using AgendaOne.Application.Features.Atividades.Commands.AtualizarOcorrencia;
using AgendaOne.Application.Features.Atividades.Commands.CancelarAtividade;
using AgendaOne.Application.Features.Atividades.Commands.ConcluirAtividade;
using AgendaOne.Application.Features.Atividades.Commands.ConfirmarAtividade;
using AgendaOne.Application.Features.Atividades.Commands.CriarAtividade;
using AgendaOne.Application.Features.Atividades.Commands.ExcluirAtividade;
using AgendaOne.Application.Features.Atividades.Commands.ExcluirOcorrencia;
using AgendaOne.Application.Features.Atividades.Queries.ListarAtividades;
using AgendaOne.Application.Features.Atividades.Queries.ObterAtividade;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
[Authorize]
public class AtividadeController(
    ISender sender,
    IUsuarioAtual usuarioAtual,
    ILogger<AtividadeController> logger) : ControllerBase
{
    [HttpPost("atividades")]
    [ProducesResponseType<AtividadeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AtividadeDto>> Criar(
        CriarAtividadeCommand command,
        CancellationToken ct)
    {
        var atividade = await sender.Send(command, ct);
        logger.LogInformation(
            "Atividade {AtividadeId} criada na agenda {AgendaId} pelo usuário {UsuarioId}.",
            atividade.Id,
            atividade.AgendaId,
            usuarioAtual.UsuarioId);
        return Ok(atividade);
    }

    [HttpGet("atividades")]
    [ProducesResponseType<PagedResult<AtividadeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<AtividadeDto>>> Listar(
        [FromQuery] ListarAtividadesQuery query,
        CancellationToken ct)
        => Ok(await sender.Send(query, ct));

    [HttpGet("atividades/{id:guid}")]
    [ProducesResponseType<AtividadeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AtividadeDto>> Obter(
        Guid id,
        [FromQuery] DateTime? dataInicio,
        [FromQuery] DateTime? dataFim,
        CancellationToken ct)
        => Ok(await sender.Send(new ObterAtividadeQuery(id, dataInicio, dataFim), ct));

    [HttpPut("atividades/{id:guid}")]
    [ProducesResponseType<AtividadeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AtividadeDto>> Atualizar(
        Guid id,
        AtualizarAtividadeCommand command,
        CancellationToken ct)
    {
        var atividade = await sender.Send(command with { Id = id }, ct);
        logger.LogInformation(
            "Atividade {AtividadeId} atualizada na agenda {AgendaId} pelo usuário {UsuarioId}.",
            atividade.Id,
            atividade.AgendaId,
            usuarioAtual.UsuarioId);
        return Ok(atividade);
    }

    [HttpPut("atividades/{id:guid}/ocorrencias")]
    [ProducesResponseType<OcorrenciaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<OcorrenciaDto>> AtualizarOcorrencia(
        Guid id,
        AtualizarOcorrenciaCommand command,
        CancellationToken ct)
    {
        var ocorrencia = await sender.Send(command with { AtividadeId = id }, ct);
        logger.LogInformation("Ocorrência da atividade {AtividadeId} atualizada.", id);
        return Ok(ocorrencia);
    }

    [HttpDelete("atividades/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        await sender.Send(new ExcluirAtividadeCommand(id), ct);
        logger.LogInformation("Atividade {AtividadeId} excluída pelo usuário {UsuarioId}.", id, usuarioAtual.UsuarioId);

        return NoContent();
    }

    [HttpDelete("atividades/{id:guid}/ocorrencias")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ExcluirOcorrencia(
        Guid id,
        [FromQuery] DateTime dataInicioOriginal,
        CancellationToken ct)
    {
        await sender.Send(new ExcluirOcorrenciaCommand(id, dataInicioOriginal), ct);
        logger.LogInformation("Ocorrência da atividade {AtividadeId} removida.", id);
        return NoContent();
    }

    [HttpPatch("atividades/{id:guid}/confirmacao")]
    [ProducesResponseType<AtividadeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AtividadeDto>> Confirmar(Guid id, CancellationToken ct)
        => await AlterarStatusAsync(id, new ConfirmarAtividadeCommand(id), "confirmada", ct);

    [HttpPatch("atividades/{id:guid}/conclusao")]
    [ProducesResponseType<AtividadeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AtividadeDto>> Concluir(Guid id, CancellationToken ct)
        => await AlterarStatusAsync(id, new ConcluirAtividadeCommand(id), "concluída", ct);

    [HttpPatch("atividades/{id:guid}/cancelamento")]
    [ProducesResponseType<AtividadeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AtividadeDto>> Cancelar(Guid id, CancellationToken ct)
        => await AlterarStatusAsync(id, new CancelarAtividadeCommand(id), "cancelada", ct);

    private async Task<ActionResult<AtividadeDto>> AlterarStatusAsync(
        Guid id,
        IRequest<AtividadeDto> comando,
        string status,
        CancellationToken ct)
    {
        var atividade = await sender.Send(comando, ct);
        logger.LogInformation(
            "Atividade {AtividadeId} marcada como {Status} pelo usuário {UsuarioId}.",
            id,
            status,
            usuarioAtual.UsuarioId);
        return Ok(atividade);
    }
}
