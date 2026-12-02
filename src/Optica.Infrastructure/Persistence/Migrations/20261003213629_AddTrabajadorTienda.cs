using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrabajadorTienda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_trabajador_id_organizacion_id",
                table: "trabajador",
                columns: new[] { "id", "organizacion_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_tienda_id_organizacion_id",
                table: "tienda",
                columns: new[] { "id", "organizacion_id" });

            migrationBuilder.CreateTable(
                name: "trabajador_tienda",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    trabajador_id = table.Column<int>(type: "integer", nullable: false),
                    tienda_id = table.Column<int>(type: "integer", nullable: false),
                    fecha_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    fecha_fin = table.Column<DateOnly>(type: "date", nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trabajador_tienda", x => x.id);
                    table.ForeignKey(
                        name: "FK_trabajador_tienda_tienda_tienda_id_organizacion_id",
                        columns: x => new { x.tienda_id, x.organizacion_id },
                        principalTable: "tienda",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_trabajador_tienda_trabajador_trabajador_id_organizacion_id",
                        columns: x => new { x.trabajador_id, x.organizacion_id },
                        principalTable: "trabajador",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_trabajador_tienda_tienda_id_organizacion_id",
                table: "trabajador_tienda",
                columns: new[] { "tienda_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "IX_trabajador_tienda_trabajador_id_organizacion_id",
                table: "trabajador_tienda",
                columns: new[] { "trabajador_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "ux_trabajador_tienda_activa",
                table: "trabajador_tienda",
                columns: new[] { "trabajador_id", "tienda_id" },
                unique: true,
                filter: "\"activo\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trabajador_tienda");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_trabajador_id_organizacion_id",
                table: "trabajador");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_tienda_id_organizacion_id",
                table: "tienda");
        }
    }
}
