using System.Text;
using AgendaOne.Infrastructure.Identity;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace AgendaOne.UnitTests.Infrastructure;

public sealed class JwtTokenServiceTests
{
    private static JwtOptions CriarOptions() => new()
    {
        Chave = "chave-de-testes-com-no-minimo-de-32-bytes-123456",
        Emissor = "AgendaOne.Testes",
        Audiencia = "AgendaOne.Testes",
        ExpiracaoEmMinutos = 30
    };

    [Fact]
    [Trait("RF", "RF08")]
    public async Task Deve_gerar_token_valido_com_claims_do_usuario()
    {
        var options = CriarOptions();
        var service = new JwtTokenService(options);
        var usuarioId = Guid.NewGuid();

        var resultado = service.GerarToken(usuarioId, "usuario@teste.com");

        var validacao = await new JsonWebTokenHandler().ValidateTokenAsync(
            resultado.Token,
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.Emissor,
                ValidateAudience = true,
                ValidAudience = options.Audiencia,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Chave)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            });

        Assert.True(validacao.IsValid);
        Assert.Equal(
            usuarioId.ToString(),
            validacao.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Sub)?.Value);
        Assert.Equal(
            "usuario@teste.com",
            validacao.ClaimsIdentity.FindFirst(JwtRegisteredClaimNames.Email)?.Value);
        Assert.True(resultado.ExpiraEm > DateTime.UtcNow);
    }

    [Fact]
    [Trait("RF", "RF08")]
    public void Deve_lancar_quando_chave_for_curta()
    {
        var options = CriarOptions();
        options.Chave = "curta";

        Assert.Throws<InvalidOperationException>(() => options.Validar());
    }

    [Fact]
    [Trait("RF", "RF08")]
    public void Deve_validar_apenas_token_de_renovacao()
    {
        var options = CriarOptions();
        var service = new JwtTokenService(options);
        var usuarioId = Guid.NewGuid();

        var resultado = service.GerarToken(usuarioId, "usuario@teste.com");

        Assert.True(resultado.RenovacaoExpiraEm > resultado.ExpiraEm);
        Assert.Equal(usuarioId, service.ValidarTokenRenovacao(resultado.TokenRenovacao));
        Assert.Null(service.ValidarTokenRenovacao(resultado.Token));
        Assert.Null(service.ValidarTokenRenovacao("token-invalido"));
    }
}
