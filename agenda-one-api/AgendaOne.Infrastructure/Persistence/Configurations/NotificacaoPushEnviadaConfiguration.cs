using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class NotificacaoPushEnviadaConfiguration : IEntityTypeConfiguration<NotificacaoPushEnviada>
{
    public void Configure(EntityTypeBuilder<NotificacaoPushEnviada> builder)
    {
        builder.ToTable("NotificacoesPushEnviadas");
        builder.HasKey(notificacao => new
        {
            notificacao.AssinaturaPushId,
            notificacao.AtividadeId,
            notificacao.DataInicioOriginal,
            notificacao.DataInicioNotificada
        });
        builder.HasOne<AssinaturaPush>()
            .WithMany()
            .HasForeignKey(notificacao => notificacao.AssinaturaPushId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Atividade>()
            .WithMany()
            .HasForeignKey(notificacao => notificacao.AtividadeId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(notificacao => notificacao.EnviadaEm);
    }
}
