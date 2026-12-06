using AgendaOne.Api.Models;
using AgendaOne.Application.Exceptions;
using FluentValidation;

namespace AgendaOne.Api.Middlewares;

public class ExceptionMiddleware(
    RequestDelegate next,
    ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception exception)
    {
        if (exception is ValidationException validationException)
        {
            var erros = validationException.Errors
                .GroupBy(erro => erro.PropertyName)
                .ToDictionary(
                    grupo => grupo.Key,
                    grupo => grupo.Select(erro => erro.ErrorMessage).ToArray());

            var respostaValidacao = new ErroValidacaoResponse(
                "Requisição inválida",
                StatusCodes.Status400BadRequest,
                erros,
                context.TraceIdentifier);

            await EscreverAsync(context, respostaValidacao.Status, respostaValidacao);
            return;
        }

        var (status, title, detail) = exception switch
        {
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Não autorizado",
                exception.Message),

            ForbiddenException => (
                StatusCodes.Status403Forbidden,
                "Acesso negado",
                exception.Message),

            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Recurso não encontrado",
                exception.Message),

            InvalidOperationException => (
                StatusCodes.Status422UnprocessableEntity,
                "Regra de negócio violada",
                exception.Message),

            ServicoIndisponivelException => (
                StatusCodes.Status503ServiceUnavailable,
                "Serviço indisponível",
                exception.Message),

            HttpRequestException => (
                StatusCodes.Status503ServiceUnavailable,
                "Serviço externo indisponível",
                "Não foi possível consultar os feriados. Tente novamente mais tarde."),

            InvalidDataException => (
                StatusCodes.Status502BadGateway,
                "Resposta inválida do serviço externo",
                "A consulta de feriados retornou uma resposta inválida."),

            ArgumentException => (
                StatusCodes.Status400BadRequest,
                "Requisição inválida",
                exception.Message),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Erro interno do servidor",
                "Ocorreu um erro inesperado. Tente novamente mais tarde.")
        };

        var response = new ErroResponse(title, status, detail, context.TraceIdentifier);

        if (status == StatusCodes.Status500InternalServerError)
        {
            var usuarioId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                ?? context.User.FindFirst("sub")?.Value;
            logger.LogError(
                exception,
                "Erro não tratado ao processar {RequestMethod} {RequestPath} para o usuário {UserId}. TraceId: {TraceId}.",
                context.Request.Method,
                context.Request.Path.Value,
                usuarioId,
                context.TraceIdentifier);
        }

        await EscreverAsync(context, status, response);
    }

    private static async Task EscreverAsync(HttpContext context, int status, object resposta)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(resposta);
    }
}
