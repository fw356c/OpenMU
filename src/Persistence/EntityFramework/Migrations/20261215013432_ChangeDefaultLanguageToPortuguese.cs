using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MUnique.OpenMU.Persistence.EntityFramework.Migrations
{
    /// <inheritdoc />
    public partial class ChangeDefaultLanguageToPortuguese : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "LanguageIsoCode",
                schema: "data",
                table: "Account",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "pt",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldDefaultValue: "en");

            // The players of this server speak Portuguese: the accounts which kept the former default get it, too.
            migrationBuilder.Sql("UPDATE data.\"Account\" SET \"LanguageIsoCode\" = 'pt' WHERE \"LanguageIsoCode\" = 'en';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "LanguageIsoCode",
                schema: "data",
                table: "Account",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "en",
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldDefaultValue: "pt");
        }
    }
}
