# Módulo `MedioPago` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-28
**Entidad:** `MedioPago` / tabla `medio_pago`
**Documento base:** `docs/specs/medios-pago.md`
**Migración:** `20261028153319_AddMedioPago`

---

## 1. Decisiones resueltas

| Punto pendiente | Decisión |
|---|---|
| Unicidad | Global, insensible a mayúsculas/minúsculas mediante `lower(nombre)`. Los inactivos también reservan el nombre. |
| Capitalización | Se conserva la ingresada; solo se aplica `Trim`. No se fuerza mayúsculas. |
| Longitud | Sin límite específico; `nombre` es `text`. |
| Estado inicial | Los medios nuevos se crean activos. |
| Listado por defecto | Devuelve todos; `?activo=true\|false` filtra. |
| Autorización de lectura | `[Authorize]`, catálogo global compartido. |
| Autorización de escritura | `[Authorize(Policy = "Platform")]` para crear, editar, desactivar y reactivar. |
| Edición histórica | Se permite editar el nombre; no existen aún módulos consumidores con historial. |
| Carga inicial | 13 nombres definidos en el SPEC mediante `MedioPagoSeeder`, idempotente. |
| Tipos | `int` id, `text` nombre, `bool` activo, `timestamptz` fecha de creación. |

No se crearon roles, claims ni políticas nuevas. Se reutilizó la política existente `Platform` para la administración del catálogo global.

---

## 2. Modelo

Tabla `medio_pago`:

| Columna | Tipo | Nullable |
|---|---|---:|
| `id` | `integer` identity | No |
| `nombre` | `text` | No |
| `activo` | `boolean` | No |
| `fecha_creacion` | `timestamptz` | No |

- Índice único `ux_medio_pago_nombre_lower` sobre `lower(nombre)`.
- Sin organización, tienda ni campos adicionales.
- `fecha_creacion` se genera en backend con UTC.

---

## 3. Endpoints

Base: `/api/medios-pago`

| Método | Ruta | Autorización | Resultado |
|---|---|---|---|
| `POST` | `/` | `Platform` | `201` |
| `GET` | `/` | `[Authorize]` | Lista; `?activo=true\|false` |
| `GET` | `/{id}` | `[Authorize]` | `200`/`404` |
| `PUT` | `/{id}` | `Platform` | `200` |
| `PATCH` | `/{id}/desactivar` | `Platform` | `204` |
| `PATCH` | `/{id}/reactivar` | `Platform` | `204` |

Los DTOs de creación/edición solo aceptan `nombre`; no aceptan `id`, `activo` ni `fechaCreacion`.

---

## 4. Carga inicial

`MedioPagoSeeder` contiene los 13 nombres exactos del SPEC:

`EFECTIVO`, `VISA DEBITO`, `VISA CREDITO`, `MASTER CARD DEBITO`, `MASTER CARD CREDITO`, `AMEX DEBITO`, `AMEX CREDITO`, `DINERS CREDITO`, `DINERS DEBITO`, `TRANSFERENCIA`, `YAPE`, `PLIN`, `IZIPAY`.

- `SembrarAsync` comprueba cada nombre sin distinguir mayúsculas/minúsculas y agrega solo los faltantes.
- Es idempotente: una segunda ejecución no agrega duplicados.
- Se puede ejecutar con:

```text
dotnet run --project src/Optica.Api -- --seed-medios-pago
```

- El fixture de integración limpia `medio_pago` y ejecuta el seeder antes de las pruebas, garantizando los 13 registros base.

---

## 5. Migración

`20261028153319_AddMedioPago`:

- crea `medio_pago` con `id`, `nombre`, `activo`, `fecha_creacion`;
- crea el índice único `ux_medio_pago_nombre_lower`.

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
- Duplicado de medio inactivo.
- Listado y filtro de estado.
- Obtención, edición, desactivación y reactivación.
- Conflicto de persistencia.
- Seeder: 13 registros e idempotencia.

### Integración

- Carga inicial de los 13 medios.
- Idempotencia del seeder.
- Persistencia, unicidad case-insensitive y normalización.
- Listado, filtro, obtención, edición, desactivación y reactivación sin eliminación.
- Escritura con token de organización `403`; lectura permitida.
- Sin token `401`.
- Índice único funcional verificado en PostgreSQL.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **431** correctas.
- Application: **552** correctas.
- Integration: **449** correctas.

---

## 7. Pendientes

- Integración con Caja, Ventas, Compras y Movimientos Financieros (fuera de alcance).
- Política sobre edición de nombres referenciados por operaciones históricas; no hay consumidores aún.
- Categorización o clasificación de medios de pago (fuera de alcance).
- No se implementó eliminación física.
