using AgendaOne.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AgendaOne.Infrastructure.Persistence.Configurations;

public sealed class AssinaturaPushConfiguration : IEntityTypeConfiguration<AssinaturaPush>
{
    public void Configure(EntityTypeBuilder<AssinaturaPush> builder)
    {
        builder.ToTable("AssinaturasPush");
        builder.HasKey(assinatura => assinatura.Id);
        builder.Property(assinatura => assinatura.Endpoint).IsRequired().HasMaxLength(2048);
        builder.Property(assinatura => assinatura.ChavePublica).IsRequired().HasMaxLength(256);
        builder.Property(assinatura => assinatura.ChaveAutenticacao).IsRequired().HasMaxLength(256);
        builder.HasOne<Usuario>()
            .WithMany()
            .HasForeignKey(assinatura => assinatura.UsuarioId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(assinatura => assinatura.Endpoint).IsUnique();
        builder.HasIndex(assinatura => assinatura.UsuarioId);
    }
}
