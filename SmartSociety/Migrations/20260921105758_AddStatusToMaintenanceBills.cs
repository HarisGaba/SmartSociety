using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartSociety.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusToMaintenanceBills : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "MaintenanceBills",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Status",
                table: "MaintenanceBills");
        }
    }
}
