using AgendaOne.Api.Models;
using AgendaOne.Application.Abstractions;
using AgendaOne.Application.Common;
using AgendaOne.Application.DTOs;
using AgendaOne.Application.Features.Agendas.Commands.AlterarAtivacaoAgenda;
using AgendaOne.Application.Features.Agendas.Commands.AtualizarAgenda;
using AgendaOne.Application.Features.Agendas.Commands.CompartilharAgenda;
using AgendaOne.Application.Features.Agendas.Commands.CriarAgenda;
using AgendaOne.Application.Features.Agendas.Commands.ExcluirAgenda;
using AgendaOne.Application.Features.Agendas.Commands.RevogarCompartilhamento;
using AgendaOne.Application.Features.Agendas.Queries.ListarAgendas;
using AgendaOne.Application.Features.Agendas.Queries.ListarCompartilhamentosAgenda;
using AgendaOne.Application.Features.Agendas.Queries.ObterAgenda;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
[Authorize]
public class AgendaController(
    ISender sender,
    IUsuarioAtual usuarioAtual,
    ILogger<AgendaController> logger) : ControllerBase
{
    [HttpPost("agendas")]
    [ProducesResponseType<AgendaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AgendaDto>> Criar(CriarAgendaCommand command, CancellationToken ct)
    {
        var agenda = await sender.Send(command, ct);
        logger.LogInformation("Agenda {AgendaId} criada pelo usuário {UsuarioId}.", agenda.Id, agenda.UsuarioId);
        return Ok(agenda);
    }

    [HttpGet("agendas")]
    [ProducesResponseType<PagedResult<AgendaDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<AgendaDto>>> Listar(
        [FromQuery] ListarAgendasQuery query,
        CancellationToken ct)
        => Ok(await sender.Send(query, ct));

    [HttpGet("agendas/{id:guid}")]
    [ProducesResponseType<AgendaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AgendaDto>> Obter(Guid id, CancellationToken ct)
        => Ok(await sender.Send(new ObterAgendaQuery(id), ct));

    [HttpPut("agendas/{id:guid}")]
    [ProducesResponseType<AgendaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AgendaDto>> Atualizar(
        Guid id,
        AtualizarAgendaCommand command,
        CancellationToken ct)
    {
        var agenda = await sender.Send(command with { Id = id }, ct);
        logger.LogInformation("Agenda {AgendaId} atualizada pelo usuário {UsuarioId}.", agenda.Id, agenda.UsuarioId);
        return Ok(agenda);
    }

    [HttpPatch("agendas/{id:guid}/ativacao")]
    [ProducesResponseType<AgendaDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AgendaDto>> AlterarAtivacao(
        Guid id,
        AlterarAtivacaoAgendaCommand command,
        CancellationToken ct)
    {
        var agenda = await sender.Send(command with { Id = id }, ct);
        logger.LogInformation(
            "Agenda {AgendaId} teve seu estado alterado para {Ativo} pelo usuário {UsuarioId}.",
            agenda.Id,
            agenda.Ativo,
            agenda.UsuarioId);
        return Ok(agenda);
    }

    [HttpDelete("agendas/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Excluir(Guid id, CancellationToken ct)
    {
        await sender.Send(new ExcluirAgendaCommand(id), ct);
        logger.LogInformation("Agenda {AgendaId} excluída pelo usuário {UsuarioId}.", id, usuarioAtual.UsuarioId);

        return NoContent();
    }

    [HttpPost("agendas/{id:guid}/compartilhamentos")]
    [ProducesResponseType<AgendaCompartilhamentoDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<AgendaCompartilhamentoDto>> Compartilhar(
        Guid id,
        CompartilharAgendaCommand command,
        CancellationToken ct)
    {
        var compartilhamento = await sender.Send(command with { Id = id }, ct);
        logger.LogInformation(
            "Agenda {AgendaId} compartilhada com o usuário {UsuarioCompartilhadoId} por {UsuarioId}.",
            id,
            compartilhamento.UsuarioId,
            usuarioAtual.UsuarioId);
        return Ok(compartilhamento);
    }

    [HttpDelete("agendas/{id:guid}/compartilhamentos")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Revogar(
        Guid id,
        [FromQuery] string email,
        CancellationToken ct)
    {
        await sender.Send(new RevogarCompartilhamentoCommand(id, email), ct);
        logger.LogInformation("Acesso compartilhado revogado na agenda {AgendaId} por {UsuarioId}.", id, usuarioAtual.UsuarioId);

        return NoContent();
    }

    [HttpGet("agendas/{id:guid}/compartilhamentos")]
    [ProducesResponseType<IReadOnlyList<AgendaCompartilhamentoDetalheDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<AgendaCompartilhamentoDetalheDto>>> ListarCompartilhamentos(
        Guid id,
        CancellationToken ct)
        => Ok(await sender.Send(new ListarCompartilhamentosAgendaQuery(id), ct));
}
