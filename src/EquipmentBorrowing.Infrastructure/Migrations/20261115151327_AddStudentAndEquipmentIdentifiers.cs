
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentBorrowing.Infrastructure.Migrations
{
    public partial class AddStudentAndEquipmentIdentifiers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Equipment_Name",
                table: "Equipment");

            migrationBuilder.AddColumn<string>(
                name: "ContactInformation",
                table: "Students",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StudentNumber",
                table: "Students",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Equipment",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EquipmentIdentifier",
                table: "Equipment",
                type: "text",
                nullable: true);

            // Backfill identifiers for existing records.
            migrationBuilder.Sql(
                """
                UPDATE "Students"
                SET "StudentNumber" = 'STU-' || LPAD("Id"::text, 3, '0');

                UPDATE "Equipment"
                SET "EquipmentIdentifier" = 'EQ-' || LPAD("Id"::text, 3, '0');
                """);

            // Make identifiers required after backfilling.
            migrationBuilder.AlterColumn<string>(
                name: "StudentNumber",
                table: "Students",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EquipmentIdentifier",
                table: "Equipment",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_Contact_NotBlank",
                table: "Students",
                sql: "\"ContactInformation\" IS NULL OR length(btrim(\"ContactInformation\")) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_Name_NotBlank",
                table: "Students",
                sql: "length(btrim(\"Name\")) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Students_StudentNumber_Normalized",
                table: "Students",
                sql: "length(btrim(\"StudentNumber\")) > 0 AND \"StudentNumber\" = upper(btrim(\"StudentNumber\"))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Equipment_Description_NotBlank",
                table: "Equipment",
                sql: "\"Description\" IS NULL OR length(btrim(\"Description\")) > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Equipment_Identifier_Normalized",
                table: "Equipment",
                sql: "length(btrim(\"EquipmentIdentifier\")) > 0 AND \"EquipmentIdentifier\" = upper(btrim(\"EquipmentIdentifier\"))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Equipment_Name_NotBlank",
                table: "Equipment",
                sql: "length(btrim(\"Name\")) > 0");

            migrationBuilder.CreateIndex(
                name: "IX_Students_StudentNumber",
                table: "Students",
                column: "StudentNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_EquipmentIdentifier",
                table: "Equipment",
                column: "EquipmentIdentifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Name",
                table: "Equipment",
                column: "Name");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Students_StudentNumber",
                table: "Students");

            migrationBuilder.DropIndex(
                name: "IX_Equipment_EquipmentIdentifier",
                table: "Equipment");

            migrationBuilder.DropIndex(
                name: "IX_Equipment_Name",
                table: "Equipment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_Contact_NotBlank",
                table: "Students");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_Name_NotBlank",
                table: "Students");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Students_StudentNumber_Normalized",
                table: "Students");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Equipment_Description_NotBlank",
                table: "Equipment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Equipment_Identifier_Normalized",
                table: "Equipment");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Equipment_Name_NotBlank",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ContactInformation",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "StudentNumber",
                table: "Students");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "EquipmentIdentifier",
                table: "Equipment");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Name",
                table: "Equipment",
                column: "Name",
                unique: true);
        }
    }
}
