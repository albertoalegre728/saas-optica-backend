# Optica.IntegrationTests

Pruebas de integración del flujo de autenticación de plataforma definido en
`docs/specs/platform-authentication.md`:

```text
POST /api/platform/auth/login  ->  JWT  ->  GET /api/platform/auth/me
```

## Requisitos

- **PostgreSQL real y dedicado.** No se usa EF Core InMemory.
- Variable de entorno `OPTICA_TEST_POSTGRES` con una **cadena de conexión completa**, por ejemplo:

```text
Host=localhost;Port=5432;Database=optica_test;Username=optica;Password=...
```

- La base de datos debe ser **dedicada a pruebas** (por ejemplo `optica_test`).
  No apuntar a la base de datos `optica` ni a datos de desarrollo: los tests
  aplican migraciones EF Core y eliminan las filas de `platform_user` antes de sembrar datos.
- Alternativa equivalente: usar Testcontainers/Docker para provisionar un PostgreSQL
  dedicado, siempre que `OPTICA_TEST_POSTGRES` apunte a esa instancia.

## Ejecución

```powershell
$env:OPTICA_TEST_POSTGRES="Host=localhost;Port=5432;Database=optica_test;Username=optica;Password=..."
dotnet test tests/Optica.IntegrationTests/Optica.IntegrationTests.csproj
```

## Condición de omisión (importante)

Si `OPTICA_TEST_POSTGRES` **no está definida**, los tests de integración se reportan como
**omitidos** (columna `Omitido` en la salida de `dotnet test`), con un mensaje explícito que
indica que no había infraestructura PostgreSQL disponible.

Esto **no** significa que el flujo haya sido verificado: significa que no se ejecutó.
`dotnet test` no falla, pero el flujo end-to-end queda sin verificar hasta que se
proporcione una instancia PostgreSQL dedicada.

La omisión es intencional y visible, nunca silenciosa. No se oculta mediante InMemory
ni mediante el marcado de los tests como exitosos.
