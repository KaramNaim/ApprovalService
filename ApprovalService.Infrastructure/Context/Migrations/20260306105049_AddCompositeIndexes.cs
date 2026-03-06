using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ApprovalService.Infrastructure.Context.Migrations
{
    /// <inheritdoc />
    public partial class AddCompositeIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApprovalRequest_Status",
                table: "ApprovalRequest");

            migrationBuilder.DropIndex(
                name: "IX_ApprovalAuditLog_RequestId",
                table: "ApprovalAuditLog");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRequest_Status_CreatedOn",
                table: "ApprovalRequest",
                columns: new[] { "Status", "CreatedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalAuditLog_RequestId_PerformedAt",
                table: "ApprovalAuditLog",
                columns: new[] { "ApprovalRequestId", "PerformedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ApprovalRequest_Status_CreatedOn",
                table: "ApprovalRequest");

            migrationBuilder.DropIndex(
                name: "IX_ApprovalAuditLog_RequestId_PerformedAt",
                table: "ApprovalAuditLog");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRequest_Status",
                table: "ApprovalRequest",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalAuditLog_RequestId",
                table: "ApprovalAuditLog",
                column: "ApprovalRequestId");
        }
    }
}
