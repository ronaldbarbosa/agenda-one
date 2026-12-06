using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class AgendaConfiguration : IEntityTypeConfiguration<Agenda>
{
    public void Configure(EntityTypeBuilder<Agenda> builder)
    {
        builder.ToTable("Agendas");
        builder.HasKey(agenda => agenda.Id);

        builder.Property(agenda => agenda.Titulo).IsRequired().HasMaxLength(150);
        builder.Property(agenda => agenda.Descricao).HasMaxLength(1000);
        builder.Property(agenda => agenda.NotificarCompartilhados).HasDefaultValue(false);

        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(agenda => agenda.UsuarioId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(agenda => agenda.UsuarioId);
    }
}
