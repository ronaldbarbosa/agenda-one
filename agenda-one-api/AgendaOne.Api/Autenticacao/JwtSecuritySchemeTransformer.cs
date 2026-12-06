using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AgendaOne.Api.Autenticacao;

public sealed class JwtSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    private const string NomeEsquema = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[NomeEsquema] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Informe o token JWT retornado em /autenticacao/login."
        };

        document.Security ??= new List<OpenApiSecurityRequirement>();
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(NomeEsquema, document)] = []
        });

        return Task.CompletedTask;
    }
}
