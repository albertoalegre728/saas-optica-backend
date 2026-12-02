using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSesionCaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sesion_caja",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tienda_id = table.Column<int>(type: "integer", nullable: false),
                    fecha_apertura = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fecha_cierre = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    efectivo_apertura = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    efectivo_contado = table.Column<decimal>(type: "numeric(12,2)", nullable: true),
                    trabajador_id = table.Column<int>(type: "integer", nullable: false),
                    usuario_apertura_id = table.Column<int>(type: "integer", nullable: false),
                    usuario_cierre_id = table.Column<int>(type: "integer", nullable: true),
                    observacion = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sesion_caja", x => x.id);
                    table.CheckConstraint("ck_sesion_caja_efectivo_apertura", "efectivo_apertura >= 0");
                    table.CheckConstraint("ck_sesion_caja_efectivo_contado", "efectivo_contado IS NULL OR efectivo_contado >= 0");
                    table.CheckConstraint("ck_sesion_caja_fechas", "fecha_cierre IS NULL OR fecha_cierre >= fecha_apertura");
                    table.ForeignKey(
                        name: "FK_sesion_caja_tienda_tienda_id",
                        column: x => x.tienda_id,
                        principalTable: "tienda",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sesion_caja_trabajador_trabajador_id",
                        column: x => x.trabajador_id,
                        principalTable: "trabajador",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sesion_caja_usuario_usuario_apertura_id",
                        column: x => x.usuario_apertura_id,
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_sesion_caja_usuario_usuario_cierre_id",
                        column: x => x.usuario_cierre_id,
                        principalTable: "usuario",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cierre_caja_detalle",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sesion_caja_id = table.Column<int>(type: "integer", nullable: false),
                    medio_pago_id = table.Column<int>(type: "integer", nullable: false),
                    monto = table.Column<decimal>(type: "numeric(12,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cierre_caja_detalle", x => x.id);
                    table.CheckConstraint("ck_cierre_caja_detalle_monto", "monto >= 0");
                    table.ForeignKey(
                        name: "FK_cierre_caja_detalle_medio_pago_medio_pago_id",
                        column: x => x.medio_pago_id,
                        principalTable: "medio_pago",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cierre_caja_detalle_sesion_caja_sesion_caja_id",
                        column: x => x.sesion_caja_id,
                        principalTable: "sesion_caja",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cierre_caja_detalle_medio_pago_id",
                table: "cierre_caja_detalle",
                column: "medio_pago_id");

            migrationBuilder.CreateIndex(
                name: "ux_cierre_caja_detalle_sesion_medio",
                table: "cierre_caja_detalle",
                columns: new[] { "sesion_caja_id", "medio_pago_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_sesion_caja_tienda_fecha",
                table: "sesion_caja",
                columns: new[] { "tienda_id", "fecha_apertura" });

            migrationBuilder.CreateIndex(
                name: "IX_sesion_caja_trabajador_id",
                table: "sesion_caja",
                column: "trabajador_id");

            migrationBuilder.CreateIndex(
                name: "IX_sesion_caja_usuario_apertura_id",
                table: "sesion_caja",
                column: "usuario_apertura_id");

            migrationBuilder.CreateIndex(
                name: "IX_sesion_caja_usuario_cierre_id",
                table: "sesion_caja",
                column: "usuario_cierre_id");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_sesion_caja_tienda_abierta ON sesion_caja (tienda_id) WHERE fecha_cierre IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cierre_caja_detalle");

            migrationBuilder.DropTable(
                name: "sesion_caja");
        }
    }
}
