using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");
        builder.HasKey(usuario => usuario.Id);

        builder.Property(usuario => usuario.Nome).IsRequired().HasMaxLength(150);
        builder.Property(usuario => usuario.Email).IsRequired().HasMaxLength(256);

        builder.HasIndex(usuario => usuario.Email).IsUnique();
    }
}
