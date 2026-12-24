using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedUsdCurrencyReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "configuration",
                table: "currencies",
                columns: new[] { "currency_id", "created_at", "currency_code", "currency_name", "currency_numeric_code", "is_active", "is_supported", "minor_unit_digits", "updated_at" },
                values: new object[] { 1L, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "USD", "US Dollar", "840", true, true, (short)2, new DateTimeOffset(new DateTime(2026, 12, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "configuration",
                table: "currencies",
                keyColumn: "currency_id",
                keyValue: 1L);
        }
    }
}
