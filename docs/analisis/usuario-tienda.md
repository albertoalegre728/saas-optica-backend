# Módulo `UsuarioTienda` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-18
**Entidad:** `UsuarioTienda` / tabla `usuario_tienda`
**Documentos relacionados:** `docs/specs/usuario-tienda.md`, `docs/analisis/autenticacion-organizacion.md`

---

## 1. Propósito

`UsuarioTienda` representa las tiendas **autorizadas** para una cuenta `Usuario`. Es independiente de `TrabajadorTienda`:

- `TrabajadorTienda` modela la asignación laboral de un trabajador a una tienda.
- `UsuarioTienda` modela el acceso de la cuenta a una tienda.
- Asignar acceso a una tienda **no** crea ni modifica `TrabajadorTienda`.

La relación permite:

- asignar tiendas a un usuario;
- listar las tiendas asignadas;
- revocar una asignación;
- determinar la tienda por defecto del login.

---

## 2. Modelo

Tabla `usuario_tienda`:

| Campo | Tipo | Obligatorio |
|---|---|---|
| `id` | `integer` (identity) | Sí |
| `organizacion_id` | `integer` | Sí |
| `usuario_id` | `integer` | Sí |
| `tienda_id` | `integer` | Sí |
| `fecha_creacion` | `timestamptz` | Sí |

Sin `activo`, `es_principal` ni campos de edición. Revocar una asignación la elimina físicamente.

---

## 3. Integridad

- FK compuesta `(usuario_id, organizacion_id) → usuario(id, organizacion_id)`, `ON DELETE RESTRICT`.
- FK compuesta `(tienda_id, organizacion_id) → tienda(id, organizacion_id)`, `ON DELETE RESTRICT`.
- Único `ux_usuario_tienda_usuario_tienda` sobre `(usuario_id, tienda_id)`.
- Las dos FK comparten `organizacion_id`, por lo que PostgreSQL impide asignar un usuario y una tienda de organizaciones distintas, incluso con inserciones directas.
- No se requieren triggers; se reutilizan las claves alternativas existentes `usuario(id, organizacion_id)` y `tienda(id, organizacion_id)`.

Migración: `20261018211918_AddUsuarioTienda`. Aplicada solo en `optica_test`.

---

## 4. Casos de uso

`UsuarioTiendaService`:

- **Asignar:** usuario y tienda existentes en la organización, ambos activos, sin duplicado. Duplicado → `409`.
- **Listar:** valida el usuario y devuelve solo sus asignaciones.
- **Revocar:** busca la asignación acotada a la organización; si no existe → `404`; elimina solo la relación.

La organización se obtiene de `IUsuarioContext.OrganizacionId` (política `Organizacion`), no de un valor libre del cliente.

---

## 5. Endpoints

| Método | Ruta | Resultado |
|---|---|---|
| `POST` | `/api/usuarios/{usuarioId}/tiendas` | `201` con la asignación |
| `GET` | `/api/usuarios/{usuarioId}/tiendas` | Lista de asignaciones |
| `DELETE` | `/api/usuarios/{usuarioId}/tiendas/{tiendaId}` | `204` |

Protegidos con `[Authorize(Policy = "Organizacion")]`. El token de plataforma devuelve `403`.

---

## 6. Relación con el login

`POST /api/auth/login` usa las asignaciones activas del usuario para seleccionar la tienda por defecto:

- ordena por `tienda_id` ascendente;
- selecciona la primera tienda activa;
- emite `tienda_id` en el JWT;
- si no hay ninguna, devuelve `403` con `code = tienda_no_asignada`.

El detalle está en `docs/analisis/autenticacion-organizacion.md`.

---

## 7. Pruebas

- Dominio: `UsuarioTiendaTests`.
- Aplicación: `UsuarioTiendaServiceTests`, `TiendaSeleccionServiceTests`.
- Integración: `UsuarioTiendaEndpointsTests`, `OrganizacionAuthEndpointsTests`.
- Se verifica la FK compuesta, la unicidad, el aislamiento, la no modificación de `TrabajadorTienda` y la ausencia de `password_hash` en respuestas.
