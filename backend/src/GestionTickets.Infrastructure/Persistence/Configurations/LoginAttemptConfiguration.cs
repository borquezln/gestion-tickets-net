using GestionTickets.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestionTickets.Infrastructure.Persistence.Configurations;

internal sealed class LoginAttemptConfiguration : IEntityTypeConfiguration<LoginAttempt>
{
    public void Configure(EntityTypeBuilder<LoginAttempt> builder)
    {
        builder.ToTable("login_attempts", table =>
        {
            table.HasCheckConstraint("ck_login_attempts_scope", "scope IN ('IDENTIFIER', 'IP')");
            table.HasCheckConstraint("ck_login_attempts_count", "count > 0");
        });

        builder.HasKey(attempt => new { attempt.Scope, attempt.Key }).HasName("pk_login_attempts");

        builder.Property(attempt => attempt.Scope)
            .HasColumnName("scope")
            .HasConversion<string>()
            .HasColumnType("varchar(20)");
        builder.Property(attempt => attempt.Key).HasColumnName("key").HasColumnType("varchar(254)");
        builder.Property(attempt => attempt.WindowStart).HasColumnName("window_start").HasColumnType("timestamptz");
        builder.Property(attempt => attempt.Count).HasColumnName("count").HasColumnType("integer");

        builder.HasIndex(attempt => attempt.WindowStart)
            .HasDatabaseName("ix_login_attempts_window_start");
    }
}
