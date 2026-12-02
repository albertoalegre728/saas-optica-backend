# Módulo Inventario, Movimientos y Kardex — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-24
**Documento base:** `docs/specs/inventario.md`
**Migración:** `20261024163005_AddInventarioMovimientos`

---

## 1. Alcance implementado

- Registro y confirmación de **ingresos**, **salidas** y **transferencias**.
- Cabecera `Movimiento` y detalle unificado `MovimientoDetalle`.
- Saldo por producto y ubicación en `Inventario`.
- Consulta de movimientos por ID y listado con filtros.
- Causa, trabajador responsable y usuario autenticado.
- Precios históricos por línea.
- Actualización atómica de stock con control de concurrencia.

No se implementaron edición, eliminación, anulación, borradores, compras, ventas, ajustes, reservas, valoración contable ni traspaso en dos pasos.

---

## 2. Modelo

### `Movimiento`

`id`, `organizacion_id`, `fecha_hora`, `tipo_movimiento`, `causa_id`, `trabajador_id`, `usuario_id`, `documento_origen_tipo`, `documento_origen_id`, `observacion`.

- `tipo_movimiento`: `INGRESO`, `SALIDA`, `TRANSFERENCIA` (enum persistido como texto).
- `documento_origen_tipo` y `documento_origen_id` son opcionales como pareja; un CHECK lo garantiza.
- FK restrictiva a `causa_movimiento`.
- FK compuestas `(trabajador_id, organizacion_id) → trabajador(id, organizacion_id)` y `(usuario_id, organizacion_id) → usuario(id, organizacion_id)`.
- `fecha_hora` en UTC, generada en backend.
- Sin `tienda_id` ni ubicaciones en la cabecera.

### `MovimientoDetalle`

`id`, `movimiento_id`, `producto_id`, `ubicacion_id`, `sentido`, `cantidad`, `precio_compra`, `precio_venta`.

- `sentido`: `ENTRADA` o `SALIDA` (texto).
- `cantidad` entero > 0; CHECK en PostgreSQL.
- Precios `numeric(12,2)`, obligatorios y enviados por el cliente; no se infieren ni actualizan el producto.
- FK a `Movimiento`, `Producto` y `UbicacionInventario`, con borrado restrictivo.
- Sin `tienda_id`; la tienda se obtiene por la ubicación.

### `Inventario`

`id`, `organizacion_id`, `producto_id`, `ubicacion_id`, `cantidad`.

- Único `(ubicacion_id, producto_id)`.
- CHECK `cantidad >= 0`.
- FK restrictivas a organización, producto y ubicación.
- `organizacion_id` se incluye para consultas y validación; no se duplica `tienda_id`.

---

## 3. Reglas de negocio implementadas

- Organización y usuario se obtienen de `IUsuarioContext`; no se aceptan del body.
- Causa existente y activa.
- Trabajador existente en la organización y activo.
- Producto activo y disponible para la organización (producto privado de la organización o global con asociación en `organizacion_producto`).
- Ubicación existente, activa y de una tienda de la organización.
- Usuario con asignación en `usuario_tienda` para la tienda de cada ubicación; si no, `403`.
- Ingreso y salida: todos los detalles comparten la ubicación indicada.
- Transferencia: una cabecera, dos líneas por producto (salida origen y entrada destino), misma cantidad; ubicaciones distintas; usuario autorizado para ambas tiendas; mismo producto no repetido.
- Precios históricos no nulos y no negativos.
- No se modifica el precio comercial del producto.
- No hay endpoints de edición, eliminación ni anulación.

---

## 4. Transacción y concurrencia

`MovimientoService` usa `IUnitOfWork` para ejecutar en una única transacción:

1. Insertar cabecera.
2. Insertar detalles.
3. Asegurar filas de saldo con `INSERT ... ON CONFLICT (ubicacion_id, producto_id) DO NOTHING`.
4. Aplicar deltas con `UPDATE ... WHERE cantidad + delta >= 0` mediante `ExecuteUpdateAsync`.
5. Confirmar.

- Los cambios se agrupan por `(producto, ubicación)` y se ordenan por `(ubicación, producto)` para reducir interbloqueos.
- Si un delta deja stock negativo, se lanza `ConflictoException` y la transacción revierte cabecera, detalles y saldos.
- La actualización condicional evita el patrón inseguro de leer-calcular-guardar y protege contra salidas concurrentes.
- La creación simultánea de una fila de saldo es segura por el `ON CONFLICT`.

El stock insuficiente se responde como `409 Conflict`.

---

## 5. Endpoints

| Método | Ruta | Resultado |
|---|---|---|
| `POST` | `/api/movimientos/ingresos` | `201` con movimiento y detalles |
| `POST` | `/api/movimientos/salidas` | `201` |
| `POST` | `/api/movimientos/transferencias` | `201` |
| `GET` | `/api/movimientos` | Lista con detalles; filtros `productoId`, `ubicacionId`, `desde`, `hasta` |
| `GET` | `/api/movimientos/{id}` | `200` o `404` |

Todos usan `[Authorize(Policy = "Organizacion")]`. El token de plataforma devuelve `403`.

Los filtros de fecha se aplican sobre `fecha_hora`; el listado ordena por fecha descendente y luego por ID descendente. No se añadió paginación.

---

## 6. Migración

`20261024163005_AddInventarioMovimientos` crea:

- `inventario` con unique `(ubicacion_id, producto_id)`, CHECK de cantidad y FKs.
- `movimiento` con CHECK de tipo y pareja de documento de origen, y FKs.
- `movimiento_detalle` con CHECK de cantidad/sentido y FKs.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene estas tablas.

---

## 7. Pruebas

### Dominio

- Tipos y sentidos válidos.
- Cantidad positiva y precios no negativos.
- Pareja de documento de origen.
- Creación de `Movimiento`, `MovimientoDetalle` e `Inventario`.

### Aplicación

- Ingreso, salida y transferencia.
- Stock insuficiente y rollback multilínea.
- Transferencia entre tiendas de la misma organización.
- Causa inactiva, trabajador inválido, producto no disponible, ubicación no asignada.
- Transferencia con misma ubicación o producto duplicado.
- Organización/usuario desde el contexto y precios históricos.
- Consulta/listado con filtros.

### Integración

- Persistencia de cabecera, detalles y saldos.
- Transferencia con dos efectos y stock correcto.
- Salida sin stock `409`.
- Rollback atómico multilínea.
- Salidas concurrentes sin stock negativo.
- Aislamiento y autorización de tiendas.
- Token de plataforma `403`, sin token `401`.
- Restricciones reales en PostgreSQL.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **425** correctas.
- Application: **536** correctas.
- Integration: **436** correctas.

---

## 8. Decisiones y pendientes

- **Precios históricos:** se exigen en cada detalle (`precioCompra`, `precioVenta`); no se infieren del producto.
- **Integridad de organización en detalles:** se valida en aplicación; el detalle no guarda `organizacion_id` para no duplicar datos. Las FK de cabecera sí usan claves compuestas para trabajador y usuario.
- **Documento de origen:** pareja opcional validada; no hay FK genérica ni integración con Ventas/Compras.
- **Nombres históricos:** no se guardan snapshots; el reporte usa los nombres actuales.
- **Valoración/kardex valorizado:** fuera de alcance.
- **Anulaciones/correcciones:** no implementadas.
- **Paginación y formato QuestPDF:** pendientes de la definición de reportes.
