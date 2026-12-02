# Módulo `UbicacionInventario` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-23
**Entidad:** `UbicacionInventario` / tabla `ubicacion_inventario`
**Documento base:** `docs/specs/ubicacion-inventario.md`

---

## 1. Decisiones resueltas

El SPEC dejaba puntos abiertos. Se resolvieron así, siguiendo las convenciones del proyecto:

| Punto pendiente | Decisión |
|---|---|
| Longitud máxima del nombre | Sin límite específico. Se usa `text`; solo se exige no vacío tras `Trim`. No se inventó un máximo. |
| Caracteres permitidos | Se aceptan todos. No se añadieron reglas sobre caracteres especiales ni espacios internos. |
| Listado de inactivas | Sin filtro → todas; `?activo=true` o `?activo=false` filtra. Convención de los catálogos existentes. |
| Desactivación con stock | Fuera de alcance: no existe tabla de stock en esta iteración. Desactivar no bloquea ni modifica existencias. |
| Ruta y fuente de `tiendaId` | `tiendaId` viene de la ruta `/api/tiendas/{tiendaId}/ubicaciones-inventario`; organización y usuario desde `IUsuarioContext`. |
| Formato de errores | Middleware existente: `400`, `401`, `403`, `404`, `409`. |
| Tipos y nulabilidad | `int` IDs, `text` nombre, `bool` activo, `timestamptz` fecha; todos `NOT NULL` salvo que se indique. |

---

## 2. Modelo

Tabla `ubicacion_inventario`:

| Columna | Tipo | Nullable |
|---|---|---:|
| `id` | `integer` identity | No |
| `nombre` | `text` | No |
| `tienda_id` | `integer` | No |
| `activo` | `boolean` | No |
| `fecha_creacion` | `timestamptz` | No |

- Se usó `tienda_id` en lugar de `idtienda`, siguiendo la convención del proyecto (`usuario_tienda`, `trabajador_tienda`).
- FK `tienda_id → tienda.id` con `ON DELETE RESTRICT`.
- Índice único `ux_ubicacion_inventario_tienda_nombre` sobre `(tienda_id, nombre)`.
- No se crea ninguna ubicación automáticamente al registrar una tienda.

---

## 3. Normalización

`nombre`:

```text
Trim → ToUpperInvariant
```

- `ToUpperInvariant` es independiente de la cultura del servidor.
- Se rechaza `null`, vacío o solo espacios.
- Se conservan los espacios internos y los caracteres especiales.
- El valor almacenado y devuelto es el normalizado.
- La unicidad se comprueba después de normalizar.

---

## 4. Autorización y aislamiento

- Todos los endpoints usan `[Authorize(Policy = "Organizacion")]`.
- Organización y usuario se obtienen de `IUsuarioContext`.
- La tienda se obtiene de la ruta y se valida contra la organización autenticada:
  - si no existe en esa organización → `404 Not Found`;
  - si existe pero el usuario no tiene asignación en `usuario_tienda` → `403 Forbidden`.
- No se exige el claim `tienda_id`: un usuario puede administrar cualquiera de sus tiendas asignadas, no solo la tienda por defecto del login.
- No se permite acceder a tiendas de otra organización cambiando el ID de la ruta.
- El token de plataforma no puede usar estos endpoints (`403`).

Se añadió `AccesoDenegadoException` y su mapeo a `403 Forbidden` en `ManejadorErroresMiddleware`.

---

## 5. Endpoints

Base: `/api/tiendas/{tiendaId}/ubicaciones-inventario`

| Método | Ruta | Resultado |
|---|---|---|
| `POST` | `/` | `201` con la ubicación creada |
| `GET` | `/` | Lista; acepta `?activo=true\|false` |
| `GET` | `/{id}` | `200` o `404` |
| `PUT` | `/{id}` | `200` con el nombre actualizado |
| `PATCH` | `/{id}/desactivar` | `204` |
| `PATCH` | `/{id}/reactivar` | `204` |

Los DTOs solo aceptan `nombre`; no aceptan `id`, `tienda_id`, `activo` ni `fecha_creacion`.

---

## 6. Migración

`20261023122921_AddUbicacionInventario`:

- crea `ubicacion_inventario`;
- agrega la FK restrictiva a `tienda`;
- crea el índice único `(tienda_id, nombre)`.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene la tabla.

---

## 7. Pruebas

### Dominio

- Creación válida, normalización a mayúsculas y `Trim`.
- Nombre vacío/nulo/solo espacios.
- Tienda inválida.
- Edición conservando tienda, estado y fecha.
- Desactivación y reactivación.

### Aplicación

- Creación con tienda asignada.
- Tienda inexistente (404).
- Tienda de otra organización (404).
- Usuario sin asignación (403).
- Nombre normalizado y duplicados.
- Mismo nombre en tiendas distintas.
- Listado por tienda y filtro de activos.
- Obtención, edición, desactivación y reactivación.
- Conservación de tienda/estado/fecha al editar.
- Traducción de conflicto de unicidad.

### Integración

- Persistencia real y normalización del nombre.
- Listado y consulta por ID.
- Edición, desactivación y reactivación sin eliminación física.
- Duplicado en la misma tienda (`409`) y permitido en otra tienda.
- Tienda no asignada (`403`).
- Tienda de otra organización (`404`).
- Token de plataforma (`403`) y sin token (`401`).
- Índice único `(tienda_id, nombre)` en PostgreSQL.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **402** correctas.
- Application: **505** correctas.
- Integration: **410** correctas.

---

## 8. Pendientes

- Regla para desactivar una ubicación con stock: queda para el SPEC general de inventario.
- No se implementan stock, movimientos, conteos, etiquetado ni traslados.
- No se crean ubicaciones automáticamente.
- Las ubicaciones solo se desactivan lógicamente; no hay eliminación física desde la API.
