using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EkipGorevApi.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReportIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_CompletedAt_AssigneeId_StartedAt",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_Status_AssigneeId_DueDate",
                table: "Tasks");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId_CompletedAt_StartedAt",
                table: "Tasks",
                columns: new[] { "AssigneeId", "CompletedAt", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId_Status_DueDate",
                table: "Tasks",
                columns: new[] { "AssigneeId", "Status", "DueDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId_CompletedAt_StartedAt",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_AssigneeId_Status_DueDate",
                table: "Tasks");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_AssigneeId",
                table: "Tasks",
                column: "AssigneeId");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_CompletedAt_AssigneeId_StartedAt",
                table: "Tasks",
                columns: new[] { "CompletedAt", "AssigneeId", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_Status_AssigneeId_DueDate",
                table: "Tasks",
                columns: new[] { "Status", "AssigneeId", "DueDate" });
        }
    }
}
