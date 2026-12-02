# Análisis técnico — Autenticación JWT actual y propuesta de claim `organizacion_id`

**Proyecto:** Optica
**Endpoint analizado:** `POST /api/platform/auth/login`
**Fecha:** 2026-10-17
**Alcance:** análisis de solo lectura. No se modificó código fuente, configuración ni base de datos.

> **Nota metodológica.** Este informe distingue entre **hechos comprobados** (verificados en el código), **recomendaciones** y **datos pendientes de confirmar**. Las rutas de archivo son relativas a la raíz del repositorio.
>
> **Implementación posterior:** el login de organización y el claim `organizacion_id` ya fueron implementados. Ver `docs/analisis/autenticacion-organizacion.md`.

---

## 1. Resumen ejecutivo

### Cómo funciona actualmente el login

`POST /api/platform/auth/login` recibe `username` y `password`. El controlador delega en `PlatformAuthenticationService.AutenticarAsync`, que busca un **`PlatformUser`** por username (comparación case-insensitive), verifica que esté activo y valida la contraseña con `IPasswordHasher.Verificar`. Si todo es correcto, genera un JWT; si no, devuelve `401` con un mensaje genérico (`"Credenciales inválidas."`).

### Cómo se genera y devuelve el token

El token lo construye `JwtTokenGenerator` (implementación de `ITokenGenerator`) con firma **HMAC-SHA256**, emisor y audiencia tomados de la sección de configuración `Jwt`, expiración configurable (valor por defecto 60 minutos) y los claims:

- `sub` = `PlatformUser.Id`
- `scope` = `"platform"`

La respuesta es `LoginResponseDto { accessToken, expiresIn }` (según los nombres de propiedades del record).

### Qué falta para identificar la organización desde el token

**El login actual no autentica a `Usuario` ni conoce ninguna organización.** Autentica a `PlatformUser`, una entidad global de plataforma que **no tiene FK ni columna de organización**. La entidad `Usuario` sí tiene `OrganizacionId` obligatorio, pero:

- no participa del login,
- no tiene endpoint de login propio (solo CRUD bajo `/api/organizaciones/{organizacionId}/usuarios`),
- no existe un método de repositorio para **obtenerla** por username (solo existe una comprobación booleana global de disponibilidad, `ExisteUsernameAsync`, actualizada posteriormente).

Por tanto, el cambio solicitado **no es solo "añadir un claim"**: primero hay que decidir **qué identidad inicia sesión** (plataforma vs. usuario de organización). La ambigüedad de username entre organizaciones quedó resuelta con la migración `GlobalUsernameUniqueness` (username único global); el detalle está en la sección 7.

> **Actualización posterior:** la regla de unicidad de `Usuario.Username` cambió a global (`ux_usuario_username_global`, `lower(username)`). El email sigue siendo único por organización. Las secciones 6 y 7 reflejan este estado.

---

## 2. Flujo de autenticación

### Paso a paso (hechos comprobados)

1. **Recepción HTTP**
   - Archivo: `src/Optica.Api/Controllers/PlatformAuthController.cs`
   - Método: `Login(LoginPlatformUserDto solicitud, CancellationToken ct)` con `[HttpPost("login")]` bajo `[Route("api/platform/auth")]`.
   - El body se enlaza al record `LoginPlatformUserDto(string Username, string Password)` (`src/Optica.Application/PlatformAuthentication/DTOs/LoginPlatformUserDto.cs`).

2. **Caso de uso de autenticación**
   - Archivo: `src/Optica.Application/PlatformAuthentication/PlatformAuthenticationService.cs`
   - Método: `AutenticarAsync(LoginPlatformUserDto, CancellationToken)`.
   - Valida que `Username` y `Password` no estén vacíos; si lo están, devuelve `null`.
   - Recibe `IPlatformUserRepository`, `IPasswordHasher` e `ITokenGenerator` por inyección de dependencias.

3. **Búsqueda del usuario**
   - Interfaz: `src/Optica.Application/PlatformUsers/IPlatformUserRepository.cs`
   - Implementación: `src/Optica.Infrastructure/Repositories/PlatformUserRepository.cs`
   - Método: `ObtenerPorUsernameAsync(string username, CancellationToken)`.
   - Normaliza el username con `ToLowerInvariant()` y consulta `PlatformUsers` con `u.Username.ToLower() == normalizado`.
   - Devuelve el primer `PlatformUser` o `null`.

4. **Verificación de estado y contraseña**
   - `PlatformAuthenticationService` comprueba `usuario.Activo`; si es `false`, devuelve `null`.
   - Llama a `IPasswordHasher.Verificar(password, usuario.PasswordHash)`.
   - Implementación: `src/Optica.Infrastructure/Security/PasswordHasher.cs`, que usa `Microsoft.AspNetCore.Identity.PasswordHasher<object>`.
   - Cualquier fallo devuelve `null`, sin distinguir si el usuario existe.

5. **Generación del token**
   - `PlatformAuthenticationService` llama a `ITokenGenerator.Generar(usuario)`.
   - Interfaz: `src/Optica.Application/PlatformAuthentication/ITokenGenerator.cs`.
   - Implementación: `src/Optica.Infrastructure/Authentication/JwtTokenGenerator.cs`.
   - Devuelve `TokenAcceso(string AccessToken, int ExpiraEnSegundos)`.

6. **Respuesta HTTP**
   - Si el token es `null`, el controlador devuelve `401 Unauthorized` con `LoginErrorDto("Credenciales inválidas.")`.
   - Si existe, devuelve `200 OK` con `LoginResponseDto(token.AccessToken, token.ExpiraEnSegundos)`.

### Autenticación de requests posteriores

- Configuración: `src/Optica.Infrastructure/Authentication/AuthenticationExtensions.cs`.
- Se registra el esquema `JwtBearer` con `MapInboundClaims = false`.
- `Program.cs` ejecuta `app.UseAuthentication()` y `app.UseAuthorization()` antes de `MapControllers()`.
- Los endpoints protegidos usan únicamente `[Authorize]`; no hay políticas ni roles configurados (`services.AddAuthorization()` sin policies).

---

## 3. Archivos y responsabilidades

| Archivo | Responsabilidad |
|---|---|
| `src/Optica.Api/Controllers/PlatformAuthController.cs` | Expone `POST /api/platform/auth/login` y `GET /api/platform/auth/me`. El login delega en `PlatformAuthenticationService`. `Me` lee `sub` del `ClaimsPrincipal`. |
| `src/Optica.Application/PlatformAuthentication/PlatformAuthenticationService.cs` | Caso de uso de login: validación básica, búsqueda del `PlatformUser`, verificación de estado y contraseña, y solicitud del token. |
| `src/Optica.Application/PlatformAuthentication/ITokenGenerator.cs` | Contrato `TokenAcceso Generar(PlatformUser usuario)`. |
| `src/Optica.Application/PlatformAuthentication/TokenAcceso.cs` | Record `TokenAcceso(string AccessToken, int ExpiraEnSegundos)`. |
| `src/Optica.Application/PlatformAuthentication/DTOs/LoginPlatformUserDto.cs` | Entrada del login: `Username`, `Password`. |
| `src/Optica.Application/PlatformAuthentication/DTOs/LoginResponseDto.cs` | Salida del login: `AccessToken`, `ExpiresIn`. |
| `src/Optica.Application/PlatformAuthentication/DTOs/LoginErrorDto.cs` | Error genérico del login: `Message`. |
| `src/Optica.Application/PlatformUsers/IPlatformUserRepository.cs` | Contrato de persistencia de `PlatformUser`, incluido `ObtenerPorUsernameAsync`. |
| `src/Optica.Infrastructure/Repositories/PlatformUserRepository.cs` | Implementación EF Core de la búsqueda por username y CRUD de `PlatformUser`. |
| `src/Optica.Domain/Entities/PlatformUser.cs` | Entidad global de plataforma: `Id`, `Username`, `Email`, `PasswordHash`, `Nombre`, `Activo`, `FechaCreacion`. **No tiene organización.** |
| `src/Optica.Infrastructure/Persistence/Configurations/PlatformUserConfiguration.cs` | Mapeo de `PlatformUser` a `platform_user`; no declara FK a organización. |
| `src/Optica.Domain/Entities/Usuario.cs` | Entidad de usuario de organización: incluye `OrganizacionId` obligatorio. **No se usa en el login.** |
| `src/Optica.Application/Usuarios/IUsuarioRepository.cs` | Contrato de persistencia de `Usuario`. La mayoría de sus métodos reciben `organizacionId`; `ExisteUsernameAsync` ya comprueba el username globalmente. No incluye una búsqueda global que devuelva el `Usuario`. |
| `src/Optica.Infrastructure/Repositories/UsuarioRepository.cs` | Implementación EF Core de `Usuario`, siempre acotada por `OrganizacionId`. |
| `src/Optica.Domain/Entities/Organizacion.cs` | Entidad `Organizacion`: `Id`, `Ruc`, `RazonSocial`, `Direccion`, `Telefono`, `Celular`, `Activo`, `FechaCreacion`. |
| `src/Optica.Infrastructure/Persistence/Configurations/UsuarioConfiguration.cs` | Mapeo de `Usuario` a `usuario`, incluida la FK `organizacion_id` y el índice. |
| `src/Optica.Infrastructure/Authentication/JwtTokenGenerator.cs` | Construye y firma el JWT. |
| `src/Optica.Infrastructure/Authentication/JwtOptions.cs` | Opciones `Jwt`: `Issuer`, `Audience`, `SecretKey`, `ExpirationMinutes` (por defecto 60). |
| `src/Optica.Infrastructure/Authentication/AuthenticationExtensions.cs` | Configura JwtBearer, validación del token, autorización y registro de `ITokenGenerator`. |
| `src/Optica.Infrastructure/Security/PasswordHasher.cs` | Hash y verificación de contraseñas con `PasswordHasher<object>`. |
| `src/Optica.Infrastructure/DependencyInjection.cs` | Registra repositorios, `AppDbContext` e `IPasswordHasher`. |
| `src/Optica.Api/Program.cs` | Registra controladores, infraestructura, autenticación y servicios de aplicación; monta el pipeline. |
| `src/Optica.Api/appsettings.json` | Configura `Jwt:Issuer`, `Jwt:Audience` y `Jwt:ExpirationMinutes`. **No contiene `SecretKey` en el repositorio.** |
| `src/Optica.Api/Middleware/ManejadorErroresMiddleware.cs` | Traduce excepciones de negocio a 400/404/409/500. No interviene en el flujo de login (el login devuelve `null`/`401` directamente). |
| `src/Optica.Api/Controllers/UsuariosController.cs` | CRUD de usuarios de organización bajo `/api/organizaciones/{organizacionId:int}/usuarios`. La organización sale de la ruta, no del token. |
| `src/Optica.Infrastructure/Persistence/Migrations/20261003161240_AddUsuario.cs` | Crea `usuario`, su FK a `organizacion` y los índices únicos iniciales. La migración `20261017155624_GlobalUsernameUniqueness` reemplaza el índice de username por uno global. |
| `tests/Optica.Application.Tests/PlatformAuthenticationServiceTests.cs` | Pruebas unitarias del caso de uso de login con repositorio/hasher/generador falsos. |
| `tests/Optica.IntegrationTests/PlatformAuthEndpointsTests.cs` | Pruebas HTTP del login y de `/me` contra PostgreSQL de pruebas. |
| `tests/Optica.IntegrationTests/PostgresApiFixture.cs` | Siembra `PlatformUser` activo e inactivo y configura `Jwt:*` por variables de entorno para las pruebas. |

---

## 4. Generación del JWT

### Construcción (hecho comprobado)

En `JwtTokenGenerator.Generar(PlatformUser usuario)`:

1. Se obtiene la clave simétrica desde `JwtOptions.SecretKey`, validando que no esté vacía y que tenga al menos 32 bytes.
2. Se crean credenciales `SigningCredentials` con `SecurityAlgorithms.HmacSha256`.
3. Se calcula `ahora = DateTime.UtcNow` y `expira = ahora.AddMinutes(_options.ExpirationMinutes)`.
4. Se crean exactamente dos claims:

| Claim | Valor | Origen |
|---|---|---|
| `sub` (`JwtRegisteredClaimNames.Sub`) | `usuario.Id.ToString()` | `PlatformUser.Id` |
| `scope` | `"platform"` (constante `PlatformScope`) | Constante del generador |

5. Se instancia `JwtSecurityToken` con `issuer`, `audience`, `claims`, `notBefore`, `expires` y `signingCredentials`.
6. Se serializa con `JwtSecurityTokenHandler().WriteToken(token)`.
7. Se devuelve `TokenAcceso(accessToken, _options.ExpirationMinutes * 60)`.

### Firma y expiración

- Algoritmo: **HMAC-SHA256** (`HmacSha256`).
- Clave: `Jwt:SecretKey` (debe tener al menos 32 bytes; si falta, se lanza `InvalidOperationException`).
- Expiración: `Jwt:ExpirationMinutes`; valor por defecto en código `60`. `appsettings.json` también declara `60`.
- `notBefore`: instante UTC de generación.
- `expiresIn` devuelto: `ExpirationMinutes * 60` segundos.

### Emisor y audiencia

- Emisor: `Jwt:Issuer`. En `appsettings.json`: `"optica-platform"`.
- Audiencia: `Jwt:Audience`. En `appsettings.json`: `"optica-platform"`.
- Ambos se validan en `AuthenticationExtensions` (`ValidateIssuer = true`, `ValidateAudience = true`).

### Validación del token entrante

`AuthenticationExtensions.AddPlatformAuthentication` configura `JwtBearer` con:

- `MapInboundClaims = false` (los claims conservan sus nombres originales, p. ej. `sub`, `scope`).
- `ValidateIssuer = true`, `ValidIssuer = options.Issuer`.
- `ValidateAudience = true`, `ValidAudience = options.Audience`.
- `ValidateIssuerSigningKey = true`, con clave simétrica derivada de `Jwt:SecretKey`.
- `ValidateLifetime = true`.
- `ClockSkew = TimeSpan.Zero`.

> No se incluyen claves, contraseñas ni valores sensibles en este informe. `appsettings.json` no contiene `SecretKey`; en ejecución se espera por User Secrets o variables de entorno.

---

## 5. Identificación del usuario autenticado

### En el token

- El identificador de usuario es el claim **`sub`** y contiene `PlatformUser.Id`.
- El claim **`scope`** indica `"platform"`.

### En un endpoint protegido

- `PlatformAuthController.Me` (`GET /api/platform/auth/me`, `[Authorize]`) hace:

  ```csharp
  var identificador = User.FindFirst("sub")?.Value;
  if (!int.TryParse(identificador, out var id)) return Unauthorized();
  var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);
  ```

- Es decir, se recupera el id desde `ClaimsPrincipal` (`HttpContext.User`) y luego se consulta `PlatformUserService.ObtenerPorIdAsync`.
- Debido a `MapInboundClaims = false`, el claim se lee como `"sub"` (no como la URI larga de Microsoft).
- **No existe** un servicio de contexto de usuario (`IHttpContextAccessor`, `ICurrentUser`, `UsuarioActual`, etc.) en el código revisado.
- La mayoría de los endpoints de negocio **no** derivan la organización del token: la reciben por ruta, por ejemplo `UsuariosController` con `[Route("api/organizaciones/{organizacionId:int}/usuarios")]`. Es decir, hoy no hay validación de que la organización de la ruta coincida con la del usuario autenticado.

---

## 6. Relación Usuario–Organización

### Hechos comprobados

- **Sí existe una FK de `Usuario` hacia `Organizacion`.**
- Propiedad de dominio: `Usuario.OrganizacionId` (`int`, `private set`).
- Columna en base de datos: `organizacion_id` (`integer`, `NOT NULL`).
- Configuración EF: `src/Optica.Infrastructure/Persistence/Configurations/UsuarioConfiguration.cs`.
- Migración: `src/Optica.Infrastructure/Persistence/Migrations/20261003161240_AddUsuario.cs`:
  - FK `FK_usuario_organizacion_organizacion_id` → `organizacion.id`.
  - `onDelete: ReferentialAction.Restrict`.
  - Índice `ix_usuario_organizacion_id`.
  - Índices únicos (estado actual, tras `GlobalUsernameUniqueness`):
    - `ux_usuario_username_global` sobre `lower(username)` (global, ya no por organización).
    - `ux_usuario_email_por_organizacion` sobre `(organizacion_id, lower(email))` (se mantiene por organización).
- `Usuario` **no** tiene propiedad de navegación a `Organizacion`; la relación se configura con `HasOne<Organizacion>().WithMany()`.
- La regla de dominio `Usuario.Crear(...)` rechaza `organizacionId <= 0` con `ReglaDeDominioException("La organización del usuario es obligatoria.")`.
- La columna es `NOT NULL`: **el modelo no permite un `Usuario` sin organización**.

### Cómo se obtendría `organizacion_id` al autenticar (estado actual)

- Con la entidad `Usuario`, sería directamente `usuario.OrganizacionId`.
- **Pero el login actual nunca carga un `Usuario`**: carga un `PlatformUser`, que no tiene organización.
- `IUsuarioRepository` no ofrece `ObtenerPorUsernameAsync` (solo `ExisteUsernameAsync`, que ahora es global). Para autenticar por username habría que añadir una consulta global que devuelva el `Usuario`. Con la unicidad global del username, esa consulta ya no es ambigua.

### Qué ocurre si el usuario no tiene organización

- A nivel de `Usuario`: no es posible por `NOT NULL` y por la validación de dominio.
- A nivel de `PlatformUser`: la entidad **no tiene** organización; no existe columna ni relación.
- **Pendiente de confirmar:** si el negocio necesita un usuario sin organización, el modelo actual no lo soporta para `Usuario`; habría que definir explícitamente esa regla.

### Restricciones relevantes

- FK restrictiva: no se puede borrar una organización referenciada por usuarios.
- Unicidad de username **global** (`lower(username)`); unicidad de email **por organización**.
- `UsuarioRol` también incluye `OrganizacionId`, lo que refuerza el modelo multi-organización por usuario.

---

## 7. Propuesta de cambio

> Esta sección es **recomendación**, no implementación. No se modificó código.

### 7.1. Decisión previa imprescindible: qué identidad inicia sesión

El login actual autentica `PlatformUser`. Existen dos caminos y **no son equivalentes**:

**Opción A — Mantener `PlatformUser` como login de plataforma**

- `PlatformUser` no tiene organización, por lo que **no se puede emitir un `organizacion_id` real** sin antes añadir una relación (nueva columna/FK y migración) que el SPEC no contempla.
- Recomendación: no forzar el claim en este login; usarlo solo para operaciones de plataforma.

**Opción B — Autenticar `Usuario` (usuario de organización)**

- Es la única vía coherente para que el token lleve `organizacion_id` proveniente del usuario.
- Requiere un **login de organización** (nuevo endpoint o evolución del actual). Con la unicidad global del username (`ux_usuario_username_global`), el login por `username` + `password` ya no es ambiguo entre organizaciones, por lo que no es imprescindible añadir un identificador de organización en la petición.
- La organización se obtiene de `Usuario.OrganizacionId` una vez autenticado el usuario.

**Recomendación:** decidir primero entre A y B. Si el objetivo es "endpoints protegidos que identifiquen usuario y organización", la Opción B es la que satisface el requisito, pero exige definir el discriminante de organización en el login.

### 7.2. Cambios imprescindibles (asumiendo Opción B)

1. **Consulta global de `Usuario` por credenciales**
   - Añadir a `IUsuarioRepository` un método de búsqueda global por username (la unicidad global ya lo hace determinista), o un repositorio específico de autenticación.
   - No reutilizar los métodos actuales, que exigen `organizacionId` de antemano.

2. **Caso de uso de login de organización**
   - Validar credenciales con `IPasswordHasher.Verificar`.
   - Exigir `usuario.Activo`.
   - Resolver de forma determinista la organización (ver 7.1).

3. **Emisión del claim**
   - Añadir el claim `organizacion_id` con `usuario.OrganizacionId.ToString()`.
   - Mantener el claim `sub` con el id del usuario.
   - Definir el valor de `scope` para distinguir tokens de plataforma (`"platform"`) de tokens de organización (p. ej. `"organizacion"` o `"tenant"`); el valor exacto **pendiente de confirmar**.

4. **Contrato del generador de tokens**
   - `ITokenGenerator.Generar(PlatformUser)` está tipado a `PlatformUser`. Habría que:
     - añadir una sobrecarga/método para `Usuario`, o
     - generalizar el contrato para recibir los datos del token (id, scope, organización).
   - Evitar duplicar la lógica de firma/expiración: extraer un método interno común.

5. **Validación del claim en endpoints**
   - Si se requiere organización, leer `organizacion_id` del `ClaimsPrincipal` y rechazar (401/403) si falta o no es válido.
   - No confiar en un `organizacion_id` enviado por el frontend.

6. **Servicio de contexto (opcional pero recomendado)**
   - Implementar un `ICurrentUser`/`IUserContext` que envuelva `HttpContext.User` y exponga `UsuarioId` y `OrganizacionId`, para no repetir `User.FindFirst(...)` en cada controlador.
   - No existe hoy; encaja con la arquitectura actual porque `Program.cs` ya monta `UseAuthentication`/`UseAuthorization`.

### 7.3. Mejoras opcionales

- Validar que la organización esté activa al emitir el token (hoy `Organizacion.Activo` existe, pero el login no la consulta).
- Añadir pruebas de contrato del token (claims esperados) para evitar regresiones.
- Estandarizar nombres de claims (`sub`, `organizacion_id`, `scope`) en constantes compartidas.
- Documentar la limitación actual de autorización: solo `[Authorize]`, sin roles/políticas.

### 7.4. Usuarios sin organización

- Con `Usuario`, no aplica: `organizacion_id` es `NOT NULL` y el dominio lo exige.
- Con `PlatformUser`, no existe organización. **No se debe inventar** un valor (p. ej. `0` o `null`) para simular una organización. Si se necesita un token de plataforma sin organización, debe modelarse explícitamente (scope distinto o claim ausente).

### 7.5. Compatibilidad con tokens ya emitidos

- Los tokens actuales **no contienen** `organizacion_id`. Tras el cambio:
  - Siguen siendo válidos criptográficamente hasta su expiración.
  - Los endpoints que exijan organización deben tratar la ausencia del claim como no autorizado (401/403) o forzar re-login.
  - Alternativa: mantener vigente el login de plataforma para tokens sin organización y usar el nuevo login para tokens con organización.
- No se recomienda cambiar retroactivamente la validación de firma/emisión de forma que invalide tokens vigentes sin una ventana de transición.

---

## 8. Impacto y riesgos

### Componentes afectados

- `PlatformAuthController` y su contrato de login (si cambia el flujo o el DTO).
- `PlatformAuthenticationService` / `ITokenGenerator` / `JwtTokenGenerator`.
- `UsuarioRepository` e `IUsuarioRepository` (nueva consulta global).
- Todos los controladores `[Authorize]` que hoy reciben `organizacionId` por ruta; podrían migrar a leerlo del token.
- Pruebas de login y de endpoints protegidos.
- Posibles clientes que ya consumen el login actual y esperan el scope `"platform"`.

### Riesgos

1. **Ambigüedad de credenciales:** mitigada para `Usuario` por la unicidad global del username. El riesgo restante es mezclar tokens de plataforma (`PlatformUser`, sin organización) con tokens de organización.
2. **Mezcla de ámbitos:** tokens de plataforma y de organización compartiendo el mismo esquema y endpoint; sin un `scope` claro, un token de plataforma podría usarse donde se espera un usuario de organización.
3. **Fuga entre organizaciones (tenant isolation):** hoy la organización viene de la ruta y no se contrasta con el usuario. Añadir el claim sin enforcement no corrige el problema; aplicarlo mal podría romper endpoints existentes.
4. **Tokens antiguos:** endpoints que exijan el nuevo claim rechazarán tokens previos; hay que definir la transición.
5. **Cambios de contrato:** modificar `ITokenGenerator` afecta a implementaciones y fakes de pruebas.
6. **Datos sensibles:** el JWT es legible; no debe incluir secretos, hashes ni datos personales innecesarios. `organizacion_id` es aceptable.

---

## 9. Plan de pruebas propuesto

### Dominio / aplicación

1. Login correcto con credenciales válidas → token no vacío y expiración positiva.
2. Credenciales inválidas (username inexistente, password incorrecta, usuario inactivo) → `null`/401 genérico, sin revelar existencia.
3. Usuario con organización → claim `organizacion_id` con el valor de `Usuario.OrganizacionId`.
4. Usuario sin organización → **no aplica** con `Usuario` (modelo `NOT NULL`); si se adopta `PlatformUser`, verificar que no se emite el claim.
5. Username repetido en dos organizaciones → el login debe resolver de forma determinista la organización (o rechazar por ambigüedad).
6. Organización inactiva (si se decide validarla) → rechazo con error de negocio coherente.

### Token

7. Presencia y valor correcto de `sub` y `organizacion_id`.
8. `scope` correcto según el tipo de login.
9. Firma, emisor, audiencia y expiración válidos.
10. Token sin `organizacion_id` (emitido antes del cambio) → comportamiento definido (401/403 o permitido según política).

### Integración HTTP

11. `POST /api/platform/auth/login` con credenciales válidas → 200 y JWT.
12. Credenciales inválidas → 401 con mensaje genérico.
13. `GET` de un endpoint protegido con el token nuevo → identifica usuario y organización.
14. Endpoint protegido con token antiguo → comportamiento definido y probado.
15. Token expirado / firma inválida / sin token → 401.
16. Aislamiento: un token de organización A no debe poder operar sobre datos de la organización B (si se implementa el enforcement).

### Regresión

17. Mantener verdes las pruebas actuales de `PlatformAuthEndpointsTests` y `PlatformAuthenticationServiceTests`.
18. Verificar que los endpoints que hoy toman `organizacionId` por ruta no cambian de contrato sin una decisión explícita.

---

## 10. Conclusiones

### Estado actual (hechos)

- El login `POST /api/platform/auth/login` autentica **`PlatformUser`**, no `Usuario`.
- El JWT contiene solo `sub` (id de `PlatformUser`) y `scope = "platform"`.
- `PlatformUser` **no tiene organización**.
- `Usuario` **sí tiene** `OrganizacionId` obligatorio, con FK restrictiva; username único global y email único por organización. **No participa del login** y no tiene endpoint de autenticación.
- Los endpoints protegidos se identifican con `[Authorize]` y, en los módulos de negocio, reciben `organizacionId` por ruta; no se deriva del token.

### Recomendación de siguiente paso

1. **Decisión de producto primero:** definir si el login con organización será un login de `Usuario` (Opción B) o si se mantiene `PlatformUser` para plataforma (Opción A). Sin esta decisión, añadir `organizacion_id` al token actual no es posible de forma correcta.
2. Si se elige la Opción B:
   - añadir la consulta global de `Usuario` por username (la unicidad global ya garantiza que sea determinista),
   - extender `ITokenGenerator` para emitir `sub` + `organizacion_id` + `scope`,
   - añadir un servicio de contexto de usuario,
   - aplicar y probar la validación del claim en los endpoints que lo requieran.
3. Definir explícitamente la política para tokens antiguos y para usuarios/organizaciones inactivas.

**Pendiente de confirmar:** el nombre y valor definitivo del claim (`organizacion_id` es la propuesta), el valor de `scope` para usuarios de organización, y el mecanismo de desambiguación de organización en el login.

---

## Anexo — Evidencia consultada

- `src/Optica.Api/Controllers/PlatformAuthController.cs`
- `src/Optica.Api/Program.cs`
- `src/Optica.Api/appsettings.json`
- `src/Optica.Application/PlatformAuthentication/*`
- `src/Optica.Application/PlatformUsers/*`
- `src/Optica.Application/Usuarios/IUsuarioRepository.cs`
- `src/Optica.Domain/Entities/PlatformUser.cs`
- `src/Optica.Domain/Entities/Usuario.cs`
- `src/Optica.Domain/Entities/Organizacion.cs`
- `src/Optica.Infrastructure/Authentication/*`
- `src/Optica.Infrastructure/Security/PasswordHasher.cs`
- `src/Optica.Infrastructure/Repositories/PlatformUserRepository.cs`
- `src/Optica.Infrastructure/Repositories/UsuarioRepository.cs`
- `src/Optica.Infrastructure/Persistence/Configurations/PlatformUserConfiguration.cs`
- `src/Optica.Infrastructure/Persistence/Configurations/UsuarioConfiguration.cs`
- `src/Optica.Infrastructure/Persistence/Migrations/20261003161240_AddUsuario.cs`
- `src/Optica.Api/Controllers/UsuariosController.cs`
- `tests/Optica.Application.Tests/PlatformAuthenticationServiceTests.cs`
- `tests/Optica.IntegrationTests/PlatformAuthEndpointsTests.cs`
- `tests/Optica.IntegrationTests/PostgresApiFixture.cs`
