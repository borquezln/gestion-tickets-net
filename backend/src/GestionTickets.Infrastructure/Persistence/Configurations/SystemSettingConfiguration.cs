using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.ToTable("system_settings", table =>
        {
            table.HasCheckConstraint(
                "ck_system_settings_key",
                "key IN ('TIMEZONE', 'PASSWORD_POLICY', 'EMAIL_DOMAINS')");
            table.HasCheckConstraint("ck_system_settings_value", "btrim(value) <> ''");
            table.HasCheckConstraint("ck_system_settings_version", "version >= 0");
        });

        builder.HasKey(setting => setting.Key).HasName("pk_system_settings");

        builder.Property(setting => setting.Key)
            .HasColumnName("key")
            .HasConversion<string>()
            .HasColumnType("varchar(50)");
        builder.Property(setting => setting.Value).HasColumnName("value").HasColumnType("text").IsRequired();
        builder.Property(setting => setting.UpdatedAt).HasColumnName("updated_at").HasColumnType("timestamptz");
        builder.Property(setting => setting.UpdatedByUserId)
            .HasColumnName("updated_by_user_id")
            .HasColumnType("uuid");
        builder.Property(setting => setting.Version).HasColumnName("version").HasColumnType("integer").IsConcurrencyToken();

        builder.HasOne(setting => setting.UpdatedByUser)
            .WithMany()
            .HasForeignKey(setting => setting.UpdatedByUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_system_settings_updated_by_user_id");

        builder.HasIndex(setting => setting.UpdatedByUserId)
            .HasDatabaseName("ix_system_settings_updated_by_user_id");

        builder.HasData(SeedData.Timezone, SeedData.PasswordPolicy, SeedData.EmailDomains);
    }
}
