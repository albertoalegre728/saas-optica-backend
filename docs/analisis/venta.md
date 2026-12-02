# Módulo Venta y DetalleVenta — implementación

**Proyecto:** Optica
**Fecha:** 2026-11-17
**Documento base:** `docs/specs/venta.md`
**Migración:** `20261117024420_AddVenta`

---

## 1. Alcance implementado

- Registro transaccional de ventas con uno o varios detalles.
- Tienda y usuario desde `IUsuarioContext`; sesión de caja abierta desde backend.
- Serie y número automáticos desde `CorrelativoVenta`.
- Snapshots históricos de descripción, precio unitario y costo unitario.
- Cálculo backend de importe, utilidad y total.
- Consulta por ID y listado con filtros.
- Actualización de estado de orden y anulación con motivo.

No incluye pagos, cobros, movimientos financieros, inventario, devoluciones, facturación electrónica ni comisiones.

---

## 2. Modelo

### `Venta`

`id`, `fecha`, `fecha_entrega?`, `cliente_id`, `trabajador_id`, `tienda_id`, `sesion_caja_id`, `serie varchar(20)`, `numero bigint`, `total numeric(12,2)`, `estado_orden`, `activo`, `observacion?`, `motivo_anulacion_venta_id?`, `motivo_anulacion_otro?`.

- `estado_orden` usa el enum `EstadoOrden` persistido como entero (1 Pendiente, 2 Preparado, 3 Entregado), con CHECK.
- `activo` inicia en `true`; `estado_orden` inicia en `Pendiente`.
- Sin `organizacion_id`; la organización se obtiene mediante la tienda.
- UNIQUE `(tienda_id, serie, numero)`.
- CHECK de motivos: una venta activa no tiene motivos; una anulada tiene exactamente uno de los dos.
- FKs restrictivas a cliente, trabajador, tienda, sesión y motivo nullable.

### `DetalleVenta`

`id`, `venta_id`, `producto_id`, `descripcion`, `cantidad`, `precio_unitario`, `precio_costo_unitario`, `descuento`, `importe`, `utilidad`.

- `importe = cantidad * precio_unitario - descuento`.
- `utilidad = importe - cantidad * precio_costo_unitario`.
- El costo proviene de `OrganizacionProducto.precio_compra`; nunca del frontend.
- CHECK de cantidad > 0, precios >= 0, descuento >= 0, importe >= 0; utilidad puede ser negativa.
- FKs restrictivas a venta y producto.

---

## 3. Flujo de registro

1. Obtener organización, usuario y `TiendaId` desde `IUsuarioContext`.
2. Validar tienda en la organización y asignación `usuario_tienda`.
3. Validar cliente y trabajador (existencia, organización y estado activo).
4. Validar detalles no vacíos y productos disponibles en la organización.
5. Copiar descripción y precio unitario del request; obtener costo desde `OrganizacionProducto`.
6. Calcular importe/utilidad por línea y total.
7. En una única transacción:
   - obtener la sesión de caja abierta de la tienda (si no existe → `409`);
   - incrementar el correlativo con `ObtenerSiguienteNumeroAsync` (si no existe → `404`; inactivo → `409`);
   - insertar `Venta` y `DetalleVenta`;
   - confirmar.
8. Si algo falla, se revierten correlativo, venta y detalles.

La consulta de sesión se realiza dentro de la transacción. El cierre de caja aún no está implementado en su módulo, por lo que no existe una operación de cierre concurrente con la que bloquear; queda documentado.

---

## 4. Cálculos y snapshots

- `descripcion` y `precio_unitario` se reciben del frontend.
- El costo se obtiene de `OrganizacionProducto`.
- `importe`, `utilidad` y `total` solo se calculan en backend; el frontend no los envía.
- Los valores históricos no se recalculan cuando cambian producto o precios.

---

## 5. Anulación y estado

- `PATCH /api/ventas/{id}/anular` recibe exactamente uno de:
  - `motivoAnulacionVentaId` (motivo activo del catálogo);
  - `motivoAnulacionOtro` (texto no vacío).
- Una venta anulada no puede volver a anularse (`409`).
- No se elimina físicamente ni se revierten movimientos financieros.
- No se añadió fecha/usuario de anulación porque el SPEC lo deja pendiente; queda pendiente definir auditoría.
- `PATCH /api/ventas/{id}/estado-orden` acepta `Pendiente`, `Preparado` o `Entregado`. No se impusieron transiciones adicionales no especificadas.

---

## 6. API

| Método | Ruta |
|---|---|
| `POST` | `/api/ventas` |
| `GET` | `/api/ventas?tiendaId=&clienteId=&trabajadorId=&desde=&hasta=&estadoOrden=&activo=` |
| `GET` | `/api/ventas/{id}` |
| `PATCH` | `/api/ventas/{id}/estado-orden` |
| `PATCH` | `/api/ventas/{id}/anular` |

Todos usan `[Authorize(Policy = "Organizacion")]`. El listado se restringe a tiendas asignadas al usuario. Consultar una venta de una tienda no asignada devuelve `404`.

---

## 7. Migración y base de datos

`20261117024420_AddVenta` crea `venta` y `detalle_venta` con FKs, CHECKs, índices y el UNIQUE `(tienda_id, serie, numero)`.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene estas tablas.

---

## 8. Pruebas

### Dominio

- Creación válida, estado Pendiente y activo.
- Validación de serie, número y total.
- Cambio de estado.
- Anulación con catálogo/Otro, motivos excluyentes y segundo intento.
- Cálculos de importe/utilidad, utilidad negativa y descuento mayor al bruto.

### Aplicación

- Registro válido con snapshots y totales.
- Cliente/trabajador/producto de otra organización.
- Sin sesión de caja, sin correlativo y correlativo inactivo.
- Cantidad y descuento inválidos.
- Cambio de estado.
- Anulación con catálogo/Otro, sin motivo y segunda anulación.
- Listado y aislamiento.

### Integración

- Persistencia de venta, detalles, serie/número, importe/utilidad/total.
- Dos ventas concurrentes con números distintos.
- Estado y anulación.
- Listado, filtros y aislamiento por tienda.
- Token de plataforma `403`; sin token `401`.
- Unicidad `(tienda_id, serie, numero)`.
- Rollback del correlativo cuando falla la inserción de la venta.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **479** correctas.
- Application: **615** correctas.
- Integration: **498** correctas.

---

## 9. Pendientes

- Pagos, cobros y `MovimientoFinanciero`.
- Inventario y descuento de stock.
- Fecha/usuario de anulación y auditoría.
- Facturación electrónica/SUNAT.
- Permisos específicos para fijar precios.
- Protección de cierre concurrente de caja cuando se implemente el cierre.
- Comisiones de trabajadores.
