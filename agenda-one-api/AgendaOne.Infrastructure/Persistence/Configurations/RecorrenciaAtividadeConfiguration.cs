using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class RecorrenciaAtividadeConfiguration : IEntityTypeConfiguration<RecorrenciaAtividade>
{
    public void Configure(EntityTypeBuilder<RecorrenciaAtividade> builder)
    {
        builder.ToTable("RecorrenciaAtividades");
        builder.HasKey(recorrencia => recorrencia.Id);

        builder.HasOne<Atividade>()
            .WithMany()
            .HasForeignKey(recorrencia => recorrencia.AtividadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(recorrencia => recorrencia.AtividadeId).IsUnique();
    }
}
