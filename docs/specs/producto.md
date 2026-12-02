# SPEC — Producto

> **Nota de implementación (2026-10-20).** El módulo Producto (luna, montura, lente de contacto y accesorio) fue implementado con el catálogo prerrequisito `diseno_luna` (ver `docs/specs/disenio-luna.md`) y la migración `20261020135739_AddDisenoLuna`, aplicada únicamente en `optica_test`. La extensión dimensional de `AtributoMontura` (`horizontal`, `puente`, `longitud`) fue implementada como `int?` / `integer` nullable mediante la migración `20261021151622_AddDimensionesMontura`. Detalles en `docs/analisis/producto.md`.

## 1. Propósito

`Producto` representa un artículo del catálogo comercial de Optica. El catálogo admite productos globales, compartidos entre organizaciones, y productos privados creados por una organización.

El registro de un producto se realiza mediante uno de los cuatro casos de uso especializados:

- Registrar luna.
- Registrar montura.
- Registrar lente de contacto.
- Registrar accesorio.

Cada caso de uso crea el registro principal en `producto`, la asociación comercial en `organizacion_producto` y, cuando corresponda, el registro de atributos especializados. Estas inserciones deben formar una única operación transaccional.

Este SPEC cubre únicamente la creación de productos mediante los cuatro endpoints indicados. No define un CRUD completo ni funcionalidades futuras que no hayan sido acordadas.

## 2. Entidades y tablas

### 2.1 Producto

```text
producto
├── id
├── codigo
├── descripcion
├── familia_id
├── laboratorio_id
├── id_organizacion_creadora
├── activo
└── fecha_creacion
```

Descripción de los campos:

- `id`: identificador del producto, generado por PostgreSQL.
- `codigo`: código del producto. Puede ser ingresado por el usuario o generado mediante una funcionalidad del backend solicitada desde el frontend.
- `descripcion`: descripción del producto.
- `familia_id`: referencia a la familia del producto.
- `laboratorio_id`: referencia opcional al laboratorio asociado. El campo puede ser `NULL`.
- `id_organizacion_creadora`: `NULL` identifica un producto global; un valor identifica un producto privado creado por una organización.
- `activo`: estado del producto.
- `fecha_creacion`: fecha de creación.

El `id` y `fecha_creacion` no deben ser proporcionados por el cliente al crear un producto. `activo` se inicializa según la convención existente del proyecto; no se agrega un campo para que el cliente controle este valor en el DTO de creación.

### 2.2 OrganizacionProducto

```text
organizacion_producto
├── id
├── organizacion_id
├── producto_id
├── precio_compra
├── precio_venta
└── maneja_inventario
```

Esta tabla relaciona un producto con una organización y almacena los valores comerciales propios de esa organización.

- `id`: identificador de la asociación.
- `organizacion_id`: organización a la que se asocia el producto.
- `producto_id`: referencia al producto creado o al producto existente que se asocia.
- `precio_compra`: precio de compra registrado para la organización.
- `precio_venta`: precio de venta registrado para la organización.
- `maneja_inventario`: indica si la organización maneja inventario para el producto.

En los cuatro endpoints de creación definidos en este SPEC, el producto se crea y se asocia a la organización en la misma operación.

### 2.3 AtributoLuna

```text
atributo_luna
├── id
├── producto_id
├── focalidad_id
├── diseno_luna_id
├── tecologia_id
├── material_id
├── indice_refraccion_id
└── tratamiento_id
```

Contiene los atributos específicos de una luna. `producto_id` referencia al producto creado en la misma transacción.

### 2.4 AtributoMontura

```text
atributo_montura
├── id
├── producto_id
├── modelo_id
├── diseno_id
├── color
├── genero
├── horizontal
├── puente
└── longitud
```

Contiene los atributos específicos de una montura. `producto_id` referencia al producto creado en la misma transacción.

En la entidad de dominio `AtributoMontura`, las nuevas columnas se representan con las propiedades `Horizontal`, `Puente` y `Longitud`, todas numéricas y anulables. No se modifican ni eliminan `ModeloId`, `DisenoId`, `Color` ni `Genero`.

`horizontal`, `puente` y `longitud` son medidas dimensionales opcionales, expresadas en milímetros:

| Columna | Tipo conceptual | Nullable | Unidad |
|---|---|---:|---|
| `horizontal` | Numérico | Sí | Milímetros |
| `puente` | Numérico | Sí | Milímetros |
| `longitud` | Numérico | Sí | Milímetros |

Reglas:

- Si el fabricante no proporciona una medida, el valor se almacena como `NULL`.
- No se utiliza `0` para representar una medida desconocida.
- No se definen límites mínimos, máximos, redondeos ni restricciones adicionales en este SPEC.
- El tipo numérico físico concreto se definirá en la implementación siguiendo las convenciones del proyecto y la compatibilidad con PostgreSQL.

Ejemplo de marcado de fábrica: `53 □ 18 - 143` corresponde a `horizontal = 53`, `puente = 18` y `longitud = 143`.

### 2.5 AtributoLenteContacto

```text
atributo_lente_contacto
├── id
├── producto_id
└── tipo_uso_id
```

Contiene los atributos específicos de un lente de contacto. `producto_id` referencia al producto creado en la misma transacción.

### 2.6 Accesorios

Los accesorios utilizan `producto` y `organizacion_producto`. En esta iteración no se define una tabla de atributos especializada para accesorios.

## 3. Tipos de producto y operaciones

Los cuatro casos de uso disponibles son:

| Tipo | Endpoint | Tabla especializada |
|---|---|---|
| Luna | `POST /api/productos/lunas` | `atributo_luna` |
| Montura | `POST /api/productos/monturas` | `atributo_montura` |
| Lente de contacto | `POST /api/productos/lentes-contacto` | `atributo_lente_contacto` |
| Accesorio | `POST /api/productos/accesorios` | Ninguna |

Cada endpoint tiene un DTO específico. No se implementa un único endpoint genérico que acepte cualquier conjunto de atributos.

## 4. Relación con la organización

La plataforma es multi-tenant. Las operaciones de creación de productos se realizan en el contexto de la organización autenticada.

La organización efectiva debe obtenerse desde `IUsuarioContext.OrganizacionId`, que procede del JWT validado.

- `organizacion_producto.organizacion_id` debe derivarse del contexto autenticado.
- Para crear un producto privado, `producto.id_organizacion_creadora` debe derivarse del contexto autenticado.
- El backend no debe confiar en un `organizacion_id` enviado en el body.
- El backend no debe permitir que una organización ordinaria se atribuya la creación de un producto global enviando `id_organizacion_creadora = NULL`.
- La creación de productos globales debe corresponder a un flujo autorizado de plataforma. Ese flujo no forma parte de los cuatro endpoints de organización definidos aquí.
- `tienda_id` no interviene en el registro de productos, porque el catálogo y la asociación comercial definidos en este SPEC operan a nivel de organización.

## 5. Producto global y producto privado

Se distinguen dos clases de producto mediante `id_organizacion_creadora`:

### 5.1 Producto global

`id_organizacion_creadora = NULL`.

Un producto global pertenece al catálogo compartido. Una organización que quiera utilizar un producto global existente debe asociarlo mediante `organizacion_producto`, sin crear una copia del registro global.

La creación de productos globales no está incluida en los cuatro endpoints de organización de este SPEC.

### 5.2 Producto privado

`id_organizacion_creadora` contiene el ID de la organización creadora.

El producto privado pertenece al catálogo de esa organización. Su organización creadora debe derivarse del contexto autenticado y no del body enviado por el cliente.

## 6. Código del producto

El campo `codigo` puede ser ingresado manualmente por el usuario o generado mediante una funcionalidad solicitada desde el frontend.

El frontend tendrá un campo para digitar el código y un botón para solicitar su generación. La generación automática debe realizarse en el backend o mediante un mecanismo backend autorizado; no debe depender únicamente de generar una cadena en el frontend.

La forma exacta del código generado y el endpoint específico para generarlo no se definen en esta iteración. La generación automática no debe asumirse como parte de los cuatro endpoints de creación si el proyecto no cuenta todavía con un contrato acordado para ella.

### 6.1 Unicidad del código

La validación depende de `producto.id_organizacion_creadora`, no de si el código fue escrito manualmente o generado automáticamente.

- Para productos globales (`id_organizacion_creadora IS NULL`), `codigo` es único entre productos globales.
- Para productos privados, la combinación de organización creadora y código es única.
- Dos productos privados de organizaciones diferentes pueden compartir el mismo código.
- Un producto global y uno privado pueden compartir el mismo código.
- Dos productos globales no pueden compartir el mismo código.
- Dos productos privados de una misma organización no pueden compartir el mismo código.

La base de datos debe garantizar estas reglas mediante los índices únicos parciales acordados:

```sql
CREATE UNIQUE INDEX ux_producto_codigo_global
ON producto (codigo)
WHERE id_organizacion_creadora IS NULL;

CREATE UNIQUE INDEX ux_producto_codigo_organizacion
ON producto (id_organizacion_creadora, codigo)
WHERE id_organizacion_creadora IS NOT NULL;
```

La aplicación debe traducir una colisión de unicidad a `409 Conflict`, sin exponer detalles internos de PostgreSQL.

## 7. Id

- Lo genera PostgreSQL.
- No lo proporciona el cliente al crear el producto.
- No se modifica en la operación de creación.
- El valor generado se utiliza como `producto_id` en las tablas relacionadas.

## 8. Descripcion

`descripcion` es un dato del producto que proporciona el cliente.

El SPEC no agrega reglas de formato o longitud distintas de las restricciones que ya existan en el modelo y en la base de datos. La implementación debe respetar el tipo y las restricciones ya definidos por el proyecto.

## 9. FamiliaId

`familia_id` identifica la familia a la que pertenece el producto.

- Debe corresponder a una familia existente.
- La familia debe estar activa para permitir la creación del producto.
- No se agrega un campo `tipo_producto_id`.
- No se exige una clasificación adicional de familia por tipo de producto en esta iteración.

Si la familia no existe o no está activa, la creación debe rechazarse con un error de validación o de recurso no disponible coherente con las convenciones de la API.

## 10. LaboratorioId

`laboratorio_id` se utiliza en la creación de lunas y puede ser `NULL`.

Cuando se proporciona, debe corresponder a un laboratorio válido según el modelo existente. La validación debe respetar la relación existente entre `laboratorio` y `proveedor`.

No se establece que `laboratorio_id` sea obligatorio para monturas, lentes de contacto o accesorios. Esos endpoints no lo incluyen en sus DTOs de creación en esta iteración.

## 11. Atributos de luna

El endpoint de lunas recibe los siguientes atributos:

- `focalidad_id`
- `diseno_luna_id`
- `tecologia_id`
- `material_id`
- `indice_refraccion_id`
- `tratamiento_id`

Estos valores se guardan en `atributo_luna`, asociados mediante el `producto_id` generado.

Las referencias a catálogos deben validarse según las entidades y especificaciones de catálogo existentes. No se deben inventar reglas de compatibilidad adicionales que no estén definidas en los SPEC correspondientes.

## 12. Atributos de montura

El endpoint de monturas recibe:

- `modelo_id`
- `diseno_id`
- `color`
- `genero`
- `horizontal` (opcional, milímetros)
- `puente` (opcional, milímetros)
- `longitud` (opcional, milímetros)

Estos valores se guardan en `atributo_montura`, asociados mediante el `producto_id` generado.

Las tres medidas dimensionales son opcionales e independientes entre sí:

- Se pueden enviar las tres.
- Se pueden enviar solo una o dos.
- Se pueden omitir todas.
- Se puede enviar `null` explícito en cualquiera de ellas.

Cuando una medida se omite o se envía como `null`, se persiste como `NULL`. No se transforma a `0`.

Las referencias a catálogos deben validarse según el modelo existente y las especificaciones de catálogo disponibles. No se agregan reglas de negocio adicionales para `color`, `genero` ni las medidas dimensionales en esta iteración, más allá de los tipos y restricciones existentes.

## 13. Atributos de lente de contacto

El endpoint de lentes de contacto recibe:

- `tipo_uso_id`

El valor se guarda en `atributo_lente_contacto`, asociado mediante el `producto_id` generado.

`tipo_uso_id` debe validarse contra el catálogo existente de tipos de uso, respetando su estado y las reglas definidas en el SPEC del catálogo.

## 14. Accesorios

El endpoint de accesorios no crea una tabla especializada de atributos.

La operación crea:

1. Un registro en `producto`.
2. Un registro en `organizacion_producto`.

No se debe crear una tabla de atributos para accesorios como parte de este SPEC.

## 15. PrecioCompra y PrecioVenta

`precio_compra` y `precio_venta` pertenecen a `organizacion_producto`, porque son valores comerciales de la organización asociada y no atributos globales del producto.

El cliente los proporciona en la solicitud de creación. La implementación debe respetar los tipos de datos, precisión y restricciones que ya existan en el modelo y en PostgreSQL.

No se agregan en esta iteración reglas comerciales adicionales, como márgenes mínimos, listas de precios o restricciones de variación entre compra y venta.

## 16. ManejaInventario

`maneja_inventario` pertenece a `organizacion_producto`.

El cliente proporciona este valor en el body. Indica si la organización controla inventario para ese producto.

La implementación debe respetar el tipo y valor por defecto definidos en el modelo actual. No se incluye la implementación de movimientos, existencias, kardex ni otras operaciones de inventario.

## 17. Activo

`activo` pertenece a `producto` y no forma parte del DTO de creación.

El comportamiento inicial debe seguir la convención existente del dominio y la base de datos. Este SPEC no define endpoints para activar, desactivar o reactivar productos.

## 18. FechaCreacion

`fecha_creacion` se genera en el backend o por la base de datos conforme a la convención existente del proyecto.

- No debe ser proporcionada por el cliente.
- No forma parte del DTO de creación.
- No se permite que el cliente controle la fecha de creación.

## 19. Contratos JSON de creación

Los nombres mostrados son los nombres conceptuales del contrato. La implementación debe seguir la convención de serialización JSON ya configurada en la API y mantener consistencia con los DTOs existentes.

### 19.1 Registrar luna

`POST /api/productos/lunas`

```json
{
  "codigo": "LUNA-001",
  "descripcion": "Luna oftálmica de ejemplo",
  "familia_id": 1,
  "laboratorio_id": 1,
  "focalidad_id": 1,
  "diseno_luna_id": 1,
  "tecologia_id": 1,
  "material_id": 1,
  "indice_refraccion_id": 1,
  "tratamiento_id": 1,
  "precio_compra": 50.00,
  "precio_venta": 100.00,
  "maneja_inventario": true
}
```

`id_organizacion_creadora` y `organizacion_id` no se aceptan como valores confiables del cliente: se derivan del contexto autenticado para este endpoint de organización.

### 19.2 Registrar montura

`POST /api/productos/monturas`

Con las tres medidas:

```json
{
  "codigo": "MON-TEST-001",
  "descripcion": "Montura de prueba",
  "familia_id": 1,
  "modelo_id": 1,
  "diseno_id": 1,
  "color": "Negro",
  "genero": "Unisex",
  "horizontal": 53,
  "puente": 18,
  "longitud": 143,
  "precio_compra": 40.00,
  "precio_venta": 90.00,
  "maneja_inventario": true
}
```

Sin medidas (las tres omitidas):

```json
{
  "codigo": "MON-TEST-002",
  "descripcion": "Montura sin medidas registradas",
  "familia_id": 1,
  "modelo_id": 1,
  "diseno_id": 1,
  "color": "Negro",
  "genero": "Unisex",
  "precio_compra": 40.00,
  "precio_venta": 90.00,
  "maneja_inventario": true
}
```

Con medidas parciales o `null` explícito:

```json
{
  "codigo": "MON-TEST-003",
  "descripcion": "Montura con medidas parciales",
  "familia_id": 1,
  "modelo_id": 1,
  "diseno_id": 1,
  "color": "Negro",
  "genero": "Unisex",
  "horizontal": 53,
  "puente": null,
  "longitud": 143,
  "precio_compra": 40.00,
  "precio_venta": 90.00,
  "maneja_inventario": true
}
```

### 19.3 Registrar lente de contacto

`POST /api/productos/lentes-contacto`

```json
{
  "codigo": "LC-001",
  "descripcion": "Lente de contacto de ejemplo",
  "familia_id": 1,
  "tipo_uso_id": 1,
  "precio_compra": 30.00,
  "precio_venta": 60.00,
  "maneja_inventario": true
}
```

### 19.4 Registrar accesorio

`POST /api/productos/accesorios`

```json
{
  "codigo": "ACC-001",
  "descripcion": "Accesorio de ejemplo",
  "familia_id": 1,
  "precio_compra": 5.00,
  "precio_venta": 10.00,
  "maneja_inventario": false
}
```

Los IDs y precios de estos ejemplos son ilustrativos; no representan necesariamente registros reales de una base de datos.

## 20. DTOs

Debe existir un DTO de creación independiente por endpoint:

- `RegistrarLunaDto`
- `RegistrarMonturaDto`
- `RegistrarLenteContactoDto`
- `RegistrarAccesorioDto`

Los DTOs deben contener los campos de entrada correspondientes a cada tipo de producto y los valores comerciales necesarios.

`RegistrarMonturaDto` incluye, además de los campos existentes, las propiedades dimensionales opcionales `Horizontal`, `Puente` y `Longitud` (serializadas como `horizontal`, `puente` y `longitud`), todas numéricas y anulables, en milímetros:

- `horizontal` (numérico, nullable, milímetros)
- `puente` (numérico, nullable, milímetros)
- `longitud` (numérico, nullable, milímetros)

Las tres propiedades son independientes y admiten `null`. Si se omiten, el valor persistido es `NULL`. No se incluyen `vertical` ni `diagonal`.

No deben aceptar como valores confiables del cliente:

- `id`
- `producto_id`
- `organizacion_id`
- `id_organizacion_creadora`
- `activo`
- `fecha_creacion`

`producto_id` se obtiene del producto recién creado. La organización y la organización creadora se derivan del contexto autenticado en estos endpoints de organización.

La respuesta debe usar DTOs de salida y no exponer directamente entidades de EF Core. El contrato detallado de respuesta debe seguir las convenciones actuales de la API; no se define un DTO de respuesta más amplio que el necesario para confirmar el producto creado.

## 21. Transacción

Cada endpoint debe crear todos sus registros dentro de una única transacción de base de datos.

### Luna

1. Validar datos y referencias.
2. Insertar `producto`.
3. Obtener el `producto.id` generado.
4. Insertar `atributo_luna` usando ese ID.
5. Insertar `organizacion_producto` usando ese ID y la organización autenticada.
6. Confirmar la transacción.

### Montura

1. Validar datos y referencias.
2. Insertar `producto`.
3. Obtener el `producto.id` generado.
4. Insertar `atributo_montura` usando ese ID.
5. Insertar `organizacion_producto` usando ese ID y la organización autenticada.
6. Confirmar la transacción.

### Lente de contacto

1. Validar datos y referencias.
2. Insertar `producto`.
3. Obtener el `producto.id` generado.
4. Insertar `atributo_lente_contacto` usando ese ID.
5. Insertar `organizacion_producto` usando ese ID y la organización autenticada.
6. Confirmar la transacción.

### Accesorio

1. Validar datos y referencias.
2. Insertar `producto`.
3. Obtener el `producto.id` generado.
4. Insertar `organizacion_producto` usando ese ID y la organización autenticada.
5. Confirmar la transacción.

Si cualquiera de las inserciones falla, se debe revertir la operación completa. No deben quedar productos sin su asociación comercial o sin los atributos especializados requeridos por el endpoint.

## 22. Producto global existente

Si una organización quiere utilizar un producto global existente, no debe duplicar el producto global. Debe crearse la asociación en `organizacion_producto` con el `producto_id` existente.

Ese flujo de asociación de un producto existente no es uno de los cuatro endpoints de creación definidos aquí y queda fuera de alcance, salvo que ya exista un caso de uso equivalente en el proyecto.

## 23. API y autenticación

Los cuatro endpoints requieren autenticación y la política de organización correspondiente.

Rutas:

- `POST /api/productos/lunas`
- `POST /api/productos/monturas`
- `POST /api/productos/lentes-contacto`
- `POST /api/productos/accesorios`

La organización efectiva se obtiene de `IUsuarioContext.OrganizacionId`.

- Un token de plataforma no debe utilizar estos endpoints bajo la política de organización.
- No se debe confiar en un identificador de organización enviado por el frontend.
- No se necesita `tienda_id` para crear productos.
- La operación debe conservar el aislamiento entre organizaciones.
- Los controladores deben permanecer delgados y delegar el caso de uso a Application.

## 24. Persistencia

Tablas utilizadas:

- `producto`
- `organizacion_producto`
- `atributo_luna`
- `atributo_montura`
- `atributo_lente_contacto`

La implementación debe revisar las entidades, configuraciones EF Core, claves foráneas, índices y migraciones ya existentes antes de modificarlas.

No se deben recrear tablas, índices ni relaciones que ya estén correctamente definidos. Cualquier migración necesaria debe revisarse antes de aplicarse. No aplicar migraciones a la base `optica` automáticamente; las pruebas de integración deben utilizar la base de pruebas configurada, `optica_test`.

## 25. Errores

La API debe utilizar el middleware de errores existente y el formato de error estándar del proyecto.

Casos que deben manejarse:

- Sin autenticación o token inválido: `401 Unauthorized`.
- Token autenticado con scope no autorizado: `403 Forbidden`.
- Familia inexistente o inactiva: error de recurso/validación conforme a las convenciones existentes.
- Laboratorio o referencia de catálogo inexistente o no disponible: error de recurso/validación conforme a las convenciones existentes.
- Código duplicado según las reglas de unicidad: `409 Conflict`.
- Datos de entrada inválidos: `400 Bad Request`.
- Conflictos de integridad referencial o unicidad: traducirlos a respuestas controladas, sin exponer detalles internos de PostgreSQL.

No devolver trazas, SQL ni mensajes internos de la base de datos al cliente.

## 26. Arquitectura

### Domain

Contendrá o reutilizará las entidades de dominio correspondientes a producto y sus atributos, además de las reglas de dominio que ya estén definidas.

No debe depender de:

- ASP.NET Core
- EF Core
- PostgreSQL
- HTTP
- JWT

### Application

Contendrá los DTOs, interfaces de repositorio y casos de uso/servicios para registrar cada tipo de producto. Debe utilizar `IUsuarioContext` o una abstracción ya existente para obtener la organización autenticada, sin introducir dependencias de API en el dominio.

### Infrastructure

Contendrá o reutilizará las configuraciones EF Core, repositorios, persistencia transaccional, índices y relaciones.

Debe reutilizar el `AppDbContext` y la infraestructura existente.

### API

Contendrá los endpoints/controladores correspondientes. Deben aplicar la política de autorización de organización y delegar la lógica a Application.

No duplicar lógica de transacciones, validación de catálogos ni traducción de errores entre controladores.

## 27. Tests de dominio

Agregar o adaptar pruebas según las entidades y reglas que realmente existan:

- Creación válida de producto.
- Código requerido o validación correspondiente según el modelo actual.
- Normalización del código y descripción únicamente si existe una convención ya definida.
- Identificación de producto global frente a privado.
- Reglas de unicidad representadas por las abstracciones del dominio, si corresponden.
- Creación válida de los atributos de luna, montura y lente de contacto.
- Creación de `AtributoMontura` con `horizontal`, `puente` y `longitud` informados.
- Creación de `AtributoMontura` sin ninguna de las tres medidas.
- Creación de `AtributoMontura` con solo una o dos medidas.
- Persistencia de las medidas omitidas o enviadas como `null` como `NULL`, no como `0`.
- Accesorio sin entidad especializada de atributos.

No introducir pruebas para reglas de negocio nuevas que no formen parte de este SPEC.

## 28. Tests de aplicación

Probar los cuatro casos de uso:

- Registro de luna.
- Registro de montura.
- Registro de lente de contacto.
- Registro de accesorio.
- Validación de familia.
- Validación de laboratorio cuando se proporciona.
- Validación de referencias de catálogos especializados.
- Obtención de la organización desde el contexto autenticado.
- Asociación comercial creada con la organización correcta.
- Código duplicado global.
- Código duplicado dentro de la misma organización.
- Código privado duplicado entre organizaciones diferentes.
- Código global y privado con el mismo valor.
- Reversión lógica de la operación cuando falla una inserción, usando las abstracciones de persistencia existentes.
- No aceptar organización o IDs generados proporcionados por el cliente como fuente de autoridad.
- Registro de montura con las tres medidas dimensionales.
- Registro de montura sin medidas dimensionales.
- Registro de montura con una o dos medidas.
- Persistencia de medidas omitidas o `null` como `NULL`.
- Conservación de los valores numéricos proporcionados en `atributo_montura`.

Adaptar los casos a las reglas implementadas y a las convenciones de pruebas del proyecto.

## 29. Tests de integración

Utilizar PostgreSQL real a través del fixture existente. No utilizar EF Core InMemory como sustituto de las pruebas de integración.

Probar:

- Los cuatro endpoints responden correctamente ante solicitudes válidas.
- Los registros quedan persistidos en las tablas correspondientes.
- El `producto_id` generado se comparte correctamente con la tabla de atributos y `organizacion_producto`.
- Las tres medidas de montura se persisten correctamente cuando se proporcionan.
- Las medidas omitidas o enviadas como `null` quedan en `NULL`.
- Se permiten monturas con las tres medidas, con una o dos, y sin ninguna.
- La operación es atómica cuando falla una inserción.
- Las referencias inexistentes se rechazan.
- Las reglas de unicidad del código se aplican en PostgreSQL.
- La organización de `organizacion_producto` proviene del contexto autenticado.
- El producto privado queda asociado a la organización autenticada.
- Los endpoints rechazan tokens de plataforma.
- Los endpoints rechazan solicitudes sin autenticación.
- Los endpoints de productos funcionan sin exigir el claim `tienda_id`.
- No se exponen entidades internas ni detalles sensibles de PostgreSQL.

Todas las pruebas de integración deben ejecutarse en `optica_test` o en la base de pruebas definida por el fixture. No aplicar migraciones ni ejecutar pruebas destructivas contra `optica`.

## 30. Fuera de alcance

No implementar en esta iteración, salvo que ya exista y sea indispensable para integrar los casos de uso:

- CRUD completo de productos.
- Edición o desactivación de productos.
- Selector o cambio de tienda.
- Inventario, movimientos, existencias o kardex.
- Compras, órdenes y ventas.
- Asociación de productos globales existentes mediante un flujo nuevo.
- Creación de productos globales desde endpoints de organización.
- Reglas comerciales adicionales para precios.
- Reglas adicionales de compatibilidad entre familia y tipo de producto.
- Una tabla de atributos para accesorios.
- Generación automática de códigos con formato nuevo no acordado.
- Atributos dimensionales adicionales distintos de `horizontal`, `puente` y `longitud`, incluidos `vertical` y `diagonal`.
- Reglas de redondeo, límites mínimos o máximos, o conversiones de unidades para las medidas.
- Nuevos campos o tablas que no estén incluidos en este SPEC.

## 31. Criterios de aceptación

1. Existen los cuatro endpoints de creación especificados.
2. Cada endpoint utiliza un DTO específico.
3. Cada endpoint crea el registro principal en `producto`.
4. Luna crea sus atributos en `atributo_luna`.
5. Montura crea sus atributos en `atributo_montura`, incluyendo `horizontal`, `puente` y `longitud` cuando se proporcionen.
   - `horizontal`, `puente` y `longitud` son opcionales y admiten `NULL`.
   - No se usa `0` para representar una medida desconocida.
   - Se permiten las tres medidas, una o dos, o ninguna.
   - Las medidas omitidas o enviadas como `null` se persisten como `NULL`.
6. Lente de contacto crea sus atributos en `atributo_lente_contacto`.
7. Accesorio no crea una tabla especializada de atributos.
8. Cada operación crea la asociación en `organizacion_producto`.
9. `producto_id` se genera en PostgreSQL y se reutiliza en los registros relacionados.
10. Cada operación se ejecuta en una única transacción.
11. Un fallo revierte todos los registros de esa operación.
12. La organización se obtiene del contexto autenticado.
13. La creación privada no confía en `id_organizacion_creadora` enviado por el cliente.
14. Los endpoints de organización no permiten crear productos globales.
15. El código puede ingresarse manualmente.
16. La generación automática de código no se considera definida hasta acordar su formato y contrato.
17. Se respetan las reglas de unicidad global y por organización del código.
18. Familia y referencias de catálogos se validan según este SPEC y los SPEC existentes.
19. Los endpoints requieren autenticación y política de organización.
20. No se requiere `tienda_id` para crear productos.
21. Los errores son controlados y no exponen detalles internos.
22. Las pruebas de dominio pasan.
23. Las pruebas de aplicación pasan.
24. Las pruebas de integración contra PostgreSQL real pasan.
25. `dotnet build` finaliza sin errores ni advertencias.
26. No se aplican migraciones a `optica` automáticamente.
27. No se implementan funcionalidades fuera del alcance definido.

## 32. Instrucciones para la implementación

Antes de modificar código:

1. Inspeccionar el estado actual de las entidades, tablas, configuraciones EF Core, índices, migraciones, DTOs, repositorios, servicios y controladores.
2. Revisar los SPEC de catálogos referenciados, incluyendo familia, laboratorio, focalidad, diseño de luna, tecnología, material, índice de refracción, tratamiento, modelo, diseño de montura y tipo de uso.
3. Reutilizar lo que ya existe y evitar duplicar entidades, índices, validaciones o servicios.
4. No asumir que una tabla o regla falta sin comprobar el código y las migraciones existentes.
5. No inventar reglas de negocio adicionales. Si una decisión indispensable no está especificada, documentarla y solicitar confirmación en lugar de tomar una decisión silenciosa.
6. Implementar los cuatro casos de uso dentro de la arquitectura existente.
7. Revisar el SQL de cualquier migración generada antes de aplicarla.
8. Ejecutar `dotnet build` y las suites de pruebas de dominio, aplicación e integración.
9. Confirmar expresamente que las pruebas de integración utilizaron la base de pruebas y que `optica` no fue modificada.
10. Entregar un resumen de archivos creados/modificados, migraciones, pruebas ejecutadas y resultados.

El objetivo es implementar únicamente lo definido en este SPEC, siguiendo las convenciones del proyecto Optica y preservando las decisiones arquitectónicas ya confirmadas.
