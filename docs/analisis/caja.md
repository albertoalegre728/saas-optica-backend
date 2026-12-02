# Módulo Caja — implementación parcial

**Proyecto:** Optica
**Fecha:** 2026-10-28
**Documento base:** `docs/specs/caja.md`
**Migración:** `20261028160215_AddSesionCaja`

---

## 1. Alcance implementado

- Entidad y tabla `sesion_caja`.
- Entidad y tabla `cierre_caja_detalle` (modelo persistente, sin escritura desde API).
- Apertura de sesión por tienda.
- Consulta por ID.
- Listado con filtros por tienda, fecha de apertura y estado abierto/cerrado.
- Regla de una sola sesión abierta por tienda, protegida por índice único parcial.

**No se implementó el cierre con resumen financiero.** El SPEC lo bloquea hasta definir el origen de los importes, el significado de `monto` y los permisos. No se expone `POST /api/sesiones-caja/{id}/cerrar` para no aparentar una funcionalidad incompleta.

---

## 2. Modelo

### `SesionCaja`

`id`, `tienda_id`, `fecha_apertura`, `fecha_cierre`, `efectivo_apertura`, `efectivo_contado`, `trabajador_id`, `usuario_apertura_id`, `usuario_cierre_id`, `observacion`.

- Sin campo `estado_caja`: el estado se deriva de `fecha_cierre` (`null` = abierta).
- `fecha_apertura` y `fecha_cierre` son `timestamptz`; la fecha de cierre no puede ser anterior a la apertura (CHECK).
- `efectivo_apertura` y `efectivo_contado` son `numeric(12,2)`.
- `observacion` es `text` opcional, con `Trim` y vacío → `null`.
- FK restrictivas a tienda, trabajador y usuario.
- Índice único parcial `ux_sesion_caja_tienda_abierta` sobre `(tienda_id) WHERE fecha_cierre IS NULL`.

### `CierreCajaDetalle`

`id`, `sesion_caja_id`, `medio_pago_id`, `monto`.

- `monto numeric(12,2)`, CHECK `>= 0`.
- Unique `(sesion_caja_id, medio_pago_id)`.
- FKs restrictivas a `sesion_caja` y `medio_pago`.
- No se crean filas desde la API en esta iteración.

---

## 3. Decisiones resueltas

| Punto | Decisión |
|---|---|
| Estado | Derivado de `fecha_cierre`; no se añadió `estado_caja`. |
| Efectivo apertura | `numeric(12,2)`, se rechazan negativos; **se permite cero**. Pendiente de confirmación de negocio. |
| Efectivo contado | `numeric(12,2)` nullable; el dominio rechaza negativos. No se expone cierre todavía. |
| Trabajador | Debe existir en la organización y estar activo. No se exige asignación a la tienda. |
| Usuario | Organización y usuario se obtienen de `IUsuarioContext`; `usuario_apertura_id` se registra automáticamente. |
| Tienda | Debe existir en la organización y el usuario debe tener asignación en `usuario_tienda`. |
| Observación | `Trim`; vacía → `null`; solo se define al abrir. |
| Listado | Sin filtro devuelve las sesiones de tiendas asignadas; filtros `tiendaId`, `desde`, `hasta`, `abierta`. |
| Cierre | No implementado por bloqueo del SPEC. |

---

## 4. Endpoints

| Método | Ruta | Resultado |
|---|---|---|
| `POST` | `/api/sesiones-caja` | `201` con la sesión abierta |
| `GET` | `/api/sesiones-caja?tiendaId=&desde=&hasta=&abierta=` | Lista autorizada |
| `GET` | `/api/sesiones-caja/{id}` | `200` o `404` |

Todos usan `[Authorize(Policy = "Organizacion")]`. No existe endpoint de cierre, edición ni eliminación.

La respuesta incluye `Detalles` (vacío hasta que se habilite el cierre).

---

## 5. Aislamiento y concurrencia

- La tienda se valida contra la organización autenticada.
- El usuario debe tener asignación en `usuario_tienda` para la tienda.
- El listado se restringe a las tiendas asignadas al usuario.
- Obtener una sesión de una tienda no asignada devuelve `404`.
- La apertura usa comprobación previa y el índice único parcial; dos aperturas concurrentes de la misma tienda producen exactamente una sesión (`201` + `409`).
- El repositorio traduce `23505` a `409 Conflict`.

---

## 6. Migración

`20261028160215_AddSesionCaja` crea `sesion_caja` y `cierre_caja_detalle` con CHECKs, FKs, índices y el índice único parcial de sesión abierta.

Aplicada **solo en `optica_test`**. `optica` no fue modificada y no contiene estas tablas.

---

## 7. Pruebas

### Dominio

- Apertura válida y campos de cierre nulos.
- Identificadores inválidos y efectivo negativo.
- Transición abierta → cerrada.
- Rechazo de segundo cierre.
- Fecha de cierre anterior a apertura.
- Efectivo contado negativo.
- Creación de `CierreCajaDetalle`.

### Aplicación

- Apertura válida.
- Tienda inexistente/de otra organización.
- Usuario sin asignación a la tienda.
- Trabajador inexistente/inactivo.
- Efectivo negativo.
- Segunda sesión abierta.
- Conflicto de persistencia.
- Listado restringido a tiendas autorizadas, filtros y sesión de otra tienda.
- Obtención por ID y aislamiento.

### Integración

- Persistencia de la apertura.
- Segunda sesión abierta `409`.
- Aperturas concurrentes: una sola creada.
- Tienda no asignada `403`.
- Trabajador inactivo `400`.
- Listado y filtros.
- Sesión de otra tienda no visible (`404`).
- Token de plataforma `403`; sin token `401`.
- Índice único parcial verificado en PostgreSQL.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **444** correctas.
- Application: **567** correctas.
- Integration: **460** correctas.

---

## 8. Bloqueos y pendientes

El cierre permanece bloqueado hasta definir:

1. Origen de los importes por medio de pago.
2. Significado de `monto` (neto, ingresos, cobros, devoluciones, etc.).
3. Obligatoriedad/reglas de `efectivo_contado`.
4. Permisos de apertura y cierre.
5. Estrategia de concurrencia con el futuro módulo financiero.
6. Reapertura, corrección o cierre sin movimientos.

No se generaron importes ficticios ni un resumen artificial. `CierreCajaDetalle` existe como modelo preparado, sin endpoint de escritura.
