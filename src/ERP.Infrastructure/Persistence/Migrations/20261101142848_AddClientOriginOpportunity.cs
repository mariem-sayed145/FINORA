using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClientOriginOpportunity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OriginOpportunityId",
                table: "Clients",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_OriginOpportunityId",
                table: "Clients",
                column: "OriginOpportunityId",
                unique: true,
                filter: "[OriginOpportunityId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_Opportunities_OriginOpportunityId",
                table: "Clients",
                column: "OriginOpportunityId",
                principalTable: "Opportunities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clients_Opportunities_OriginOpportunityId",
                table: "Clients");

            migrationBuilder.DropIndex(
                name: "IX_Clients_OriginOpportunityId",
                table: "Clients");

            migrationBuilder.DropColumn(
                name: "OriginOpportunityId",
                table: "Clients");
        }
    }
}
