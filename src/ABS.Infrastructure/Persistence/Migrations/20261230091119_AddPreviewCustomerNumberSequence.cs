using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ABS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPreviewCustomerNumberSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "preview_customer_number_seq",
                schema: "configuration",
                minValue: 1L,
                maxValue: 99999999L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "preview_customer_number_seq",
                schema: "configuration");
        }
    }
}
