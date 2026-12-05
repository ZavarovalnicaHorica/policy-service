using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PolicyService.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPolicyListFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string[]>(
                name: "coverage",
                table: "policies",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<decimal>(
                name: "deductible",
                table: "policies",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "holder_name",
                table: "policies",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "limit",
                table: "policies",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "product",
                table: "policies",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_policies_holder_id",
                table: "policies",
                column: "holder_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_policies_holder_id",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "coverage",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "deductible",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "holder_name",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "limit",
                table: "policies");

            migrationBuilder.DropColumn(
                name: "product",
                table: "policies");
        }
    }
}
