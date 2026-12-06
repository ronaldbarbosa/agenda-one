using AgendaOne.Api.Autenticacao;
using AgendaOne.Api.Middlewares;
using AgendaOne.Api.Servicos;
using AgendaOne.Application;
using AgendaOne.Infrastructure;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' não configurada.");

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString, builder.Configuration);
builder.Services.AddAutenticacaoJwt(builder.Configuration);

builder.Services.AddExpurgo(builder.Configuration);
builder.Services.AddHostedService<NotificacoesPushBackgroundService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<JwtSecuritySchemeTransformer>();
});

var app = builder.Build();

if (app.Configuration.GetValue<bool>("AplicarMigrationsAoIniciar"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseMiddleware<RequestLoggingScopeMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();

app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "v1");
});

if (app.Configuration.GetValue("HttpsRedirection:Habilitado", true))
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}
