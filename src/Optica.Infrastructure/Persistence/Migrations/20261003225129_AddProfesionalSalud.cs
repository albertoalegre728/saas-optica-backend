using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProfesionalSalud : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "profesional_salud",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    trabajador_id = table.Column<int>(type: "integer", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profesional_salud", x => x.id);
                    table.ForeignKey(
                        name: "FK_profesional_salud_trabajador_trabajador_id_organizacion_id",
                        columns: x => new { x.trabajador_id, x.organizacion_id },
                        principalTable: "trabajador",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_profesional_salud_trabajador_id_organizacion_id",
                table: "profesional_salud",
                columns: new[] { "trabajador_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "ux_profesional_salud_organizacion_trabajador",
                table: "profesional_salud",
                columns: new[] { "organizacion_id", "trabajador_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "profesional_salud");
        }
    }
}
