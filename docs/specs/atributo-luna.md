# SPEC — Atributos de luna

**Proyecto:** Optica  
**Módulo:** Productos / Atributos de luna  
**Entidad:** `AtributoLuna`  
**Tabla PostgreSQL:** `atributo_luna`  
**Estado:** Especificación para implementación  
**Objetivo:** implementar entidad, persistencia, migración, casos de uso y API; ejecutar pruebas contra `optica_test`. No aplicar migraciones a la base `optica`.

---

## 1. Propósito

Definir los atributos ópticos que caracterizan un producto de tipo luna. Cada producto representa una combinación comercial concreta del catálogo; esta tabla relaciona ese producto con sus características técnicas: focalidad, diseño, tecnología, material, índice de refracción y tratamiento.

El catálogo no debe obligar al vendedor a construir combinaciones de atributos durante la venta. La combinación comercial ya debe estar representada por un producto registrado.

## 2. Entidad y campos

Crear la entidad de dominio `AtributoLuna` y mapearla a la tabla PostgreSQL `atributo_luna`.

| Campo | Tipo PostgreSQL | Requerido | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria generada por la base de datos. |
| `producto_id` | `integer` | Sí | FK a `producto.id`; cada producto tendrá como máximo un registro de atributos de luna. |
| `focalidad_id` | `integer` | Sí | FK a `focalidad_luna.id`. |
| `disenio_luna_id` | `integer` | Sí | FK a `diseno_luna.id`. Se conserva el nombre de columna solicitado, aunque la tabla se denomine `diseno_luna`. |
| `tecnologia_id` | `integer` | Sí | FK a `tecnologia_luna.id`. |
| `material_id` | `integer` | Sí | FK a `material_luna.id`. |
| `indice_refraccion_id` | `integer` | Sí | FK a `indice_refraccion.id`. |
| `tratamiento_id` | `integer` | Sí | FK a `tratamiento_luna.id`. Se normaliza la errata `trataimento_id` a `tratamiento_id`. |
| `activo` | `boolean` | Sí | `NOT NULL`, por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | `NOT NULL`, generada automáticamente al crear el registro e inmutable. |

Todos los identificadores foráneos son obligatorios. No usar `NULL` para representar un atributo desconocido; si el negocio necesita atributos opcionales, debe aprobarse explícitamente antes de cambiar este contrato.

## 3. Alcance

Incluye:
- Entidad de dominio y configuración EF Core.
- Relaciones obligatorias con producto y catálogos.
- Migración y restricciones de integridad.
- Casos de uso para registrar, consultar, editar y desactivar/reactivar atributos.
- Endpoints REST y DTOs.
- Pruebas de dominio, aplicación e integración.

No incluye:
- Gestión de graduaciones o prescripciones de pacientes.
- Inventario, movimientos de stock, compras o ventas.
- Cálculo de precios o reglas de equivalencia de lunas.
- Creación automática de productos a partir de combinaciones de atributos.
- Cambios en los catálogos relacionados.

## 4. Cardinalidad con producto

La relación entre `producto` y `atributo_luna` será uno a cero/uno desde la perspectiva del producto:

- Un producto puede no tener atributos de luna si no es un producto de tipo luna.
- Un producto de tipo luna tendrá exactamente un registro de atributos.
- Cada fila de `atributo_luna` pertenece a un solo producto.
- Implementar una restricción `UNIQUE(producto_id)` para impedir más de una fila de atributos por producto.

La API debe validar que el producto al que se asocian los atributos sea de tipo luna, utilizando el campo o relación real que ya exista en el modelo de productos. No inventar un nuevo campo de tipo de producto; inspeccionar el modelo actual y documentar si no existe una forma fiable de identificarlo.

## 5. Relaciones con catálogos

Cada FK referencia el catálogo indicado:

- `focalidad_id` → `focalidad_luna.id`
- `disenio_luna_id` → `diseno_luna.id`
- `tecnologia_id` → `tecnologia_luna.id`
- `material_id` → `material_luna.id`
- `indice_refraccion_id` → `indice_refraccion.id`
- `tratamiento_id` → `tratamiento_luna.id`

Las FK deben impedir referencias a registros inexistentes. No copiar nombres de catálogos en esta tabla; los nombres se obtienen mediante las relaciones.

Antes de implementar, comprobar los nombres reales de las tablas y columnas creadas por las migraciones anteriores. Mantener los nombres de columnas de esta especificación, salvo que el proyecto ya haya consolidado una convención distinta; informar antes de cambiar nombres.

## 6. Catálogos activos

Al crear o actualizar un registro de `atributo_luna`, todos los catálogos seleccionados deben existir y estar activos. El producto asociado también debe existir y estar activo.

- No permitir asignar un catálogo inactivo en una nueva relación ni al actualizar atributos.
- Al desactivar un catálogo o producto ya referenciado, no borrar ni modificar automáticamente `atributo_luna`.
- Esta tarea no define una cascada de desactivación entre entidades.
- La política para desactivar un producto que ya tiene atributos debe seguir la regla existente del módulo de productos; si aún no está definida, documentar la limitación sin inventar reglas globales nuevas.

## 7. Identificador

`id` será un entero generado por la base de datos y no podrá modificarse después de crear el registro.

## 8. Campo producto_id

`producto_id` es obligatorio y referencia `producto.id`.

- Debe existir el producto.
- El producto debe ser de tipo luna según el modelo real del proyecto.
- El producto debe estar activo para crear o modificar su asociación.
- La unicidad de `producto_id` asegura que un producto no tenga varias combinaciones de atributos.
- No permitir cambiar `producto_id` durante una actualización ordinaria, salvo que el patrón actual del proyecto justifique expresamente esa operación. Preferir mantenerlo inmutable para evitar reasignar atributos accidentalmente a otro producto.

## 9. Campos de atributos

Los campos `focalidad_id`, `disenio_luna_id`, `tecnologia_id`, `material_id`, `indice_refraccion_id` y `tratamiento_id` son obligatorios.

Cada uno debe:
- Referenciar un registro existente en su catálogo.
- Referenciar un registro activo al crear o actualizar.
- Validarse en la capa de aplicación antes de guardar.
- Tener una FK real en PostgreSQL como garantía de integridad referencial.

No establecer restricciones adicionales de compatibilidad entre focalidad, diseño, tecnología, material, índice y tratamiento salvo que exista una regla de negocio explícita en el proyecto. No inferir incompatibilidades técnicas por cuenta propia.

## 10. Estado activo

`activo` será `boolean NOT NULL DEFAULT true`.

- Un registro nuevo se crea activo.
- La edición ordinaria de atributos no modifica `activo`.
- La desactivación es lógica y no elimina la fila.
- Los registros inactivos se pueden consultar y reactivar.
- Para reactivar, validar que el producto y todos los catálogos asociados sigan existiendo y estén activos. Si alguna referencia está inactiva, rechazar la reactivación con el error de negocio coherente con la API.

## 11. Fecha de creación

`fecha_creacion` será `timestamptz NOT NULL`.

- Se genera automáticamente al crear el registro siguiendo la convención UTC del proyecto.
- El cliente no puede enviarla ni modificarla.
- Editar, activar o desactivar los atributos no modifica la fecha original.

## 12. Unicidad e índices

Crear:
- Restricción única sobre `producto_id`.
- Índices para las FK que se utilicen en consultas, siguiendo el patrón de las migraciones del proyecto. PostgreSQL no crea automáticamente índices en todas las columnas FK.
- No crear una restricción única sobre la combinación de catálogos: dos productos comerciales distintos pueden compartir exactamente los mismos atributos.

La restricción única de `producto_id` debe traducirse a un conflicto HTTP `409` cuando se intente registrar una segunda fila para el mismo producto.

## 13. Crear atributos

Endpoint propuesto: `POST /api/atributos-luna`.

El cliente envía:
- `productoId`
- `focalidadId`
- `disenioLunaId`
- `tecnologiaId`
- `materialId`
- `indiceRefraccionId`
- `tratamientoId`

El servidor asigna `activo = true` y `fecha_creacion` automáticamente.

Validaciones:
- El producto existe, está activo y es de tipo luna.
- Todos los catálogos existen y están activos.
- El producto aún no tiene un registro en `atributo_luna`.

Respuestas:
- `201 Created` con el DTO de respuesta.
- `400 Bad Request` para identificadores inválidos o datos no válidos.
- `404 Not Found` si el producto o alguna referencia no existe.
- `409 Conflict` si el producto ya tiene atributos o existe otro conflicto de negocio.

No aceptar `id`, `activo` ni `fecha_creacion` en el DTO de creación.

## 14. Obtener por ID

Endpoint propuesto: `GET /api/atributos-luna/{id}`.

- Devolver registros activos e inactivos.
- Incluir los identificadores de las referencias.
- Se pueden incluir nombres de los catálogos en el DTO de lectura si esa es la convención existente; no almacenar esos nombres duplicados en la tabla.
- `200 OK` si existe.
- `404 Not Found` si no existe o el identificador no es válido.

## 15. Consultar por producto

Endpoint propuesto: `GET /api/atributos-luna/por-producto/{productoId}`.

- Devolver como máximo un registro, por la regla `UNIQUE(producto_id)`.
- `200 OK` si existe.
- `404 Not Found` si el producto no tiene atributos registrados.
- No crear una segunda fuente de verdad dentro de `producto`.

Antes de implementar, comprobar si ya existe una ruta equivalente y reutilizarla en lugar de duplicarla.

## 16. Listar

Endpoint propuesto: `GET /api/atributos-luna`.

- Sin parámetro `activo`, devolver registros activos e inactivos.
- `?activo=true|false` filtra por estado.
- Permitir filtro opcional por `productoId`, si coincide con los patrones actuales de API.
- Ordenar por `id` ascendente salvo que el proyecto tenga una convención de ordenamiento distinta.
- No añadir paginación si los módulos existentes no la utilizan.

## 17. Actualizar atributos

Endpoint propuesto: `PUT /api/atributos-luna/{id}`.

Permitir modificar los seis identificadores de atributos; mantener `producto_id` inmutable por defecto.

- Validar que cada catálogo de destino exista y esté activo.
- No permitir cambiar `id`, `activo` ni `fecha_creacion`.
- Devolver `404` si el registro no existe.
- Devolver `404` si una referencia no existe.
- Devolver `409` si existe un conflicto de negocio.
- Conservar el estado actual del registro.

No añadir una operación de actualización parcial si el proyecto no utiliza ese patrón.

## 18. Activar y desactivar

Seguir la convención existente. Si no existe una, implementar:

- `PATCH /api/atributos-luna/{id}/desactivar`
- `PATCH /api/atributos-luna/{id}/activar`

Las operaciones serán idempotentes y no modificarán `fecha_creacion`. Para reactivar, validar que el producto y todos los catálogos asociados estén activos.

## 19. Eliminación física

No exponer endpoint para eliminar físicamente registros de atributos. Utilizar desactivación lógica.

Configurar las FK con eliminación restrictiva (`RESTRICT` o equivalente), evitando que la eliminación de un producto o catálogo borre atributos en cascada.

## 20. Autorización

Reutilizar el mecanismo de autorización existente. No crear roles, claims ni políticas nuevas para esta tarea.

Si el proyecto solo aplica `[Authorize]` o autenticación general, documentar esa limitación. No inventar permisos por organización ni reglas de autorización que no estén implementadas.

## 21. DTOs

Definir DTOs de entrada y salida separados.

**Crear**
- `productoId`
- `focalidadId`
- `disenioLunaId`
- `tecnologiaId`
- `materialId`
- `indiceRefraccionId`
- `tratamientoId`

**Actualizar**
- `focalidadId`
- `disenioLunaId`
- `tecnologiaId`
- `materialId`
- `indiceRefraccionId`
- `tratamientoId`

**Respuesta**
- `id`
- `productoId`
- `focalidadId`
- `disenioLunaId`
- `tecnologiaId`
- `materialId`
- `indiceRefraccionId`
- `tratamientoId`
- `activo`
- `fechaCreacion`

Puede incluir nombres de catálogo como propiedades de lectura si sigue el patrón existente. No aceptar `id`, `activo` ni fecha de creación en las solicitudes.

## 22. Validaciones

- Todos los identificadores son obligatorios y válidos.
- El producto debe existir, estar activo y ser de tipo luna.
- Cada catálogo debe existir y estar activo.
- Solo puede existir una fila por `producto_id`.
- No imponer restricciones de compatibilidad no documentadas.
- Mantener errores y validaciones coherentes con la API existente.

## 23. Persistencia

- Usar EF Core y PostgreSQL con Npgsql.
- Configurar todas las relaciones mediante Fluent API, siguiendo el estilo actual.
- Configurar FK obligatorias, índices, unicidad, longitudes si aplican, valores por defecto y columnas de auditoría.
- No introducir Dapper para este módulo.
- Evitar cargar entidades relacionadas innecesariamente; seguir las convenciones de consulta existentes.

## 24. EF Core y migración

Crear una migración con nombre coherente, por ejemplo `AddAtributoLuna`.

La migración debe crear `atributo_luna` con los campos indicados, `activo`, `fecha_creacion`, las FK y la restricción única sobre `producto_id`.

**Restricción crítica:** crear la migración y probarla contra `optica_test`. No ejecutar `database update` ni aplicar la migración a la base `optica`.

Verificar que las tablas referenciadas y sus columnas existan en el modelo y en el historial de migraciones. Si hay discrepancias de nombres, informar y no crear tablas duplicadas ni modificar migraciones anteriores para ocultarlas.

## 25. Arquitectura

Respetar la arquitectura existente:
- `Optica.Domain`: entidad y reglas de dominio.
- `Optica.Application`: casos de uso, contratos y validaciones.
- `Optica.Infrastructure`: EF Core, relaciones y persistencia.
- `Optica.Api`: endpoints y DTOs HTTP.
- Proyectos de pruebas existentes.

Reutilizar patrones existentes y evitar capas o abstracciones innecesarias.

## 26. Errores

Mantener el mecanismo de errores existente:
- `400`: datos o identificadores inválidos.
- `401/403`: según autenticación/autorización existente.
- `404`: producto, catálogo o registro inexistente.
- `409`: producto ya tiene atributos o conflicto de negocio.
- `500`: error inesperado, sin exponer detalles internos.

## 27. Pruebas de dominio

Cubrir al menos:
- Creación con identificadores válidos.
- Rechazo de identificadores inválidos según las reglas de dominio.
- Estado inicial activo.
- Activación y desactivación conservando `fecha_creacion`.
- Inmutabilidad de `id` y `fecha_creacion` según el diseño.

No duplicar pruebas de integridad referencial que solo pueden garantizarse en persistencia.

## 28. Pruebas de aplicación

Cubrir al menos:
- Crear atributos para un producto de luna válido.
- Rechazar producto inexistente, inactivo o de otro tipo.
- Rechazar cada catálogo inexistente o inactivo.
- Rechazar segunda fila para el mismo producto.
- Permitir que dos productos diferentes tengan la misma combinación de atributos.
- Consultar por ID y por producto.
- Actualizar referencias válidas.
- Desactivar y reactivar de forma idempotente.
- Rechazar reactivación si alguna referencia está inactiva.
- Traducir conflictos de persistencia al error de aplicación esperado.

## 29. Pruebas de integración

Cubrir al menos:
- Crear y leer registros en PostgreSQL de pruebas.
- Verificar todas las FK.
- Verificar `UNIQUE(producto_id)`.
- Verificar que no haya cascada de eliminación.
- Verificar filtro `activo`.
- Verificar conservación de `fecha_creacion`.
- Aplicar la migración en `optica_test`.

No utilizar la base `optica` para pruebas ni aplicar allí migraciones.

## 30. Fuera de alcance

- Prescripciones y graduaciones de pacientes.
- Inventario, pedidos a laboratorio, compras, ventas y movimientos.
- Precios y descuentos.
- Cálculo de compatibilidad entre atributos.
- Generación automática de productos por combinación.
- Cambios a las tablas de catálogos relacionados.

## 31. Criterios de aceptación

- Un producto de tipo luna tiene como máximo un registro de atributos.
- Las seis referencias son obligatorias y válidas.
- No se aceptan nuevas asociaciones con producto o catálogos inactivos.
- Los catálogos pueden compartirse entre múltiples productos.
- La entidad contiene los campos indicados, además de `activo` y `fecha_creacion`.
- Pasan pruebas de dominio, aplicación e integración.
- `dotnet build` termina sin errores.
- La migración se crea y prueba en `optica_test`, sin aplicarse a `optica`.
- Se reportan archivos modificados, migración, pruebas y desviaciones.

## 32. Instrucciones para el agente

1. Inspeccionar el modelo real de `Producto` y las entidades de catálogo antes de implementar.
2. Verificar los nombres reales de las tablas y columnas referenciadas, especialmente `diseno_luna` frente a `disenio_luna_id`.
3. Confirmar cómo se identifica el tipo de producto luna; no inventar una propiedad si ya existe una.
4. Reutilizar la arquitectura, patrones de validación y manejo de errores existentes.
5. Crear la migración sin aplicarla a `optica`.
6. Ejecutar pruebas contra `optica_test` y `dotnet build`.
7. No modificar datos ni esquema de `optica`.
8. No implementar inventario, prescripciones ni reglas de compatibilidad no especificadas.
9. Informar archivos creados/modificados, migración, resultados reales y cualquier discrepancia de esquema encontrada.
