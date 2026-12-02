using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Optica.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GlobalUsernameUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    duplicados text;
                BEGIN
                    SELECT string_agg(username_normalizado, ', ')
                    INTO duplicados
                    FROM (
                        SELECT lower(username) AS username_normalizado
                        FROM usuario
                        GROUP BY lower(username)
                        HAVING count(*) > 1
                    ) AS d;

                    IF duplicados IS NOT NULL THEN
                        RAISE EXCEPTION
                            'No se puede crear el índice único global de username. Usernames duplicados: %',
                            duplicados;
                    END IF;
                END $$;
                """);

            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS ux_usuario_username_por_organizacion;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_usuario_username_global ON usuario (lower(username));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DROP INDEX IF EXISTS ux_usuario_username_global;");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_usuario_username_por_organizacion ON usuario (organizacion_id, lower(username));");
        }
    }
}
