using System.Security.Claims;
using AgendaOne.Api.Middlewares;
using AgendaOne.Application.Exceptions;
using AgendaOne.IntegrationTests.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AgendaOne.IntegrationTests;

[Trait("RNF", "RNF04")]
public sealed class MiddlewaresLoggingTests
{
    [Fact]
    public async Task Deve_registrar_escopo_da_requisicao_sem_query_string()
    {
        var logger = new ColetorLogs<RequestLoggingScopeMiddleware>();
        var contexto = new DefaultHttpContext();
        contexto.TraceIdentifier = "trace-123";
        contexto.Request.Method = "POST";
        contexto.Request.Path = "/agendas";
        contexto.Request.QueryString = new QueryString("?token=segredo");
        var chamado = false;

        var middleware = new RequestLoggingScopeMiddleware(
            _ =>
            {
                chamado = true;
                return Task.CompletedTask;
            },
            logger);

        await middleware.InvokeAsync(contexto);

        Assert.True(chamado);
        Assert.NotNull(logger.Escopo);
        Assert.Equal("trace-123", logger.Escopo!["TraceId"]);
        Assert.Equal("POST", logger.Escopo["RequestMethod"]);
        Assert.Equal("/agendas", logger.Escopo["RequestPath"]);
        Assert.Empty(logger.Entradas);
    }

    [Fact]
    public async Task Deve_registrar_aviso_de_acesso_negado_com_usuario()
    {
        var logger = new ColetorLogs<RequestLoggingScopeMiddleware>();
        var contexto = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "usuario-123")],
                    "teste")),
        };
        contexto.TraceIdentifier = "trace-403";
        contexto.Request.Method = "PUT";
        contexto.Request.Path = "/agendas/1";
        contexto.Response.StatusCode = StatusCodes.Status403Forbidden;

        var middleware = new RequestLoggingScopeMiddleware(_ => Task.CompletedTask, logger);

        await middleware.InvokeAsync(contexto);

        var entrada = Assert.Single(logger.Entradas);
        Assert.Equal(LogLevel.Warning, entrada.Nivel);
        Assert.Contains("usuario-123", entrada.Mensagem);
        Assert.DoesNotContain("token", entrada.Mensagem);
    }

    [Fact]
    public async Task Deve_registrar_erro_nao_tratado_com_contexto_seguro()
    {
        var logger = new ColetorLogs<ExceptionMiddleware>();
        var contexto = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(
                new ClaimsIdentity(
                    [new Claim(ClaimTypes.NameIdentifier, "usuario-500")],
                    "teste")),
        };
        contexto.TraceIdentifier = "trace-500";
        contexto.Request.Method = "POST";
        contexto.Request.Path = "/atividades";
        contexto.Request.QueryString = new QueryString("?token=segredo");
        contexto.Response.Body = new MemoryStream();

        var middleware = new ExceptionMiddleware(
            _ => throw new Exception("falha inesperada"),
            logger);

        await middleware.InvokeAsync(contexto);

        Assert.Equal(StatusCodes.Status500InternalServerError, contexto.Response.StatusCode);
        var entrada = Assert.Single(logger.Entradas);
        Assert.Equal(LogLevel.Error, entrada.Nivel);
        Assert.Contains("usuario-500", entrada.Mensagem);
        Assert.Contains("/atividades", entrada.Mensagem);
        Assert.Contains("trace-500", entrada.Mensagem);
        Assert.DoesNotContain("segredo", entrada.Mensagem);
        Assert.NotNull(entrada.Excecao);
    }

    [Fact]
    public async Task Nao_deve_registrar_erro_para_excecao_de_negocio()
    {
        var logger = new ColetorLogs<ExceptionMiddleware>();
        var contexto = new DefaultHttpContext();
        contexto.Response.Body = new MemoryStream();

        var middleware = new ExceptionMiddleware(
            _ => throw new ForbiddenException("Sem acesso."),
            logger);

        await middleware.InvokeAsync(contexto);

        Assert.Equal(StatusCodes.Status403Forbidden, contexto.Response.StatusCode);
        Assert.Empty(logger.Entradas);
    }
}
