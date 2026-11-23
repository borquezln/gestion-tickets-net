using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ToTable("permissions");

        builder.HasKey(permission => permission.Id).HasName("pk_permissions");

        builder.Property(permission => permission.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(permission => permission.Code).HasColumnName("code").HasColumnType("varchar(50)").IsRequired();
        builder.Property(permission => permission.Resource).HasColumnName("resource").HasColumnType("varchar(50)").IsRequired();
        builder.Property(permission => permission.Action).HasColumnName("action").HasColumnType("varchar(50)").IsRequired();

        builder.HasIndex(permission => permission.Code).IsUnique().HasDatabaseName("uq_permissions_code");

        builder.HasData(SeedData.Permissions);
    }
}
