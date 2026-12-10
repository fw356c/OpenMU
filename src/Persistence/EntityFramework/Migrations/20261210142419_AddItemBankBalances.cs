using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MUnique.OpenMU.Persistence.EntityFramework.Migrations
{
    /// <inheritdoc />
    public partial class AddItemBankBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ItemBankBalance",
                schema: "data",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    ItemGroup = table.Column<byte>(type: "smallint", nullable: false),
                    ItemNumber = table.Column<short>(type: "smallint", nullable: false),
                    ItemLevel = table.Column<byte>(type: "smallint", nullable: false),
                    Count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ItemBankBalance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ItemBankBalance_Account_AccountId",
                        column: x => x.AccountId,
                        principalSchema: "data",
                        principalTable: "Account",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ItemBankBalance_AccountId",
                schema: "data",
                table: "ItemBankBalance",
                column: "AccountId");

            // The balances of the jewel bank were kept as attributes of the account before.
            migrationBuilder.Sql(@"
INSERT INTO data.""ItemBankBalance"" (""Id"", ""AccountId"", ""ItemGroup"", ""ItemNumber"", ""ItemLevel"", ""Count"")
SELECT gen_random_uuid(), a.""AccountId"", m.""ItemGroup"", m.""ItemNumber"", 0, CAST(a.""Value"" AS integer)
FROM data.""StatAttribute"" a
JOIN (VALUES
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a01'::uuid, 12, 15),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a02'::uuid, 14, 13),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a03'::uuid, 14, 14),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a04'::uuid, 14, 31),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a05'::uuid, 14, 41),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a06'::uuid, 14, 42),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a07'::uuid, 14, 43),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a08'::uuid, 14, 44),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a09'::uuid, 14, 16),
    ('2b8e4f61-9c3a-4d27-8e15-6a3c9f2d7b48'::uuid, 14, 22))
    AS m(""DefinitionId"", ""ItemGroup"", ""ItemNumber"") ON m.""DefinitionId"" = a.""DefinitionId""
WHERE a.""AccountId"" IS NOT NULL AND a.""Value"" >= 1;

DELETE FROM data.""StatAttribute"" a
USING (VALUES
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a01'::uuid), ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a02'::uuid),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a03'::uuid), ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a04'::uuid),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a05'::uuid), ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a06'::uuid),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a07'::uuid), ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a08'::uuid),
    ('4e2a9c71-5b3d-4f86-a1e0-7c9d2b6f3a09'::uuid), ('2b8e4f61-9c3a-4d27-8e15-6a3c9f2d7b48'::uuid))
    AS m(""DefinitionId"")
WHERE a.""DefinitionId"" = m.""DefinitionId"" AND a.""AccountId"" IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ItemBankBalance",
                schema: "data");
        }
    }
}
