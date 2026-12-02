using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDisenoLuna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "diseno_luna",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    nombre = table.Column<string>(type: "varchar(45)", maxLength: 45, nullable: false),
                    descripcion = table.Column<string>(type: "varchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_diseno_luna", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "producto",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    codigo = table.Column<string>(type: "text", nullable: false),
                    descripcion = table.Column<string>(type: "text", nullable: false),
                    familia_id = table.Column<int>(type: "integer", nullable: false),
                    laboratorio_id = table.Column<int>(type: "integer", nullable: true),
                    id_organizacion_creadora = table.Column<int>(type: "integer", nullable: true),
                    activo = table.Column<bool>(type: "boolean", nullable: false),
                    fecha_creacion = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_producto", x => x.id);
                    table.ForeignKey(
                        name: "FK_producto_familia_familia_id",
                        column: x => x.familia_id,
                        principalTable: "familia",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_producto_laboratorio_laboratorio_id",
                        column: x => x.laboratorio_id,
                        principalTable: "laboratorio",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_producto_organizacion_id_organizacion_creadora",
                        column: x => x.id_organizacion_creadora,
                        principalTable: "organizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "atributo_lente_contacto",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    tipo_uso_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_atributo_lente_contacto", x => x.id);
                    table.ForeignKey(
                        name: "FK_atributo_lente_contacto_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_lente_contacto_tipo_uso_tipo_uso_id",
                        column: x => x.tipo_uso_id,
                        principalTable: "tipo_uso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "atributo_luna",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    focalidad_id = table.Column<int>(type: "integer", nullable: false),
                    diseno_luna_id = table.Column<int>(type: "integer", nullable: false),
                    tecnologia_id = table.Column<int>(type: "integer", nullable: false),
                    material_id = table.Column<int>(type: "integer", nullable: false),
                    indice_refraccion_id = table.Column<int>(type: "integer", nullable: false),
                    tratamiento_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_atributo_luna", x => x.id);
                    table.ForeignKey(
                        name: "FK_atributo_luna_diseno_luna_diseno_luna_id",
                        column: x => x.diseno_luna_id,
                        principalTable: "diseno_luna",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_luna_focalidad_luna_focalidad_id",
                        column: x => x.focalidad_id,
                        principalTable: "focalidad_luna",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_luna_indice_refraccion_indice_refraccion_id",
                        column: x => x.indice_refraccion_id,
                        principalTable: "indice_refraccion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_luna_material_luna_material_id",
                        column: x => x.material_id,
                        principalTable: "material_luna",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_luna_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_luna_tecnologia_luna_tecnologia_id",
                        column: x => x.tecnologia_id,
                        principalTable: "tecnologia_luna",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_luna_tratamiento_luna_tratamiento_id",
                        column: x => x.tratamiento_id,
                        principalTable: "tratamiento_luna",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "atributo_montura",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    modelo_id = table.Column<int>(type: "integer", nullable: false),
                    diseno_id = table.Column<int>(type: "integer", nullable: false),
                    color = table.Column<string>(type: "text", nullable: false),
                    genero = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_atributo_montura", x => x.id);
                    table.ForeignKey(
                        name: "FK_atributo_montura_diseno_montura_diseno_id",
                        column: x => x.diseno_id,
                        principalTable: "diseno_montura",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_montura_modelo_montura_modelo_id",
                        column: x => x.modelo_id,
                        principalTable: "modelo_montura",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_atributo_montura_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organizacion_producto",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    organizacion_id = table.Column<int>(type: "integer", nullable: false),
                    producto_id = table.Column<int>(type: "integer", nullable: false),
                    precio_compra = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    precio_venta = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    maneja_inventario = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organizacion_producto", x => x.id);
                    table.ForeignKey(
                        name: "FK_organizacion_producto_organizacion_organizacion_id",
                        column: x => x.organizacion_id,
                        principalTable: "organizacion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organizacion_producto_producto_producto_id",
                        column: x => x.producto_id,
                        principalTable: "producto",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_atributo_lente_contacto_tipo_uso_id",
                table: "atributo_lente_contacto",
                column: "tipo_uso_id");

            migrationBuilder.CreateIndex(
                name: "ux_atributo_lente_contacto_producto_id",
                table: "atributo_lente_contacto",
                column: "producto_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_atributo_luna_diseno_luna_id",
                table: "atributo_luna",
                column: "diseno_luna_id");

            migrationBuilder.CreateIndex(
                name: "IX_atributo_luna_focalidad_id",
                table: "atributo_luna",
                column: "focalidad_id");

            migrationBuilder.CreateIndex(
                name: "IX_atributo_luna_indice_refraccion_id",
                table: "atributo_luna",
                column: "indice_refraccion_id");

            migrationBuilder.CreateIndex(
                name: "IX_atributo_luna_material_id",
                table: "atributo_luna",
                column: "material_id");

            migrationBuilder.CreateIndex(
                name: "IX_atributo_luna_tecnologia_id",
                table: "atributo_luna",
                column: "tecnologia_id");

            migrationBuilder.CreateIndex(
                name: "IX_atributo_luna_tratamiento_id",
                table: "atributo_luna",
                column: "tratamiento_id");

            migrationBuilder.CreateIndex(
                name: "ux_atributo_luna_producto_id",
                table: "atributo_luna",
                column: "producto_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_atributo_montura_diseno_id",
                table: "atributo_montura",
                column: "diseno_id");

            migrationBuilder.CreateIndex(
                name: "IX_atributo_montura_modelo_id",
                table: "atributo_montura",
                column: "modelo_id");

            migrationBuilder.CreateIndex(
                name: "ux_atributo_montura_producto_id",
                table: "atributo_montura",
                column: "producto_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organizacion_producto_producto_id",
                table: "organizacion_producto",
                column: "producto_id");

            migrationBuilder.CreateIndex(
                name: "ux_organizacion_producto_organizacion_producto",
                table: "organizacion_producto",
                columns: new[] { "organizacion_id", "producto_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_producto_familia_id",
                table: "producto",
                column: "familia_id");

            migrationBuilder.CreateIndex(
                name: "ix_producto_id_organizacion_creadora",
                table: "producto",
                column: "id_organizacion_creadora");

            migrationBuilder.CreateIndex(
                name: "ix_producto_laboratorio_id",
                table: "producto",
                column: "laboratorio_id");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_diseno_luna_nombre_lower ON diseno_luna (lower(nombre));");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_producto_codigo_global ON producto (codigo) WHERE id_organizacion_creadora IS NULL;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_producto_codigo_organizacion ON producto (id_organizacion_creadora, codigo) WHERE id_organizacion_creadora IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "atributo_lente_contacto");

            migrationBuilder.DropTable(
                name: "atributo_luna");

            migrationBuilder.DropTable(
                name: "atributo_montura");

            migrationBuilder.DropTable(
                name: "organizacion_producto");

            migrationBuilder.DropTable(
                name: "diseno_luna");

            migrationBuilder.DropTable(
                name: "producto");
        }
    }
}
