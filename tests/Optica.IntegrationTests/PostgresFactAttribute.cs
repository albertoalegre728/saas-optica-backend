using Xunit;

namespace Optica.IntegrationTests;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string EnvVar = "OPTICA_TEST_POSTGRES";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(EnvVar)))
        {
            Skip = "OMITIDO (infraestructura ausente): los tests de integración requieren una instancia " +
                   "PostgreSQL real y dedicada. Defina la variable de entorno OPTICA_TEST_POSTGRES con una " +
                   "cadena de conexión completa (p. ej. Host=localhost;Port=5432;Database=optica_test;" +
                   "Username=...;Password=...). No se usa EF Core InMemory. Ver README.md del proyecto.";
        }
    }
}
