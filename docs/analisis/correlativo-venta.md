# Módulo `CorrelativoVenta` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-31
**Entidad:** `CorrelativoVenta` / tabla `correlativo_venta`
**Documento base:** `docs/specs/correlativo-venta.md`
**Migración:** `20261031154349_AddCorrelativoVenta`

---

## 1. Alcance implementado

- Crear configuración de correlativo para una tienda.
- Consultar la configuración por tienda.
- Editar la serie.
- Desactivar y reactivar.
- Mantener `ultimo_numero`.
- Restricción de una configuración por tienda.
- Método atómico `ObtenerSiguienteNumeroAsync` preparado para la futura integración con `Venta`.

No se implementó `Venta` ni la FK desde `Venta`; por tanto, no se pudieron ejecutar las pruebas de unicidad de `Venta` ni el rollback conjunto con una venta. Sí se probó la atomicidad y el rollback del incremento del correlativo.

---

## 2. Modelo

Tabla `correlativo_venta`:

| Columna | Tipo | Nullable |
|---|---|---:|
| `id` | `integer` identity | No |
| `tienda_id` | `integer` | No |
| `serie` | `varchar(20)` | No |
| `ultimo_numero` | `bigint` | No |
| `activo` | `boolean` | No |
| `fecha_creacion` | `timestamptz` | No |

- FK `tienda_id → tienda.id`, restrictiva.
- Único `tienda_id` (`ux_correlativo_venta_tienda_id`).
- CHECK `ultimo_numero >= 0`.
- `serie`: `Trim` y capitalización preservada; máximo 20.
- `numeroInicial` >= 1; se almacena `ultimo_numero = numeroInicial - 1`.
- Sin `organizacion_id`; la organización se valida por la tienda.

---

## 3. Endpoints

Base: `/api/correlativos-venta`

| Método | Ruta | Resultado |
|---|---|---|
| `POST` | `/` | `201`; crea la configuración |
| `GET` | `/tienda/{tiendaId}` | `200`/`404` |
| `PUT` | `/{id}` | `200`; modifica solo la serie |
| `PATCH` | `/{id}/desactivar` | `204` |
| `PATCH` | `/{id}/reactivar` | `204` |

Requieren `[Authorize(Policy = "Organizacion")]`. La tienda debe pertenecer a la organización autenticada y el usuario debe tener asignación en `usuario_tienda`.

---

## 4. Generación atómica

`ICorrelativoVentaRepository.ObtenerSiguienteNumeroAsync(tiendaId)` ejecuta:

```sql
UPDATE correlativo_venta
SET ultimo_numero = ultimo_numero + 1
WHERE tienda_id = @tiendaId AND activo = true
RETURNING serie, ultimo_numero;
```

- Usa el `DbTransaction` actual del `AppDbContext`, por lo que el incremento se revierte si la transacción de la futura venta falla.
- La fila queda bloqueada por el `UPDATE`, evitando números duplicados bajo concurrencia.
- Si no hay configuración → `NoEncontradoException`.
- Si existe pero está inactiva → `ConflictoException`.
- No se expone endpoint de asignación; queda para el caso de uso de `Venta`.

---

## 5. Reglas aplicadas

- Una sola configuración por tienda, incluso si está inactiva.
- El número inicial debe ser >= 1; `ultimo_numero` no puede ser negativo.
- Editar la serie no modifica `ultimo_numero`, estado ni fecha.
- No se puede modificar directamente `ultimo_numero` desde el DTO.
- Desactivar no elimina la configuración ni la serie.
- Reactivar conserva serie y último número.
- Aislamiento por organización y asignación a tienda.
- No hay eliminación física.

Pendiente con `Venta`:
- Verificar colisión de la nueva serie con ventas históricas.
- Garantizar `(tienda_id, serie, numero)` único en `Venta`.
- Probar el rollback conjunto correlativo + venta.

---

## 6. Migración y base de datos

`20261031154349_AddCorrelativoVenta`:

- crea `correlativo_venta`;
- FK restrictiva a tienda;
- único `tienda_id`;
- CHECK `ultimo_numero >= 0`.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene la tabla.

---

## 7. Pruebas

### Dominio

- Creación válida; `ultimo_numero = numeroInicial - 1`.
- Serie vacía/demasiado larga; número inicial 0/negativo; tienda inválida.
- Edición de serie conservando número, estado y fecha.
- Desactivación/reactivación.

### Aplicación

- Creación para tienda autorizada.
- Tienda inexistente/de otra organización.
- Usuario sin asignación.
- Segunda configuración para la tienda.
- Serie inválida y número inicial inválido.
- Consulta por tienda; inexistente.
- Edición de serie; conservación de `ultimo_numero`.
- Desactivación/reactivación.
- Conflicto de persistencia.

### Integración

- Persistencia y unicidad de `tienda_id`.
- Filtros y consultas autorizadas.
- Asignación secuencial de números.
- Concurrencia: 10 solicitudes obtienen números 1..10 sin duplicados.
- Configuración inactiva rechaza asignación.
- Rollback del incremento al fallar la transacción.
- Token de plataforma `403`; sin token `401`.

> Las pruebas de unicidad `(tienda_id, serie, numero)` de `Venta` y el rollback conjunto con una venta no se ejecutaron porque la entidad `Venta` no existe todavía. No se reportan como aprobadas.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **460** correctas.
- Application: **599** correctas.
- Integration: **486** correctas.

---

## 8. Pendientes

- Integración de `ObtenerSiguienteNumeroAsync` en el caso de uso de `Venta`.
- Tabla `Venta` y unicidad `(tienda_id, serie, numero)`.
- Validación de colisión al cambiar la serie contra ventas históricas.
- Pruebas de rollback conjunto correlativo + venta.
