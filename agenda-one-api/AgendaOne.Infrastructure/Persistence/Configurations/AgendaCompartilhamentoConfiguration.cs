using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class AgendaCompartilhamentoConfiguration : IEntityTypeConfiguration<AgendaCompartilhamento>
{
    public void Configure(EntityTypeBuilder<AgendaCompartilhamento> builder)
    {
        builder.ToTable("AgendaCompartilhamentos");
        builder.HasKey(compartilhamento => compartilhamento.Id);

        builder.HasOne<Agenda>()
            .WithMany()
            .HasForeignKey(compartilhamento => compartilhamento.AgendaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(compartilhamento => compartilhamento.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(compartilhamento => new { compartilhamento.AgendaId, compartilhamento.UsuarioId })
            .IsUnique();
    }
}
