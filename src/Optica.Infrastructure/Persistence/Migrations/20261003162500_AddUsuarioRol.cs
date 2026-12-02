using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsuarioRol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_usuario_id_organizacion_id",
                table: "usuario",
                columns: new[] { "id", "organizacion_id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_rol_id_organizacion_id",
                table: "rol",
                columns: new[] { "id", "organizacion_id" });

            migrationBuilder.CreateTable(
                name: "usuario_rol",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    usuario_id = table.Column<int>(type: "integer", nullable: false),
                    rol_id = table.Column<int>(type: "integer", nullable: false),
                    fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario_rol", x => x.id);
                    table.ForeignKey(
                        name: "FK_usuario_rol_rol_rol_id_organizacion_id",
                        columns: x => new { x.rol_id, x.organizacion_id },
                        principalTable: "rol",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_usuario_rol_usuario_usuario_id_organizacion_id",
                        columns: x => new { x.usuario_id, x.organizacion_id },
                        principalTable: "usuario",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_usuario_rol_rol_id_organizacion_id",
                table: "usuario_rol",
                columns: new[] { "rol_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "IX_usuario_rol_usuario_id_organizacion_id",
                table: "usuario_rol",
                columns: new[] { "usuario_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "ux_usuario_rol_usuario_rol",
                table: "usuario_rol",
                columns: new[] { "usuario_id", "rol_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "usuario_rol");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_usuario_id_organizacion_id",
                table: "usuario");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_rol_id_organizacion_id",
                table: "rol");
        }
    }
}
