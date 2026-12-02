# Módulo `Producto` — implementación

**Proyecto:** Optica
**Fecha:** 2026-10-20
**Entidad principal:** `Producto` / tabla `producto`
**Documentos relacionados:** `docs/specs/producto.md`, `docs/specs/disenio-luna.md`

---

## 1. Alcance implementado

Se implementaron los cuatro casos de uso de creación:

| Tipo | Endpoint | Tabla especializada |
|---|---|---|
| Luna | `POST /api/productos/lunas` | `atributo_luna` |
| Montura | `POST /api/productos/monturas` | `atributo_montura` |
| Lente de contacto | `POST /api/productos/lentes-contacto` | `atributo_lente_contacto` |
| Accesorio | `POST /api/productos/accesorios` | Ninguna |

Cada operación crea, en una única transacción:

1. `producto`.
2. El atributo especializado, si corresponde.
3. `organizacion_producto`.

No se implementó CRUD, edición, desactivación, inventario, productos globales ni generación automática de códigos.

---

## 2. Dependencia `diseno_luna`

El endpoint de lunas requiere `diseno_luna_id`. Esa tabla no existía, por lo que se implementó el catálogo `diseno_luna` como prerrequisito, siguiendo su SPEC:

- `diseno_luna(id, nombre, descripcion)`.
- `nombre` obligatorio, máximo 45, único global case-insensitive.
- `descripcion` opcional, máximo 45.
- **Sin `activo` ni `fecha_creacion`**, porque el SPEC de `diseno_luna` no los define. Es una diferencia consciente frente a otros catálogos del proyecto.
- Endpoints `/api/disenos-luna` con `[Authorize]`, coherente con los catálogos globales existentes.

---

## 3. Modelo y decisiones

### `producto`

| Campo | Tipo | Nota |
|---|---|---|
| `id` | `integer` identity | Generado por PostgreSQL |
| `codigo` | `text` | Obligatorio; `Trim` |
| `descripcion` | `text` | Obligatoria; `Trim` |
| `familia_id` | `integer` | FK `familia`, restrict |
| `laboratorio_id` | `integer?` | FK `laboratorio`, restrict; opcional |
| `id_organizacion_creadora` | `integer?` | FK `organizacion`; `NULL` = global |
| `activo` | `boolean` | `true` al crear |
| `fecha_creacion` | `timestamptz` | UTC, generada en backend |

- Los cuatro endpoints de organización crean **productos privados**: `id_organizacion_creadora` se deriva de `IUsuarioContext.OrganizacionId`.
- El cliente no envía organización, IDs, `activo` ni fecha.
- Se eligió `text` para `codigo` y `descripcion` para no inventar límites no definidos en el SPEC.

### `organizacion_producto`

| Campo | Tipo |
|---|---|
| `id` | `integer` identity |
| `organizacion_id` | `integer` |
| `producto_id` | `integer` |
| `precio_compra` | `numeric(12,2)` |
| `precio_venta` | `numeric(12,2)` |
| `maneja_inventario` | `boolean` |

- FK a `organizacion` y `producto`, restrict.
- Único `(organizacion_id, producto_id)`.
- `numeric(12,2)` es una decisión de persistencia; el SPEC no definía precisión.

### Atributos

- `atributo_luna(id, producto_id, focalidad_id, diseno_luna_id, tecnologia_id, material_id, indice_refraccion_id, tratamiento_id)`.
- `atributo_montura(id, producto_id, modelo_id, diseno_id, color, genero, horizontal, puente, longitud)`.
- `atributo_lente_contacto(id, producto_id, tipo_uso_id)`.
- Único `producto_id` en cada tabla.
- FKs restrict a producto y catálogos.
- Sin `activo` ni `fecha_creacion`, conforme al SPEC de Producto.
- Se usó `tecnologia_id` (corrección del typo `tecologia_id` del SPEC) y `diseno_luna_id`.

### Dimensiones de montura

`AtributoMontura` admite tres medidas opcionales del fabricante:

| Campo | C# | PostgreSQL | Nullable | Unidad |
|---|---|---|---:|---|
| `horizontal` | `int?` | `integer` | Sí | Milímetros |
| `puente` | `int?` | `integer` | Sí | Milímetros |
| `longitud` | `int?` | `integer` | Sí | Milímetros |

- Se eligió `int?` / `integer` porque las medidas del marcado de fábrica son milímetros enteros (`53 □ 18 - 143`).
- No se definieron límites, redondeos ni conversiones.
- Los valores ausentes o `null` se persisten como `NULL`; no se convierten a `0`.
- No se agregaron `vertical` ni `diagonal`.

---

## 4. Transacción

Se añadió `IUnitOfWork` (Application) e implementación `UnitOfWork` (Infrastructure) sobre `AppDbContext.Database.BeginTransactionAsync`.

Flujo:

1. Validar familia, laboratorio/proveedor y catálogos.
2. Comprobar código disponible en la organización.
3. Iniciar transacción.
4. Insertar `producto` y guardar para obtener el ID.
5. Insertar atributo (si aplica) con el `producto_id`.
6. Insertar `organizacion_producto`.
7. Guardar y confirmar.

Si falla cualquier inserción, se hace rollback y no quedan productos huérfanos. La prueba de integración lo verifica forzando una FK inválida después de insertar el producto.

---

## 5. Unicidad del código

Índices parciales en PostgreSQL:

```sql
CREATE UNIQUE INDEX ux_producto_codigo_global
ON producto (codigo)
WHERE id_organizacion_creadora IS NULL;

CREATE UNIQUE INDEX ux_producto_codigo_organizacion
ON producto (id_organizacion_creadora, codigo)
WHERE id_organizacion_creadora IS NOT NULL;
```

- La aplicación comprueba duplicados para la organización autenticada.
- `23505` se traduce a `409 Conflict`.
- Un global y un privado pueden compartir código; dos privados de organizaciones distintas también.
- La creación de globales no está expuesta; los índices ya la protegen para el futuro.

---

## 6. Autorización y organización

- `ProductosController` usa `[Authorize(Policy = "Organizacion")]`.
- La organización se obtiene de `IUsuarioContext.OrganizacionId` en Application.
- El token de plataforma recibe `403`.
- No se exige `tienda_id`; los endpoints funcionan con tokens de organización sin ese claim.
- No se acepta `organizacion_id` ni `id_organizacion_creadora` desde el body.

---

## 7. Migración

`20261020135739_AddDisenoLuna` incluye:

- `diseno_luna` y su índice `ux_diseno_luna_nombre_lower`.
- `producto` y sus índices parciales.
- `organizacion_producto` y sus FKs/índices.
- `atributo_luna`, `atributo_montura`, `atributo_lente_contacto`.

La migración se llama `AddDisenoLuna` porque se generó al modelar el catálogo prerrequisito y el agregado Producto en el mismo cambio; incluye ambas partes.

`20261021151622_AddDimensionesMontura` agrega las tres columnas nullable a `atributo_montura`:

- `horizontal integer NULL`
- `puente integer NULL`
- `longitud integer NULL`

No elimina ni modifica columnas existentes ni datos.

Ambas migraciones se aplicaron **solo en `optica_test`**. `optica` no fue modificada.

---

## 8. Pruebas

### Dominio

- `ProductoTests`, `OrganizacionProductoTests`, `AtributoLunaTests`, `AtributoMonturaTests`, `AtributoLenteContactoTests`, `DisenoLunaTests`.

### Aplicación

`ProductoServiceTests`:

- Registro de luna, montura, lente de contacto y accesorio.
- Familia inexistente/inactiva.
- Laboratorio/proveedor.
- Catálogos de luna, montura y tipo de uso inexistentes/inactivos.
- Código duplicado en la organización y permitido en otra.
- Organización desde el contexto.
- Normalización del código.
- Rollback lógico ante fallo de una inserción.

### Integración

`ProductoEndpointsTests`:

- Los cuatro endpoints con persistencia real.
- `producto_id` compartido entre atributo y `organizacion_producto`.
- Organización de la asociación y organización creadora.
- Código duplicado `409`; mismo código en otra organización permitido.
- Familia inactiva `400`; referencia inexistente `404`.
- Token de plataforma `403`; sin token `401`.
- Funciona sin `tienda_id`.
- Atomicidad con rollback real.
- Índices parciales global/privado.

### Resultado global

- `dotnet build`: **0 advertencias, 0 errores**.
- Domain: **394** correctas.
- Application: **487** correctas.
- Integration: **398** correctas.

---

## 9. Limitaciones y fuera de alcance

- No hay CRUD, edición, activación/desactivación ni consulta de productos.
- No se crean productos globales desde endpoints de organización.
- No se implementó la asociación de un producto global existente.
- No se implementó generación automática de códigos.
- No hay inventario, movimientos, compras ni ventas.
- `diseno_luna` no tiene estado activo, según su SPEC.
- Las dimensiones de montura no incluyen `vertical` ni `diagonal`, y no se añadieron reglas de redondeo o límites.
- La migración del catálogo prerrequisito se aplicó junto con las tablas de producto; ninguna se aplicó a `optica`.
