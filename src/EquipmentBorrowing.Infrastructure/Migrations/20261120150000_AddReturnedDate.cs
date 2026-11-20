using EquipmentBorrowing.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentBorrowing.Infrastructure.Migrations;

[DbContext(typeof(EquipmentBorrowingDbContext))]
[Migration("20261120150000_AddReturnedDate")]
public partial class AddReturnedDate : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "ReturnedDate",
            table: "Borrowings",
            type: "date",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ReturnedDate",
            table: "Borrowings");
    }
}
