using AgendaOne.Api.Models;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.Features.Feriados.Queries.ListarFeriados;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AgendaOne.Api.Controllers;

[ApiController]
[Authorize]
public sealed class FeriadoController(ISender sender) : ControllerBase
{
    [HttpGet("feriados")]
    [ProducesResponseType<IReadOnlyList<FeriadoNacional>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErroValidacaoResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ErroResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<FeriadoNacional>>> Listar(
        [FromQuery] ListarFeriadosQuery query,
        CancellationToken cancellationToken)
        => Ok(await sender.Send(query, cancellationToken));
}
