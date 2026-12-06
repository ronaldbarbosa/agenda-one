namespace AgendaOne.Application.Abstractions;

public interface IExecucaoExclusiva
{
    Task<bool> ExecutarAsync(
        string chave,
        Func<CancellationToken, Task> operacao,
        CancellationToken cancellationToken = default);
}
