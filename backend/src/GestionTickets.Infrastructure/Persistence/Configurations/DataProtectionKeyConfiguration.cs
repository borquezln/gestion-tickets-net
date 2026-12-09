using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class DataProtectionKeyConfiguration : IEntityTypeConfiguration<DataProtectionKey>
{
    public void Configure(EntityTypeBuilder<DataProtectionKey> builder)
    {
        builder.ToTable("DataProtectionKeys");

        builder.HasKey(key => key.Id).HasName("pk_data_protection_keys");

        builder.Property(key => key.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();
        builder.Property(key => key.FriendlyName)
            .HasColumnName("friendly_name")
            .HasColumnType("varchar(255)");
        builder.Property(key => key.Xml)
            .HasColumnName("xml")
            .HasColumnType("text");
    }
}
