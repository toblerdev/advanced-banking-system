using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSyntheticDataAuthorization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "synthetic_data_authorizations",
                schema: "configuration",
                columns: table => new
                {
                    dataset_code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_authorized = table.Column<bool>(type: "boolean", nullable: false),
                    authorized_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    authorized_by = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_synthetic_data_authorizations", x => x.dataset_code);
                    table.CheckConstraint("ck_synthetic_authorizations_authorized_by", "length(btrim(authorized_by)) > 0");
                    table.CheckConstraint("ck_synthetic_authorizations_dataset_code", "dataset_code ~ '^[A-Z0-9_]{1,50}$'");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "synthetic_data_authorizations",
                schema: "configuration");
        }
    }
}
