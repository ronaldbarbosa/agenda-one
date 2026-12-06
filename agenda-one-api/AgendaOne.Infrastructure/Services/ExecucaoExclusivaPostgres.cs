using AgendaOne.Application.Abstractions;
using AgendaOne.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Services;

public sealed class ExecucaoExclusivaPostgres(AppDbContext contexto) : IExecucaoExclusiva
{
    public async Task<bool> ExecutarAsync(
        string chave,
        Func<CancellationToken, Task> operacao,
        CancellationToken cancellationToken = default)
    {
        await using var transacao = await contexto.Database.BeginTransactionAsync(cancellationToken);

        var bloqueado = await contexto.Database
            .SqlQueryRaw<bool>(
                "SELECT pg_try_advisory_xact_lock(hashtext({0})) AS \"Value\"",
                chave)
            .SingleAsync(cancellationToken);

        if (!bloqueado)
        {
            await transacao.RollbackAsync(cancellationToken);
            return false;
        }

        await operacao(cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return true;
    }
}
