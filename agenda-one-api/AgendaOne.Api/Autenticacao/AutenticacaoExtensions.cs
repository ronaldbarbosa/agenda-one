using System.Text;
using AgendaOne.Api.Models;
using AgendaOne.Application.Abstractions;
using AgendaOne.Infrastructure;
using AgendaOne.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

namespace AgendaOne.Api.Autenticacao;

public static class AutenticacaoExtensions
{
    public static IServiceCollection AddAutenticacaoJwt(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtOptions = configuration.GetSection(JwtOptions.Secao).Get<JwtOptions>()
            ?? throw new InvalidOperationException("Configuração 'Jwt' não encontrada.");
        jwtOptions.Validar();

        services.AddAutenticacaoJwt(jwtOptions);
        services.AddHttpContextAccessor();
        services.AddScoped<IUsuarioAtual, UsuarioAtual>();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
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

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var tipo = context.Principal?.FindFirst(JwtTokenService.ClaimTipoToken)?.Value;
                        if (string.Equals(tipo, JwtTokenService.TipoRenovacao, StringComparison.Ordinal))
                        {
                            context.Fail("Token de renovação não pode ser utilizado como token de acesso.");
                        }
                        return Task.CompletedTask;
                    },
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();

                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";

                        var resposta = new ErroResponse(
                            "Não autorizado",
                            StatusCodes.Status401Unauthorized,
                            "Usuário não autenticado.",
                            context.HttpContext.TraceIdentifier);

                        await context.Response.WriteAsJsonAsync(resposta);
                    },
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/json";

                        var resposta = new ErroResponse(
                            "Acesso negado",
                            StatusCodes.Status403Forbidden,
                            "Você não tem permissão para acessar este recurso.",
                            context.HttpContext.TraceIdentifier);

                        await context.Response.WriteAsJsonAsync(resposta);
                    }
                };
            });

        services.AddAuthorization();

        return services;
    }
}
