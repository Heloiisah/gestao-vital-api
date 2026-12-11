using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GestaoVital.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnitInventoryScope : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "estoque",
                type: "varchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "Unidade central")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_estoque_Unit_MedicineId",
                table: "estoque",
                columns: new[] { "Unit", "MedicineId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_estoque_Unit_MedicineId",
                table: "estoque");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "estoque");
        }
    }
}
