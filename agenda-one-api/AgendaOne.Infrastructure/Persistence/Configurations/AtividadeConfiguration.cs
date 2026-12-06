using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class AtividadeConfiguration : IEntityTypeConfiguration<Atividade>
{
    public void Configure(EntityTypeBuilder<Atividade> builder)
    {
        builder.ToTable("Atividades");
        builder.HasKey(atividade => atividade.Id);

        builder.Property(atividade => atividade.Titulo).IsRequired().HasMaxLength(150);
        builder.Property(atividade => atividade.Descricao).HasMaxLength(1000);

        builder.HasOne<Agenda>()
            .WithMany()
            .HasForeignKey(atividade => atividade.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(atividade => atividade.AgendaId);
    }
}
