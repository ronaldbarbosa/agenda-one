using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class AtividadeOcorrenciaConfiguration : IEntityTypeConfiguration<AtividadeOcorrencia>
{
    public void Configure(EntityTypeBuilder<AtividadeOcorrencia> builder)
    {
        builder.ToTable("AtividadeOcorrencias");
        builder.HasKey(ocorrencia => ocorrencia.Id);

        builder.Property(ocorrencia => ocorrencia.Titulo).HasMaxLength(150);
        builder.Property(ocorrencia => ocorrencia.Descricao).HasMaxLength(1000);

        builder.HasOne<Atividade>()
            .WithMany()
            .HasForeignKey(ocorrencia => ocorrencia.AtividadeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(ocorrencia => new { ocorrencia.AtividadeId, ocorrencia.DataInicioOriginal })
            .IsUnique();
    }
}
