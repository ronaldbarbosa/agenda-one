using AgendaOne.Domain.Entities;
using AgendaOne.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AgendaOne.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityUserContext<AppUser, Guid>(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Agenda> Agendas => Set<Agenda>();
    public DbSet<AgendaCompartilhamento> AgendaCompartilhamentos => Set<AgendaCompartilhamento>();
    public DbSet<Atividade> Atividades => Set<Atividade>();
    public DbSet<RecorrenciaAtividade> RecorrenciaAtividades => Set<RecorrenciaAtividade>();
    public DbSet<AtividadeOcorrencia> AtividadeOcorrencias => Set<AtividadeOcorrencia>();
    public DbSet<AssinaturaPush> AssinaturasPush => Set<AssinaturaPush>();
    public DbSet<NotificacaoPushEnviada> NotificacoesPushEnviadas => Set<NotificacaoPushEnviada>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
