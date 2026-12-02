using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "venta",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fecha = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fecha_entrega = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cliente_id = table.Column<int>(type: "integer", nullable: false),
                    trabajador_id = table.Column<int>(type: "integer", nullable: false),
                    tienda_id = table.Column<int>(type: "integer", nullable: false),
                    sesion_caja_id = table.Column<int>(type: "integer", nullable: false),
                    serie = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    numero = table.Column<long>(type: "bigint", nullable: false),
                    total = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    estado_orden = table.Column<int>(type: "integer", nullable: false),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    observacion = table.Column<string>(type: "text", nullable: true),
                    motivo_anulacion_venta_id = table.Column<int>(type: "integer", nullable: true),
                    motivo_anulacion_otro = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_venta", x => x.id);
                    table.CheckConstraint("ck_venta_estado_orden", "estado_orden IN (1, 2, 3)");
                    table.CheckConstraint("ck_venta_motivos_anulacion", "(activo = true AND motivo_anulacion_venta_id IS NULL AND motivo_anulacion_otro IS NULL) OR (activo = false AND ((motivo_anulacion_venta_id IS NOT NULL AND motivo_anulacion_otro IS NULL) OR (motivo_anulacion_venta_id IS NULL AND motivo_anulacion_otro IS NOT NULL)))");
                    table.CheckConstraint("ck_venta_numero", "numero >= 1");
                    table.CheckConstraint("ck_venta_total", "total >= 0");
                    table.ForeignKey(
                        name: "FK_venta_cliente_cliente_id",
                        column: x => x.cliente_id,
                        principalTable: "cliente",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_venta_motivo_anulacion_venta_motivo_anulacion_venta_id",
                        column: x => x.motivo_anulacion_venta_id,
                        principalTable: "motivo_anulacion_venta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_venta_sesion_caja_sesion_caja_id",
                        column: x => x.sesion_caja_id,
                        principalTable: "sesion_caja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_venta_tienda_tienda_id",
                        column: x => x.tienda_id,
                        principalTable: "tienda",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_venta_trabajador_trabajador_id",
                        column: x => x.trabajador_id,
                        principalTable: "trabajador",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "detalle_venta",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    venta_id = table.Column<int>(type: "integer", nullable: false),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: false),
                    cantidad = table.Column<int>(type: "integer", nullable: false),
                    precio_unitario = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    precio_costo_unitario = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    descuento = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    importe = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    utilidad = table.Column<decimal>(type: "numeric(12,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_detalle_venta", x => x.id);
                    table.CheckConstraint("ck_detalle_venta_cantidad", "cantidad > 0");
                    table.CheckConstraint("ck_detalle_venta_descuento", "descuento >= 0");
                    table.CheckConstraint("ck_detalle_venta_importe", "importe >= 0");
                    table.CheckConstraint("ck_detalle_venta_precio_costo", "precio_costo_unitario >= 0");
                    table.CheckConstraint("ck_detalle_venta_precio_unitario", "precio_unitario >= 0");
                    table.ForeignKey(
                        name: "FK_detalle_venta_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_detalle_venta_venta_venta_id",
                        column: x => x.venta_id,
                        principalTable: "venta",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_detalle_venta_producto_id",
                table: "detalle_venta",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "ix_detalle_venta_venta_id",
                table: "detalle_venta",
                column: "venta_id");

            migrationBuilder.CreateIndex(
                name: "IX_venta_cliente_id",
                table: "venta",
                column: "cliente_id");

            migrationBuilder.CreateIndex(
                name: "IX_venta_motivo_anulacion_venta_id",
                table: "venta",
                column: "motivo_anulacion_venta_id");

            migrationBuilder.CreateIndex(
                name: "IX_venta_sesion_caja_id",
                table: "venta",
                column: "sesion_caja_id");

            migrationBuilder.CreateIndex(
                name: "ix_venta_tienda_fecha",
                table: "venta",
                columns: new[] { "tienda_id", "fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_venta_trabajador_id",
                table: "venta",
                column: "trabajador_id");

            migrationBuilder.CreateIndex(
                name: "ux_venta_tienda_serie_numero",
                table: "venta",
                columns: new[] { "tienda_id", "serie", "numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "detalle_venta");

            migrationBuilder.DropTable(
                name: "venta");
        }
    }
}
