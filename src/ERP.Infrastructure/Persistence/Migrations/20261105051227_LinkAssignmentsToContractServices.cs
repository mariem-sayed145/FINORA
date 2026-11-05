using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkAssignmentsToContractServices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ContractServiceId",
                table: "Assignments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Assignments_ContractServiceId",
                table: "Assignments",
                column: "ContractServiceId");

            migrationBuilder.AddForeignKey(
                name: "FK_Assignments_ContractServices_ContractServiceId",
                table: "Assignments",
                column: "ContractServiceId",
                principalTable: "ContractServices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Assignments_ContractServices_ContractServiceId",
                table: "Assignments");

            migrationBuilder.DropIndex(
                name: "IX_Assignments_ContractServiceId",
                table: "Assignments");

            migrationBuilder.DropColumn(
                name: "ContractServiceId",
                table: "Assignments");
        }
    }
}
