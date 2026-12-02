using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDimensionesMontura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "horizontal",
                table: "atributo_montura",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "longitud",
                table: "atributo_montura",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "puente",
                table: "atributo_montura",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "horizontal",
                table: "atributo_montura");

            migrationBuilder.DropColumn(
                name: "longitud",
                table: "atributo_montura");

            migrationBuilder.DropColumn(
                name: "puente",
                table: "atributo_montura");
        }
    }
}
