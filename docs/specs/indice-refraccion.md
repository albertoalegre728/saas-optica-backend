# SPEC — Índice de refracción

**Proyecto:** Optica  
**Módulo:** Catálogos de productos / Lunas  
**Entidad:** `indice_refraccion`  
**Estado:** Especificación para implementación  
**Objetivo de implementación:** crear entidad, persistencia, migración y API; ejecutar pruebas contra `optica_test`. No aplicar migraciones a la base `optica`.

---

## 1. Propósito

Definir el catálogo global de índices de refracción utilizados para describir las lunas oftálmicas. El catálogo permitirá registrar, consultar, editar, desactivar y reactivar sus valores.

## 2. Entidad y campos

Crear la entidad `IndiceRefraccion` y mapearla a la tabla PostgreSQL `indice_refraccion`.

| Campo | Tipo PostgreSQL | Requerido | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria generada por la base de datos. |
| `nombre` | `varchar(45)` | Sí | Nombre o valor identificador del índice. |
| `descripcion` | `varchar(45)` | No | Descripción opcional. |
| `activo` | `boolean` | Sí | Por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | Se genera automáticamente en UTC al crear el registro y es inmutable. |

No añadir campos distintos de los definidos aquí sin justificarlo y actualizar esta especificación.

## 3. Alcance

Incluye:
- Entidad de dominio y configuración de persistencia con EF Core.
- Migración de creación de la tabla e índices necesarios.
- Casos de uso para crear, consultar, listar, editar y cambiar el estado.
- Endpoints REST y DTOs.
- Pruebas de dominio, aplicación e integración.

No incluye:
- Inventario, compras, ventas ni recetas de lunas.
- Asociación con productos; se documenta únicamente la relación futura.
- Eliminación física desde la API.

## 4. Catálogo global

`indice_refraccion` es un catálogo global compartido por las organizaciones.

- No añadir `organizacion_id`.
- No añadir `id_organizacion_creadora`.
- Los registros no pertenecen a una óptica concreta.
- La autorización debe reutilizar el mecanismo existente del proyecto, sin crear roles o claims nuevos para esta tarea.

## 5. Identificador

`id` será entero, clave primaria y generado por la base de datos. No se permite modificarlo después de crear el registro.

## 6. Nombre

`nombre` es obligatorio, con longitud máxima de 45 caracteres.

Reglas:
- Recortar espacios al inicio y al final.
- Rechazar valores vacíos después del recorte.
- Rechazar valores que superen 45 caracteres.
- No cambiar automáticamente el significado ni el formato del valor introducido.
- La comparación para unicidad será insensible a mayúsculas y minúsculas.

## 7. Descripción

`descripcion` es opcional y admite `NULL`. Si se proporciona, debe tener como máximo 45 caracteres. Recortar espacios al inicio y al final; si queda vacía, normalizarla a `NULL`.

## 8. Estado activo

`activo` será `boolean NOT NULL DEFAULT true`.

- Un registro nuevo se crea activo.
- La edición ordinaria no permite cambiar `activo`; usar la operación específica de activación/desactivación.
- La desactivación es lógica, no elimina el registro.
- Los registros inactivos pueden consultarse y reactivarse.
- No se permite crear productos o nuevas asociaciones que referencien un índice inactivo. La validación de esa regla deberá implementarse cuando se desarrolle el caso de uso que establezca la asociación.

## 9. Fecha de creación

`fecha_creacion` será `timestamptz NOT NULL`.

- Se asigna automáticamente al crear el registro, utilizando la convención UTC del proyecto.
- No debe ser proporcionada ni modificada por el cliente.
- Las operaciones de edición, activación y desactivación deben conservar el valor original.

## 10. Normalización

Antes de validar o persistir:
- Aplicar `Trim()` a `nombre`.
- Aplicar `Trim()` a `descripcion` cuando no sea `NULL`.
- Convertir descripción vacía en `NULL`.
- No aplicar conversiones de mayúsculas/minúsculas al valor almacenado; la insensibilidad a mayúsculas se aplica únicamente a la unicidad.

## 11. Unicidad

No puede haber dos registros cuyo `nombre` sea igual sin distinguir mayúsculas y minúsculas, incluso si alguno está inactivo.

Implementar un índice único funcional en PostgreSQL equivalente a `lower(nombre)`, siguiendo el patrón de `familia`.

- Comprobar duplicados también en la capa de aplicación para devolver un error comprensible.
- La base de datos es la garantía definitiva ante solicitudes concurrentes.
- Traducir la violación de unicidad PostgreSQL (`23505`) al conflicto HTTP `409`.
- No permitir reutilizar el nombre de un registro inactivo.

## 12. Crear

Endpoint: `POST /api/indices-refraccion`.

El cliente envía `nombre` y, opcionalmente, `descripcion`. El servidor establece `activo = true` y `fecha_creacion` automáticamente.

Respuestas:
- `201 Created` con el DTO del registro creado.
- `400 Bad Request` para datos inválidos.
- `409 Conflict` si el nombre ya existe.

No aceptar `id`, `activo` ni `fecha_creacion` en el DTO de creación.

## 13. Obtener por ID

Endpoint: `GET /api/indices-refraccion/{id}`.

- Devolver el registro tanto si está activo como si está inactivo.
- `200 OK` si existe.
- `404 Not Found` si no existe o el identificador no es válido.

## 14. Listar

Endpoint: `GET /api/indices-refraccion`.

- Sin parámetro `activo`, devolver todos los registros, activos e inactivos.
- `?activo=true`, devolver solo activos.
- `?activo=false`, devolver solo inactivos.
- Ordenar por `nombre` ascendente y, como segundo criterio, por `id` ascendente.
- No introducir paginación si el patrón existente de catálogos no la utiliza.

## 15. Editar

Endpoint: `PUT /api/indices-refraccion/{id}`.

- Permitir modificar `nombre` y `descripcion`.
- Aplicar las mismas reglas de normalización y validación de creación.
- No permitir cambiar `id`, `activo` ni `fecha_creacion`.
- Si el registro no existe, devolver `404`.
- Si el nuevo nombre entra en conflicto con otro registro, devolver `409`.
- Mantener el estado activo/inactivo existente.

## 16. Desactivar y reactivar

Utilizar endpoints explícitos y coherentes con los patrones del proyecto. Si no existe una convención previa, implementar:

- `PATCH /api/indices-refraccion/{id}/desactivar`
- `PATCH /api/indices-refraccion/{id}/activar`

Comportamiento:
- `200 OK` con el DTO actualizado si el registro existe.
- `404 Not Found` si no existe.
- La operación debe ser idempotente: repetirla deja el registro en el estado solicitado.
- No cambiar `fecha_creacion`.

## 17. Eliminación física

No exponer endpoint para eliminar físicamente registros. El catálogo conserva sus registros mediante desactivación lógica.

## 18. API y convenciones HTTP

Seguir las convenciones actuales de `Optica.Api` para Minimal API, serialización, respuestas de error y agrupación de rutas. Las rutas anteriores son la propuesta funcional; ajustar únicamente si el proyecto ya tiene una convención equivalente establecida.

## 19. Autorización

Reutilizar la política o mecanismo de autorización existente en el proyecto. No introducir roles, claims, políticas ni sistemas de permisos nuevos como parte de esta especificación.

Si el proyecto solo utiliza `[Authorize]` o autenticación general, documentar esa limitación: esta especificación no define permisos diferenciados para administrar catálogos globales.

## 20. DTOs

Crear DTOs separados para entrada y salida.

**Crear**
- `nombre`
- `descripcion` opcional

**Actualizar**
- `nombre`
- `descripcion` opcional

**Respuesta**
- `id`
- `nombre`
- `descripcion`
- `activo`
- `fechaCreacion`

No exponer entidades EF Core directamente desde la API. No aceptar en solicitudes `id`, `activo` ni fecha de creación.

## 21. Validaciones

- `nombre` obligatorio después de aplicar `Trim()`.
- `nombre` máximo 45 caracteres.
- `descripcion` nullable, máximo 45 caracteres si se proporciona.
- Rechazar identificadores inválidos.
- Verificar unicidad sin distinguir mayúsculas/minúsculas.
- La validación de referencia a un índice activo se implementará en el caso de uso que cree la relación con el producto.
- Mantener los mensajes y el formato de errores coherentes con el resto de la API.

## 22. Persistencia

- Usar EF Core y PostgreSQL, con el proveedor Npgsql ya establecido.
- Configurar longitudes, nulabilidad, clave primaria, valor por defecto e índice único explícitamente.
- Seguir el patrón de `Familia` y los catálogos implementados en el proyecto.
- No introducir Dapper para este CRUD.

## 23. EF Core y migración

Crear una migración con nombre coherente, por ejemplo `AddIndiceRefraccion`.

La migración debe crear `indice_refraccion` con los campos y restricciones especificados, incluido el índice único funcional sobre `lower(nombre)`.

**Restricción de ejecución:** crear la migración y verificarla mediante pruebas contra `optica_test`. No ejecutar `database update` ni aplicar la migración a la base de datos `optica`.

## 24. Arquitectura

Respetar la arquitectura existente:
- `Optica.Domain`: entidad y reglas propias del dominio.
- `Optica.Application`: casos de uso, contratos, validaciones y DTOs internos según el patrón del proyecto.
- `Optica.Infrastructure`: configuración EF Core, repositorios y persistencia.
- `Optica.Api`: endpoints y DTOs HTTP según las convenciones existentes.
- Pruebas en los proyectos de test ya creados.

No crear capas, proyectos ni abstracciones innecesarias. Reutilizar patrones existentes.

## 25. Errores

Usar el mecanismo de errores existente y mantener respuestas consistentes:
- `400`: validación fallida.
- `401/403`: según el comportamiento de autenticación/autorización existente.
- `404`: registro inexistente.
- `409`: nombre duplicado, incluida la violación concurrente de unicidad.
- `500`: error inesperado, sin exponer detalles internos.

## 26. Pruebas de dominio

Cubrir al menos:
- Creación con nombre válido.
- Rechazo de nombre vacío o compuesto solo por espacios.
- Rechazo de nombre superior a 45 caracteres.
- Descripción nula y descripción válida.
- Normalización de espacios.
- Activación y desactivación sin alterar `fecha_creacion`.
- Inmutabilidad de `id` y `fecha_creacion` conforme al diseño de la entidad.

## 27. Pruebas de aplicación

Cubrir al menos:
- Crear registro válido.
- Rechazar nombre duplicado sin distinguir mayúsculas/minúsculas.
- Listar todos, solo activos y solo inactivos.
- Obtener por ID existente e inexistente.
- Editar manteniendo el estado y la fecha de creación.
- Desactivar y reactivar, incluyendo repetición idempotente.
- Convertir conflictos de persistencia en el error de aplicación correspondiente.

## 28. Pruebas de integración

Cubrir al menos:
- Creación y lectura contra PostgreSQL de pruebas.
- Persistencia de `activo` y `fecha_creacion`.
- Índice único `lower(nombre)` (por ejemplo, `Índice 1` y `índice 1` deben entrar en conflicto; no depender de reglas lingüísticas más complejas que la comparación de PostgreSQL).
- Respuesta `409` ante duplicados.
- Filtro de activos/inactivos.
- Actualización y conservación de `fecha_creacion`.
- Comprobar que la migración se puede aplicar en `optica_test`.

No utilizar la base de datos real `optica` para estas pruebas.

## 29. Fuera de alcance

- Relación efectiva con `producto`/`atributo_luna`.
- Gestión de recetas o graduaciones.
- Inventario, compras, ventas y movimientos.
- Búsqueda de equivalencias entre índices de refracción.
- Permisos diferenciados de administración global.

## 30. Criterios de aceptación

- CRUD y cambio de estado funcionan según esta especificación.
- `nombre` es único sin distinguir mayúsculas/minúsculas, incluso en registros inactivos.
- Los campos `activo` y `fecha_creacion` están presentes y tienen los valores por defecto/reglas especificados.
- Las pruebas de dominio, aplicación e integración pasan.
- `dotnet build` finaliza sin errores.
- La migración se crea y prueba en `optica_test`, sin aplicarse a `optica`.
- Se documentan los cambios, pruebas ejecutadas y cualquier desviación respecto a esta especificación.

## 31. Instrucciones para el agente

1. Antes de modificar, inspeccionar la entidad `Familia`, su configuración EF Core, casos de uso, endpoints, manejo de errores y pruebas.
2. Reutilizar los patrones existentes sin copiar código innecesario ni crear una arquitectura paralela.
3. Verificar el esquema y los nombres reales usados en el proyecto.
4. Crear la migración sin aplicarla a `optica`.
5. Ejecutar pruebas unitarias, de aplicación e integración utilizando `optica_test`.
6. Ejecutar `dotnet build` y reportar resultados reales.
7. No modificar datos ni esquema de `optica`.
8. No implementar relaciones de productos en esta tarea.
9. Informar archivos creados/modificados, nombre de migración, pruebas ejecutadas y cualquier punto que requiera decisión.

## 32. Relación futura

La futura entidad de atributos de luna podrá referenciar este catálogo mediante una FK. El nombre exacto de la columna deberá alinearse con el modelo final de `atributo_luna` y las convenciones de nombres existentes. La asociación futura deberá validar que el índice de refracción esté activo al crear o modificar la relación.
