using AgendaOne.Application.Abstractions;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgendaOne.Infrastructure.Persistence;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public Task<int> SalvarAlteracoesAsync(CancellationToken cancellationToken = default)
        => context.SaveChangesAsync(cancellationToken);
}