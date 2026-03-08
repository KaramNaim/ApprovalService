using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ApprovalService.Infrastructure.Context.Migrations
{
    /// <inheritdoc />
    public partial class AddAmountThresholdsToPolicies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApprovalPolicy_EntityType_Active",
                table: "ApprovalPolicy");

            migrationBuilder.AddColumn<decimal>(
                name: "MaxAmount",
                table: "ApprovalPolicy",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinAmount",
                table: "ApprovalPolicy",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalPolicy_EntityType_Active",
                table: "ApprovalPolicy",
                columns: new[] { "EntityType", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApprovalPolicy_EntityType_Active",
                table: "ApprovalPolicy");

            migrationBuilder.DropColumn(
                name: "MaxAmount",
                table: "ApprovalPolicy");

            migrationBuilder.DropColumn(
                name: "MinAmount",
                table: "ApprovalPolicy");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalPolicy_EntityType_Active",
                table: "ApprovalPolicy",
                columns: new[] { "EntityType", "IsActive" },
                unique: true,
                filter: "[IsActive] = 1");
        }
    }
}
