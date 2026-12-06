using System.Security.Claims;

namespace AgendaOne.Api.Middlewares;

public sealed class RequestLoggingScopeMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingScopeMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var scope = new Dictionary<string, object>
        {
            ["TraceId"] = context.TraceIdentifier,
            ["RequestMethod"] = context.Request.Method,
            ["RequestPath"] = context.Request.Path.Value ?? "/"
        };

        using (logger.BeginScope(scope))
        {
            await next(context);

            if (context.Response.StatusCode == StatusCodes.Status403Forbidden)
            {
                var usuarioId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? context.User.FindFirst("sub")?.Value;
                logger.LogWarning(
                    "A requisição foi negada para o usuário {UserId}.",
                    usuarioId);
            }
        }
    }
}
