using System.Security.Claims;
using System.Text;
using AgendaOne.Application.Abstractions.Services;
using AgendaOne.Application.DTOs;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AgendaOne.Infrastructure.Identity;

public sealed class JwtTokenService(JwtOptions jwtOptions) : ITokenService
{
    public const string ClaimTipoToken = "token_use";
    public const string TipoAcesso = "access";
    public const string TipoRenovacao = "refresh";

    public TokenAcessoDto GerarToken(Guid usuarioId, string email)
    {
        var agora = DateTime.UtcNow;
        var expiraEm = agora.AddMinutes(jwtOptions.ExpiracaoEmMinutos);
        var renovacaoExpiraEm = agora.AddDays(jwtOptions.ExpiracaoRenovacaoEmDias);

        var token = CriarToken(usuarioId, email, TipoAcesso, expiraEm);
        var tokenRenovacao = CriarToken(usuarioId, email, TipoRenovacao, renovacaoExpiraEm);

        return new TokenAcessoDto(token, expiraEm, tokenRenovacao, renovacaoExpiraEm);
    }

    public Guid? ValidarTokenRenovacao(string tokenRenovacao)
    {
        if (string.IsNullOrWhiteSpace(tokenRenovacao))
        {
            return null;
        }

        var handler = new JsonWebTokenHandler();
        var parametros = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Emissor,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audiencia,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Chave)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        var resultado = handler.ValidateTokenAsync(tokenRenovacao, parametros).GetAwaiter().GetResult();
        if (!resultado.IsValid)
        {
            return null;
        }

        if (!resultado.Claims.TryGetValue(ClaimTipoToken, out var tipo) ||
            !string.Equals(tipo?.ToString(), TipoRenovacao, StringComparison.Ordinal))
        {
            return null;
        }

        var sub = resultado.Claims.TryGetValue(JwtRegisteredClaimNames.Sub, out var subClaim)
            ? subClaim?.ToString()
            : null;

        return Guid.TryParse(sub, out var usuarioId) ? usuarioId : null;
    }

    private string CriarToken(Guid usuarioId, string email, string tipo, DateTime expiraEm)
    {
        var descritor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTipoToken, tipo)
            ]),
            Expires = expiraEm,
            Issuer = jwtOptions.Emissor,
            Audience = jwtOptions.Audiencia,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Chave)),
                SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descritor);
    }
}
