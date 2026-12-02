using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCorrelativoVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "correlativo_venta",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tienda_id = table.Column<int>(type: "integer", nullable: false),
                    serie = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    ultimo_numero = table.Column<long>(type: "bigint", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_correlativo_venta", x => x.id);
                    table.CheckConstraint("ck_correlativo_venta_ultimo_numero", "ultimo_numero >= 0");
                    table.ForeignKey(
                        name: "FK_correlativo_venta_tienda_tienda_id",
                        column: x => x.tienda_id,
                        principalTable: "tienda",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_correlativo_venta_tienda_id",
                table: "correlativo_venta",
                column: "tienda_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "correlativo_venta");
        }
    }
}
