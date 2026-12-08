using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PolicyService.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyCoverageCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string[]>(
                name: "covered_codes",
                table: "policies",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string[]>(
                name: "excluded_codes",
                table: "policies",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "covered_codes",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "excluded_codes",
                table: "policies");
        }
    }
}
