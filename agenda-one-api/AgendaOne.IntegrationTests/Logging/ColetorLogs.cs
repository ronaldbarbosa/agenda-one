using Microsoft.Extensions.Logging;

namespace AgendaOne.IntegrationTests.Logging;

internal sealed record EntradaLog(
    string Categoria,
    LogLevel Nivel,
    string Mensagem,
    Exception? Excecao,
    IReadOnlyDictionary<string, object?>? Estado);

internal class ColetorLogs : ILogger
{
    private readonly string _categoria;

    public ColetorLogs(string categoria) => _categoria = categoria;

    public List<EntradaLog> Entradas { get; } = [];

    public IReadOnlyDictionary<string, object?>? Escopo { get; private set; }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        Escopo = state is IEnumerable<KeyValuePair<string, object?>> pares
            ? new Dictionary<string, object?>(pares)
            : null;
        return new EscopoVazio();
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var estado = state as IEnumerable<KeyValuePair<string, object?>>;
        Entradas.Add(
            new EntradaLog(
                _categoria,
                logLevel,
                formatter(state, exception),
                exception,
                estado is null ? null : new Dictionary<string, object?>(estado)));
    }

    private sealed class EscopoVazio : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

internal sealed class ColetorLogs<T> : ColetorLogs, ILogger<T>
{
    public ColetorLogs() : base(typeof(T).FullName ?? typeof(T).Name)
    {
    }
}

internal sealed class ColetorLogsProvider : ILoggerProvider
{
    public List<ColetorLogs> Loggers { get; } = [];

    public ILogger CreateLogger(string categoryName)
    {
        var logger = new ColetorLogs(categoryName);
        Loggers.Add(logger);
        return logger;
    }

    public IEnumerable<EntradaLog> Entradas => Loggers.SelectMany(logger => logger.Entradas);

    public void Dispose()
    {
    }
}
