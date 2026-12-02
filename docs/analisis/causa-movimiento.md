# Módulo `CausaMovimiento` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-23
**Entidad:** `CausaMovimiento` / tabla `causa_movimiento`
**Documento base:** `docs/specs/causa-movimiento.md`

---

## 1. Decisiones resueltas

| Punto pendiente | Decisión |
|---|---|
| Longitud máxima de `descripcion` | Sin límite específico. Se usa `text`; no se inventó un máximo. |
| Caracteres permitidos | Se aceptan todos; no se añadieron restricciones adicionales. |
| Normalización | `Trim` + `ToUpperInvariant`; se conservan espacios internos. |
| Listado sin filtro | Devuelve todas; `?activo=true\|false` filtra. Convención de catálogos. |
| Autorización de escritura | `[Authorize(Policy = "Platform")]` en crear/editar/desactivar/reactivar. |
| Autorización de lectura | `[Authorize]`, igual que los catálogos globales compartidos. |
| Tipos y nulabilidad | `int` id, `text` descripción, `bool` activo; todos `NOT NULL`. |
| Campos adicionales | No se agregaron `fecha_creacion`, `organizacion_id`, `tienda_id`, `tipo_movimiento` ni `visible`, conforme al SPEC. |

La política `Platform` es la existente para administración de plataforma; no se crearon roles, claims ni políticas nuevas. Se eligió restringir la escritura porque el SPEC indica que el alcance global no implica permiso para todos los usuarios. La lectura queda disponible para usuarios autenticados de organización.

---

## 2. Modelo

Tabla `causa_movimiento`:

| Columna | Tipo | Nullable |
|---|---|---:|
| `id` | `integer` identity | No |
| `descripcion` | `text` | No |
| `activo` | `boolean` | No |

- Sin `fecha_creacion`, a diferencia de otros catálogos, porque el SPEC define únicamente tres campos.
- Sin claves foráneas a organización o tienda.
- Único global `ux_causa_movimiento_descripcion` sobre `descripcion`.
- La descripción se almacena normalizada en mayúsculas.

---

## 3. Endpoints

Base: `/api/causas-movimiento`

| Método | Ruta | Autorización | Resultado |
|---|---|---|---|
| `POST` | `/` | `Platform` | `201` |
| `GET` | `/` | `[Authorize]` | Lista; `?activo=true\|false` |
| `GET` | `/{id}` | `[Authorize]` | `200`/`404` |
| `PUT` | `/{id}` | `Platform` | `200` |
| `PATCH` | `/{id}/desactivar` | `Platform` | `204` |
| `PATCH` | `/{id}/reactivar` | `Platform` | `204` |

Los DTOs solo contienen `descripcion`; no aceptan `id` ni `activo`.

---

## 4. Unicidad y estado

- La aplicación normaliza y comprueba duplicados antes de guardar.
- PostgreSQL protege la unicidad global con el índice único.
- Los registros inactivos siguen participando en la unicidad.
- `23505` se traduce a `409 Conflict`.
- Desactivar no elimina el registro; reactivar lo vuelve a habilitar.
- No hay endpoint de eliminación física.

---

## 5. Migración

`20261023235434_AddCausaMovimiento`:

- crea `causa_movimiento` con los tres campos;
- crea el índice único `ux_causa_movimiento_descripcion`.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene la tabla.

---

## 6. Pruebas

### Dominio

- Creación válida y normalización.
- Descripción vacía/nula/solo espacios.
- Edición conservando el estado.
- Desactivación y reactivación.

### Aplicación

- Creación, normalización y duplicados.
- Duplicado de causa inactiva.
- Actualización conservando el mismo valor y conflicto con otra causa.
- Consulta por ID, inexistente y listados filtrados.
- Desactivación/reactivación idempotentes.
- Traducción de conflicto de persistencia.

### Integración

- Persistencia real y normalización en PostgreSQL.
- `409` por duplicado normalizado, incluido el de una causa inactiva.
- Restricción única global verificada directamente en PostgreSQL.
- Listado, filtro, obtención, edición, desactivación y reactivación.
- Token de organización puede leer pero no escribir (`403`).
- Sin token (`401`).

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **408** correctas.
- Application: **520** correctas.
- Integration: **422** correctas.

---

## 7. Pendientes

- La relación `CausaMovimiento 1 — N Movimiento` y su FK se implementarán en el módulo de movimientos, con borrado restrictivo.
- La validación de causa activa al registrar movimientos corresponde a ese módulo.
- No se implementan movimientos, stock, entradas, salidas, transferencias ni ajustes.
- No se guarda una copia histórica de la descripción en los movimientos; se resolverá en su SPEC si se requiere.
