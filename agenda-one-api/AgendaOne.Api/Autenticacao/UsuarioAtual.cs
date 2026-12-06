using System.Security.Claims;
using AgendaOne.Application.Abstractions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace AgendaOne.Api.Autenticacao;

public sealed class UsuarioAtual(IHttpContextAccessor httpContextAccessor) : IUsuarioAtual
{
    public Guid? UsuarioId
    {
        get
        {
            var usuario = httpContextAccessor.HttpContext?.User;

            var valor = usuario?.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? usuario?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            return Guid.TryParse(valor, out var usuarioId) ? usuarioId : null;
        }
    }
}
