using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInventarioMovimientos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inventario",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    ubicacion_id = table.Column<int>(type: "integer", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventario", x => x.id);
                    table.CheckConstraint("ck_inventario_cantidad", "cantidad >= 0");
                    table.ForeignKey(
                        name: "FK_inventario_organizacion_organizacion_id",
                        column: x => x.organizacion_id,
                        principalTable: "organizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventario_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventario_ubicacion_inventario_ubicacion_id",
                        column: x => x.ubicacion_id,
                        principalTable: "ubicacion_inventario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "movimiento",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    fecha_hora = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    tipo_movimiento = table.Column<string>(type: "text", nullable: false),
                    causa_id = table.Column<int>(type: "integer", nullable: false),
                    trabajador_id = table.Column<int>(type: "integer", nullable: false),
                    usuario_id = table.Column<int>(type: "integer", nullable: false),
                    documento_origen_tipo = table.Column<string>(type: "text", nullable: true),
                    documento_origen_id = table.Column<int>(type: "integer", nullable: true),
                    observacion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movimiento", x => x.id);
                    table.CheckConstraint("ck_movimiento_documento_origen", "(documento_origen_tipo IS NULL AND documento_origen_id IS NULL) OR (documento_origen_tipo IS NOT NULL AND documento_origen_id IS NOT NULL)");
                    table.CheckConstraint("ck_movimiento_tipo", "tipo_movimiento IN ('INGRESO', 'SALIDA', 'TRANSFERENCIA')");
                    table.ForeignKey(
                        name: "FK_movimiento_causa_movimiento_causa_id",
                        column: x => x.causa_id,
                        principalTable: "causa_movimiento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimiento_organizacion_organizacion_id",
                        column: x => x.organizacion_id,
                        principalTable: "organizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimiento_trabajador_trabajador_id_organizacion_id",
                        columns: x => new { x.trabajador_id, x.organizacion_id },
                        principalTable: "trabajador",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimiento_usuario_usuario_id_organizacion_id",
                        columns: x => new { x.usuario_id, x.organizacion_id },
                        principalTable: "usuario",
                        principalColumns: new[] { "id", "organizacion_id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "movimiento_detalle",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    movimiento_id = table.Column<int>(type: "integer", nullable: false),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    ubicacion_id = table.Column<int>(type: "integer", nullable: false),
                    sentido = table.Column<string>(type: "text", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    precio_compra = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    precio_venta = table.Column<decimal>(type: "numeric(12,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_movimiento_detalle", x => x.id);
                    table.CheckConstraint("ck_movimiento_detalle_cantidad", "cantidad > 0");
                    table.CheckConstraint("ck_movimiento_detalle_sentido", "sentido IN ('ENTRADA', 'SALIDA')");
                    table.ForeignKey(
                        name: "FK_movimiento_detalle_movimiento_movimiento_id",
                        column: x => x.movimiento_id,
                        principalTable: "movimiento",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimiento_detalle_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_movimiento_detalle_ubicacion_inventario_ubicacion_id",
                        column: x => x.ubicacion_id,
                        principalTable: "ubicacion_inventario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_inventario_organizacion_producto",
                table: "inventario",
                columns: new[] { "organizacion_id", "producto_id" });

            migrationBuilder.CreateIndex(
                name: "IX_inventario_producto_id",
                table: "inventario",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "ux_inventario_ubicacion_producto",
                table: "inventario",
                columns: new[] { "ubicacion_id", "producto_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_causa_id",
                table: "movimiento",
                column: "causa_id");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_organizacion_fecha",
                table: "movimiento",
                columns: new[] { "organizacion_id", "fecha_hora" });

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_trabajador_id",
                table: "movimiento",
                column: "trabajador_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimiento_trabajador_id_organizacion_id",
                table: "movimiento",
                columns: new[] { "trabajador_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_usuario_id",
                table: "movimiento",
                column: "usuario_id");

            migrationBuilder.CreateIndex(
                name: "IX_movimiento_usuario_id_organizacion_id",
                table: "movimiento",
                columns: new[] { "usuario_id", "organizacion_id" });

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_detalle_movimiento_id",
                table: "movimiento_detalle",
                column: "movimiento_id");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_detalle_producto_id",
                table: "movimiento_detalle",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "ix_movimiento_detalle_ubicacion_id",
                table: "movimiento_detalle",
                column: "ubicacion_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventario");

            migrationBuilder.DropTable(
                name: "movimiento_detalle");

            migrationBuilder.DropTable(
                name: "movimiento");
        }
    }
}
