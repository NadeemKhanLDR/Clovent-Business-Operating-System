using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clovent.Restaurant.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryPackingAndCollectionReconciliation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DeliveryPacking",
                schema: "Restaurant",
                table: "Orders",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CollectionAttemptId",
                schema: "Restaurant",
                table: "CustomerLedgerEntries",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CustomerCollections",
                schema: "Restaurant",
                table: "BusinessDayCloses",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomerLedgerEntries_CollectionAttemptId",
                schema: "Restaurant",
                table: "CustomerLedgerEntries",
                column: "CollectionAttemptId",
                unique: true,
                filter: "[CollectionAttemptId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CustomerLedgerEntries_CollectionAttemptId",
                schema: "Restaurant",
                table: "CustomerLedgerEntries");

            migrationBuilder.DropColumn(
                name: "DeliveryPacking",
                schema: "Restaurant",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CollectionAttemptId",
                schema: "Restaurant",
                table: "CustomerLedgerEntries");

            migrationBuilder.DropColumn(
                name: "CustomerCollections",
                schema: "Restaurant",
                table: "BusinessDayCloses");
        }
    }
}
