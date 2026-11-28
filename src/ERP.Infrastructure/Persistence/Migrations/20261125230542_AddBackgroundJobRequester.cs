using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ERP.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBackgroundJobRequester : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CorrelationId",
                table: "BackgroundJobs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RequestedByUserId",
                table: "BackgroundJobs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobs_CorrelationId",
                table: "BackgroundJobs",
                column: "CorrelationId");

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJobs_RequestedByUserId_CreatedAt",
                table: "BackgroundJobs",
                columns: new[] { "RequestedByUserId", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BackgroundJobs_CorrelationId",
                table: "BackgroundJobs");

            migrationBuilder.DropIndex(
                name: "IX_BackgroundJobs_RequestedByUserId_CreatedAt",
                table: "BackgroundJobs");

            migrationBuilder.DropColumn(
                name: "CorrelationId",
                table: "BackgroundJobs");

            migrationBuilder.DropColumn(
                name: "RequestedByUserId",
                table: "BackgroundJobs");
        }
    }
}
