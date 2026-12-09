using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GestionTickets.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPasswordPolicyAndEmailDomainSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_system_settings_key",
                table: "system_settings");

            migrationBuilder.AddColumn<bool>(
                name: "password_must_change",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "provisional_password_expires_at",
                table: "users",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.InsertData(
                table: "system_settings",
                columns: new[] { "key", "updated_at", "updated_by_user_id", "value", "version" },
                values: new object[,]
                {
                    { "EMAIL_DOMAINS", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("3b24326f-5e40-4d5e-81eb-e58adb8eebfd"), "organizacion", 1 },
                    { "PASSWORD_POLICY", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), new Guid("3b24326f-5e40-4d5e-81eb-e58adb8eebfd"), "{\"MinLength\":12,\"MaxLength\":64,\"RequireUppercase\":false,\"RequireDigit\":false,\"RequireSymbol\":false,\"BlockCommonPasswords\":true,\"RotationDays\":0,\"ProvisionalPasswordExpiryHours\":72}", 1 }
                });

            migrationBuilder.UpdateData(
                table: "users",
                keyColumn: "id",
                keyValue: new Guid("3b24326f-5e40-4d5e-81eb-e58adb8eebfd"),
                columns: new[] { "password_must_change", "provisional_password_expires_at" },
                values: new object[] { false, null });

            migrationBuilder.AddCheckConstraint(
                name: "ck_system_settings_key",
                table: "system_settings",
                sql: "key IN ('TIMEZONE', 'PASSWORD_POLICY', 'EMAIL_DOMAINS')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_system_settings_key",
                table: "system_settings");

            migrationBuilder.DeleteData(
                table: "system_settings",
                keyColumn: "key",
                keyValue: "EMAIL_DOMAINS");

            migrationBuilder.DeleteData(
                table: "system_settings",
                keyColumn: "key",
                keyValue: "PASSWORD_POLICY");

            migrationBuilder.DropColumn(
                name: "password_must_change",
                table: "users");

            migrationBuilder.DropColumn(
                name: "provisional_password_expires_at",
                table: "users");

            migrationBuilder.AddCheckConstraint(
                name: "ck_system_settings_key",
                table: "system_settings",
                sql: "key IN ('TIMEZONE')");
        }
    }
}
