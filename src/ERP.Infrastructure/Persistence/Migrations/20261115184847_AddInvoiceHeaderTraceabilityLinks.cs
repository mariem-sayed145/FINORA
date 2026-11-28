using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceHeaderTraceabilityLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignmentId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ContractedServiceId",
                table: "Invoices",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_AssignmentId",
                table: "Invoices",
                column: "AssignmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_ContractedServiceId",
                table: "Invoices",
                column: "ContractedServiceId");

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_Assignments_AssignmentId",
                table: "Invoices",
                column: "AssignmentId",
                principalTable: "Assignments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Invoices_ContractServices_ContractedServiceId",
                table: "Invoices",
                column: "ContractedServiceId",
                principalTable: "ContractServices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_Assignments_AssignmentId",
                table: "Invoices");

            migrationBuilder.DropForeignKey(
                name: "FK_Invoices_ContractServices_ContractedServiceId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_AssignmentId",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_ContractedServiceId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "AssignmentId",
                table: "Invoices");

            migrationBuilder.DropColumn(
                name: "ContractedServiceId",
                table: "Invoices");
        }
    }
}
