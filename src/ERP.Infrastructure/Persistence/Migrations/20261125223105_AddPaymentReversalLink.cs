using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentReversalLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ReversalOfPaymentId",
                table: "Payments",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ReversalOfPaymentId",
                table: "Payments",
                column: "ReversalOfPaymentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Payments_ReversalOfPaymentId",
                table: "Payments",
                column: "ReversalOfPaymentId",
                principalTable: "Payments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Payments_Payments_ReversalOfPaymentId",
                table: "Payments");

            migrationBuilder.DropIndex(
                name: "IX_Payments_ReversalOfPaymentId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ReversalOfPaymentId",
                table: "Payments");
        }
    }
}
