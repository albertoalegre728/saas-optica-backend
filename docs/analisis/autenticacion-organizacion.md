# Autenticación de organización, tienda por defecto y autorización por ámbito

**Proyecto:** Optica
**Fecha:** 2026-10-18
**Alcance:** login JWT de usuarios de organización con selección automática de tienda, separación de ámbitos por `scope` y aislamiento organizacional.

> Documento complementario de `docs/analisis/autenticacion-jwt-actual.md`. Ese informe describe el estado previo al login de organización; este describe la implementación actual.

---

## 1. Endpoints

| Endpoint | Entidad autenticada | Ámbito | Estado |
|---|---|---|---|
| `POST /api/platform/auth/login` | `PlatformUser` | `platform` | Sin cambios |
| `GET /api/platform/auth/me` | `PlatformUser` | `platform` | Política `Platform` |
| `POST /api/auth/login` | `Usuario` | `organizacion` | Selecciona tienda y emite `tienda_id` |
| `POST /api/usuarios/{usuarioId}/tiendas` | `Usuario` | `organizacion` | Asigna tienda |
| `GET /api/usuarios/{usuarioId}/tiendas` | `Usuario` | `organizacion` | Lista tiendas asignadas |
| `DELETE /api/usuarios/{usuarioId}/tiendas/{tiendaId}` | `Usuario` | `organizacion` | Revoca asignación |

**No se implementan todavía** `GET /api/auth/tiendas-disponibles` ni `POST /api/auth/seleccionar-tienda`. El selector y el cambio de tienda quedan para una etapa posterior.

### Request de login

```json
{
  "username": "bv-caja1",
  "password": "contraseña-de-ejemplo"
}
```

### Respuesta de login

```json
{
  "accessToken": "<jwt-firmado>",
  "expiresIn": 3600
}
```

### Sin tiendas activas asignadas

`403 Forbidden` con `application/problem+json`:

```json
{
  "status": 403,
  "title": "Sin tienda asignada",
  "detail": "El usuario no tiene tiendas activas asignadas.",
  "code": "tienda_no_asignada"
}
```

No se emite JWT. Credenciales inválidas, usuario inactivo u organización inactiva siguen devolviendo `401` genérico.

---

## 2. Flujo del login de organización

1. `AuthController.Login` recibe `LoginUsuarioDto`.
2. `OrganizacionAuthenticationService.AutenticarAsync`:
   - valida `username` y `password`;
   - busca el usuario globalmente por username;
   - rechaza usuario inexistente o inactivo;
   - verifica la contraseña con `IPasswordHasher.Verificar`;
   - verifica que la organización exista y esté activa;
   - obtiene la tienda por defecto con `TiendaSeleccionService`;
   - genera el token con `ITokenGenerator.Generar(usuario, tiendaId)`.
3. `JwtTokenGenerator` emite el token con `sub`, `organizacion_id`, `scope` y `tienda_id`.
4. El controlador responde `200` o propaga el `403` de `SinTiendaAsignadaException`.

### Regla determinista de tienda por defecto

Entre las tiendas **asignadas al usuario y activas**:

1. ordenar explícitamente por `tienda_id` ascendente;
2. seleccionar la primera.

La consulta de `usuario_tienda` ordena por `tienda_id` y el servicio vuelve a ordenar por el mismo criterio. No depende del orden físico de PostgreSQL.

Si la única tienda asignada está inactiva, no se selecciona. Si no hay tiendas activas asignadas, se lanza `SinTiendaAsignadaException`.

### Verificación de contraseña

`UsuarioService` almacena las contraseñas con `IPasswordHasher.Hashear`. El login de organización usa `IPasswordHasher.Verificar` (ASP.NET Identity). No se creó un mecanismo nuevo.

---

## 3. Claims de cada token

### Token de plataforma (sin cambios)

| Claim | Valor |
|---|---|
| `sub` | `PlatformUser.Id` |
| `scope` | `platform` |

No incluye `organizacion_id` ni `tienda_id`.

### Token de organización

| Claim | Valor |
|---|---|
| `sub` | `Usuario.Id` |
| `organizacion_id` | `Usuario.OrganizacionId` |
| `tienda_id` | Tienda por defecto (`min(tienda_id)` de las asignadas activas) |
| `scope` | `organizacion` |
| `iss` | Emisor configurado (`Jwt:Issuer`) |
| `aud` | Audiencia configurada (`Jwt:Audience`) |
| `exp` | Expiración (`Jwt:ExpirationMinutes`) |

Los valores se obtienen del usuario y de `usuario_tienda` validados en el backend. El cliente no elige la organización ni la tienda.

---

## 4. Contexto del usuario autenticado

`IUsuarioContext`:

- `int? UsuarioId`
- `int? OrganizacionId`
- `int? TiendaId`
- `string? Scope`

`HttpUsuarioContext` lee `sub`, `organizacion_id`, `tienda_id` y `scope` desde `HttpContext.User`. Si el claim falta o no es entero, devuelve `null`.

Los endpoints de organización **no exigen** `tienda_id`; los tokens antiguos sin ese claim siguen funcionando en ellos. Los futuros endpoints de ámbito tienda deberán rechazar un contexto sin `tienda_id`.

---

## 5. Autorización por ámbito e aislamiento

### Políticas

- `Platform`: exige `scope = platform`.
- `Organizacion`: exige `scope = organizacion` y `organizacion_id` válido.
  - Si la ruta incluye `organizacionId`, exige que coincida con el claim.
  - Si la ruta no incluye `organizacionId` (p. ej. `/api/usuarios/{id}/tiendas`), usa la organización del token.
  - No se debilita el scope ni el aislamiento: sin claim válido no se autoriza.

### Controladores

| Política | Controladores |
|---|---|
| `Platform` | `OrganizacionesController`, `ProveedoresGlobalController`, `ContactosOrganizacionController`, `UsuariosController`, `UsuarioRolesController`, `RolesController`, `PlatformAuthController.Me` |
| `Organizacion` | `ClientesController`, `EmpresaFiscalController`, `ProfesionalesSaludController`, `ProveedoresController`, `TiendasController`, `TrabajadoresController`, `TrabajadorTiendaController`, `UsuarioTiendasController` |
| `[Authorize]` (catálogos globales compartidos) | `FamiliasController`, `TiposUsoController`, `FocalidadesLunaController`, `TecnologiasLunaController`, `MaterialesLunaController`, `IndicesRefraccionController`, `TratamientosLunaController`, `MarcasMonturaController`, `ModelosMonturaController`, `DisenosMonturaController`, `OcupacionesController`, `LaboratoriosController` |

### Aislamiento

- Un token de organización solo opera sobre su `organizacion_id`; una ruta con otra organización devuelve `403`.
- Un token de plataforma no accede a endpoints de organización; `403`.
- Un token de organización no accede a endpoints de plataforma; `403`.
- Los endpoints de login son públicos.
- Los catálogos globales aceptan ambos ámbitos.
- La gestión de usuarios/roles sigue siendo administrativa de plataforma para conservar el bootstrap.

---

## 6. Decisiones de seguridad

- `organizacion_id` proviene de `Usuario.OrganizacionId`; nunca del cliente.
- `tienda_id` proviene de la asignación `usuario_tienda` validada (tienda activa y de la organización).
- Revocar una tienda no invalida retroactivamente un JWT ya emitido; el token sigue vigente hasta expirar. La revocación inmediata queda fuera de alcance.
- Si la tienda se desactiva después del login, el token ya emitido conserva el claim hasta expirar.
- No se exponen hashes ni datos sensibles.
- `[Authorize]` por sí solo no separa ámbitos; se usan políticas explícitas.
- No se añadieron roles ni permisos nuevos.

---

## 7. Base de datos

- Nueva migración `20261018211918_AddUsuarioTienda`.
- Crea `usuario_tienda(id, organizacion_id, usuario_id, tienda_id, fecha_creacion)`.
- FK compuestas:
  - `(usuario_id, organizacion_id) → usuario(id, organizacion_id)`
  - `(tienda_id, organizacion_id) → tienda(id, organizacion_id)`
  - ambas `ON DELETE RESTRICT`.
- Índice único `ux_usuario_tienda_usuario_tienda` sobre `(usuario_id, tienda_id)`.
- Aplicada únicamente en `optica_test`. **No aplicada a `optica`.**

---

## 8. Pruebas

### Aplicación

- `OrganizacionAuthenticationServiceTests`: login válido, selección de tienda, varias tiendas (menor `tienda_id`), tienda inactiva ignorada, sin tiendas → `SinTiendaAsignadaException`, credenciales inválidas, usuario/organización inactivos.
- `TiendaSeleccionServiceTests`: tienda por defecto determinista, inactivas, sin asignaciones, disponibilidad y validación de asignación.
- `UsuarioTiendaServiceTests`: asignación, duplicado, inactivos, aislamiento, listado y revocación.

### Integración

`OrganizacionAuthEndpointsTests`:

- Login emite `tienda_id` correcto.
- Varias tiendas → menor `tienda_id`.
- Sin tiendas activas → `403` con `code = tienda_no_asignada` y sin `accessToken`.
- Tienda inactiva → `403`.
- Token de plataforma sin `organizacion_id` ni `tienda_id`.
- Token de organización sin `tienda_id` sigue accediendo a endpoints de organización.
- Contexto recupera `UsuarioId`, `OrganizacionId`, `TiendaId` y `Scope`.

`UsuarioTiendaEndpointsTests`:

- Alta, listado y revocación.
- Duplicado `409`.
- Usuario/tienda de otra organización `404`.
- FK compuesta y unicidad en PostgreSQL.
- No modifica `TrabajadorTienda`.
- No expone `password_hash`.
- Token de plataforma `403`.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **360** correctas.
- Application: **466** correctas.
- Integration: **382** correctas.

---

## 9. Limitaciones y siguientes pasos

1. **Selector y cambio de tienda:** no implementados. El login selecciona automáticamente. Para el cambio se reutilizará `TiendaSeleccionService` y se añadirán los endpoints de consulta/selección con validación de asignación.
2. **Revocación de tokens:** no es inmediata; respeta la expiración vigente.
3. **Endpoints de ámbito tienda:** deberán exigir `tienda_id` y rechazar contextos incompletos; hoy no existen.
4. **Controladores de negocio:** siguen tomando `organizacionId` de la ruta cuando aplica; la política garantiza la coincidencia con el token.
5. **Usuarios/roles:** administración de plataforma; cambiar a `Organizacion` si el negocio lo requiere.
