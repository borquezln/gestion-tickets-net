using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestionTickets.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLoginAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "login_attempts",
                columns: table => new
                {
                    scope = table.Column<string>(type: "varchar(20)", nullable: false),
                    key = table.Column<string>(type: "varchar(254)", nullable: false),
                    window_start = table.Column<DateTimeOffset>(type: "timestamptz", nullable: false),
                    count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_login_attempts", x => new { x.scope, x.key });
                    table.CheckConstraint("ck_login_attempts_count", "count > 0");
                    table.CheckConstraint("ck_login_attempts_scope", "scope IN ('IDENTIFIER', 'IP')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_login_attempts_window_start",
                table: "login_attempts",
                column: "window_start");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "login_attempts");
        }
    }
}
