# Módulo `MotivoAnulacionVenta` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-30
**Entidad:** `MotivoAnulacionVenta` / tabla `motivo_anulacion_venta`
**Documento base:** `docs/specs/motivo-anulacion-venta.md`
**Migración:** `20261030020503_AddMotivoAnulacionVenta`

---

## 1. Alcance implementado

- Entidad y tabla `motivo_anulacion_venta`.
- Catálogo global sin organización ni tienda.
- Crear, listar, obtener, editar, desactivar y reactivar.
- Unicidad global insensible a mayúsculas/minúsculas.
- Sin eliminación física.
- Sin FK desde `Venta` ni flujo de anulación.

No se agregó un catálogo inicial de motivos: el SPEC lo deja pendiente de confirmación.

---

## 2. Modelo

Tabla `motivo_anulacion_venta`:

| Columna | Tipo | Nullable |
|---|---|---:|
| `id` | `integer` identity | No |
| `nombre` | `text` | No |
| `activo` | `boolean` | No |
| `fecha_creacion` | `timestamptz` | No |

- `nombre`: obligatorio, `Trim`, capitalización preservada.
- Unicidad global mediante `ux_motivo_anulacion_venta_nombre_lower` sobre `lower(nombre)`.
- Los registros inactivos también reservan el nombre.
- Los nuevos motivos se crean activos.
- `fecha_creacion` se genera en backend en UTC y no se modifica.
- Sin `organizacion_id` ni `tienda_id`.

---

## 3. Endpoints

Base: `/api/motivos-anulacion-venta`

| Método | Ruta | Autorización | Resultado |
|---|---|---|---|
| `POST` | `/` | `Platform` | `201` |
| `GET` | `/` | `[Authorize]` | Lista; `?activo=true\|false` |
| `GET` | `/{id}` | `[Authorize]` | `200`/`404` |
| `PUT` | `/{id}` | `Platform` | `200` |
| `PATCH` | `/{id}/desactivar` | `Platform` | `204` |
| `PATCH` | `/{id}/reactivar` | `Platform` | `204` |

Los DTOs de escritura solo aceptan `nombre`; el cliente no envía `id`, `activo` ni `fechaCreacion`.

---

## 4. Errores

| Código | Caso |
|---|---|
| `400` | Nombre vacío o solo espacios |
| `401` | Sin token o token inválido/expirado |
| `403` | Token de organización en escritura |
| `404` | Motivo inexistente |
| `409` | Nombre duplicado, incluido el de un motivo inactivo |

La traducción de `23505` a `409` se realiza en el repositorio.

---

## 5. Migración

`20261030020503_AddMotivoAnulacionVenta`:

- crea `motivo_anulacion_venta` con los cuatro campos;
- crea el índice único funcional `lower(nombre)`.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene la tabla.

---

## 6. Pruebas

### Dominio

- Creación válida, `Trim` y conservación de capitalización.
- Nombre vacío/nulo/solo espacios.
- Edición conservando estado y fecha.
- Desactivación y reactivación.

### Aplicación

- Creación, normalización y duplicados case-insensitive.
- Duplicado de motivo inactivo.
- Listado y filtro de estado.
- Obtención, edición, desactivación y reactivación.
- Conflicto de persistencia.

### Integración

- Persistencia, unicidad case-insensitive y normalización.
- Listado, filtro, obtención, edición, desactivación y reactivación sin eliminación.
- Escritura con token de organización `403`; lectura permitida.
- Sin token `401`.
- Índice único funcional verificado en PostgreSQL.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **450** correctas.
- Application: **582** correctas.
- Integration: **471** correctas.

---

## 7. Pendientes

- `Venta`, `DetalleVenta` y la FK al motivo.
- Flujo de anulación de venta.
- Reembolsos, reversos y movimientos financieros.
- Catálogo inicial oficial de motivos, pendiente de aprobación del usuario.
