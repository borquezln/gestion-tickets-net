using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("roles", table =>
            table.HasCheckConstraint(
                "ck_roles_code",
                "code IN ('SUPERUSER', 'ADMINISTRATIVE', 'AREA_MANAGER', 'AGENT')"));

        builder.HasKey(role => role.Id).HasName("pk_roles");

        builder.Property(role => role.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(role => role.Code)
            .HasColumnName("code")
            .HasConversion<string>()
            .HasColumnType("varchar(50)")
            .IsRequired();
        builder.Property(role => role.Name).HasColumnName("name").HasColumnType("text").IsRequired();

        builder.HasIndex(role => role.Code).IsUnique().HasDatabaseName("uq_roles_code");

        builder.HasData(SeedData.Roles);
    }
}
