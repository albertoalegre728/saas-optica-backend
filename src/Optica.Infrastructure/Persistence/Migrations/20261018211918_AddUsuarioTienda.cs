using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUsuarioTienda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "usuario_tienda",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    usuario_id = table.Column<int>(type: "integer", nullable: false),
                    tienda_id = table.Column<int>(type: "integer", nullable: false),
                    fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuario_tienda", x => x.id);
                    table.ForeignKey(
                        name: "FK_usuario_tienda_tienda_tienda_id_organizacion_id",
                        columns: x => new { x.tienda_id, x.organizacion_id },
                        principalTable: "tienda",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_usuario_tienda_usuario_usuario_id_organizacion_id",
                        columns: x => new { x.usuario_id, x.organizacion_id },
                        principalTable: "usuario",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_usuario_tienda_tienda_id_organizacion_id",
                table: "usuario_tienda",
                columns: new[] { "tienda_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "IX_usuario_tienda_usuario_id_organizacion_id",
                table: "usuario_tienda",
                columns: new[] { "usuario_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "ux_usuario_tienda_usuario_tienda",
                table: "usuario_tienda",
                columns: new[] { "usuario_id", "tienda_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "usuario_tienda");
        }
    }
}
