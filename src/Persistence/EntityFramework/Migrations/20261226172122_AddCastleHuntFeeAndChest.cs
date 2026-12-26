using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MUnique.OpenMU.Persistence.EntityFramework.Migrations
{
    /// <inheritdoc />
    public partial class AddCastleHuntFeeAndChest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "ChestGoblinPoints",
                schema: "data",
                table: "CastleSiegeData",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid>(
                name: "ChestId",
                schema: "data",
                table: "CastleSiegeData",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ChestWCoinC",
                schema: "data",
                table: "CastleSiegeData",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "ChestWCoinP",
                schema: "data",
                table: "CastleSiegeData",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "HuntFeeGoblinPoints",
                schema: "data",
                table: "CastleSiegeData",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "HuntFeeVersion",
                schema: "data",
                table: "CastleSiegeData",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "HuntFeeWCoinC",
                schema: "data",
                table: "CastleSiegeData",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "HuntFeeWCoinP",
                schema: "data",
                table: "CastleSiegeData",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "CastleSiegeHuntFeeItem",
                schema: "data",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CastleSiegeDataId = table.Column<Guid>(type: "uuid", nullable: true),
                    ItemGroup = table.Column<byte>(type: "smallint", nullable: false),
                    ItemNumber = table.Column<short>(type: "smallint", nullable: false),
                    ItemLevel = table.Column<byte>(type: "smallint", nullable: false),
                    Quantity = table.Column<byte>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CastleSiegeHuntFeeItem", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CastleSiegeHuntFeeItem_CastleSiegeData_CastleSiegeDataId",
                        column: x => x.CastleSiegeDataId,
                        principalSchema: "data",
                        principalTable: "CastleSiegeData",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CastleSiegeData_ChestId",
                schema: "data",
                table: "CastleSiegeData",
                column: "ChestId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CastleSiegeHuntFeeItem_CastleSiegeDataId",
                schema: "data",
                table: "CastleSiegeHuntFeeItem",
                column: "CastleSiegeDataId");

            migrationBuilder.AddForeignKey(
                name: "FK_CastleSiegeData_ItemStorage_ChestId",
                schema: "data",
                table: "CastleSiegeData",
                column: "ChestId",
                principalSchema: "data",
                principalTable: "ItemStorage",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CastleSiegeData_ItemStorage_ChestId",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropTable(
                name: "CastleSiegeHuntFeeItem",
                schema: "data");

            migrationBuilder.DropIndex(
                name: "IX_CastleSiegeData_ChestId",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "ChestGoblinPoints",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "ChestId",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "ChestWCoinC",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "ChestWCoinP",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "HuntFeeGoblinPoints",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "HuntFeeVersion",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "HuntFeeWCoinC",
                schema: "data",
                table: "CastleSiegeData");

            migrationBuilder.DropColumn(
                name: "HuntFeeWCoinP",
                schema: "data",
                table: "CastleSiegeData");
        }
    }
}
