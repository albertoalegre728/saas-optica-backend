# SPEC — Tratamiento de luna

**Proyecto:** Optica  
**Módulo:** Catálogos de productos / Lunas  
**Entidad:** `tratamiento_luna`  
**Estado:** Especificación para implementación  
**Objetivo de implementación:** crear entidad, persistencia, migración y API; ejecutar pruebas contra `optica_test`. No aplicar migraciones a la base `optica`.

---

## 1. Propósito

Definir el catálogo global de tratamientos aplicables a las lunas oftálmicas. Permitirá registrar, consultar, listar, editar, desactivar y reactivar los tratamientos disponibles en el sistema.

## 2. Entidad y campos

Crear la entidad de dominio `TratamientoLuna` y mapearla a la tabla PostgreSQL `tratamiento_luna`.

| Campo | Tipo PostgreSQL | Requerido | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria generada por la base de datos. |
| `nombre` | `varchar(45)` | Sí | Nombre identificador del tratamiento. |
| `descripcion` | `varchar(45)` | No | Descripción opcional. |
| `activo` | `boolean` | Sí | Por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | Generada automáticamente al crear el registro; inmutable. |

No añadir campos distintos de los definidos aquí sin justificarlo y actualizar esta especificación.

## 3. Alcance

Incluye:
- Entidad de dominio y configuración de persistencia con EF Core.
- Migración para crear la tabla y el índice de unicidad.
- Casos de uso para crear, consultar, listar, editar y cambiar el estado.
- Endpoints REST y DTOs.
- Pruebas de dominio, aplicación e integración.

No incluye:
- Asociación con productos o atributos de luna.
- Inventario, compras, ventas ni recetas.
- Eliminación física desde la API.

## 4. Catálogo global

`tratamiento_luna` es un catálogo global compartido por las organizaciones.

- No añadir `organizacion_id`.
- No añadir `id_organizacion_creadora`.
- Los registros no pertenecen a una óptica concreta.
- Reutilizar el mecanismo de autorización existente, sin inventar roles o claims nuevos.

## 5. Identificador

`id` será entero, clave primaria generada por la base de datos. No podrá modificarse después de crear el registro.

## 6. Nombre

`nombre` es obligatorio y admite un máximo de 45 caracteres.

- Aplicar `Trim()` antes de validar.
- Rechazar valores vacíos o compuestos solo por espacios.
- Rechazar valores de más de 45 caracteres.
- La comparación de unicidad no distinguirá mayúsculas y minúsculas.
- No cambiar automáticamente el significado ni el formato del nombre.

## 7. Descripción

`descripcion` es opcional y admite `NULL`. Si se proporciona, su longitud máxima es de 45 caracteres.

- Aplicar `Trim()` al valor.
- Si queda vacío después del recorte, guardarlo como `NULL`.
- No convertir una descripción omitida en una descripción inventada.

## 8. Estado activo

`activo` será `boolean NOT NULL DEFAULT true`.

- Los registros nuevos se crean activos.
- La edición ordinaria no modifica `activo`; se cambia mediante los endpoints específicos.
- La desactivación es lógica.
- Los registros inactivos se pueden consultar y reactivar.
- Cuando se implemente la asociación con atributos/productos, no se permitirá crear una nueva asociación que use un tratamiento inactivo.

## 9. Fecha de creación

`fecha_creacion` será `timestamptz NOT NULL`.

- Se genera automáticamente al crear el registro siguiendo la convención UTC del proyecto.
- El cliente no puede proporcionarla ni modificarla.
- Las operaciones de edición, activación y desactivación conservan el valor original.

## 10. Normalización

Antes de validar o persistir:
- Recortar espacios al inicio y al final de `nombre`.
- Recortar espacios de `descripcion` si no es `NULL`.
- Convertir una descripción vacía en `NULL`.
- Conservar el nombre tal como fue ingresado después de recortarlo; aplicar insensibilidad a mayúsculas solo en la comprobación de unicidad.

## 11. Unicidad

No pueden existir dos tratamientos con el mismo nombre sin distinguir mayúsculas y minúsculas, incluidos los registros inactivos.

Implementar un índice único funcional en PostgreSQL equivalente a `lower(nombre)`, siguiendo el patrón existente en `Familia` y los catálogos implementados.

- Comprobar duplicados en la capa de aplicación.
- Mantener la restricción de base de datos como garantía ante solicitudes concurrentes.
- Traducir la violación PostgreSQL `23505` al conflicto HTTP `409`.
- No permitir reutilizar el nombre de un registro inactivo.

## 12. Crear

Endpoint: `POST /api/tratamientos-luna`.

El cliente envía `nombre` y, opcionalmente, `descripcion`. El servidor establece `activo = true` y `fecha_creacion` automáticamente.

Respuestas:
- `201 Created` con el DTO del registro creado.
- `400 Bad Request` para datos inválidos.
- `409 Conflict` si el nombre ya existe.

No aceptar `id`, `activo` ni `fecha_creacion` en el DTO de creación.

## 13. Obtener por ID

Endpoint: `GET /api/tratamientos-luna/{id}`.

- Devolver el registro tanto si está activo como si está inactivo.
- `200 OK` si existe.
- `404 Not Found` si no existe o el identificador no es válido.

## 14. Listar

Endpoint: `GET /api/tratamientos-luna`.

- Sin parámetro `activo`, devolver todos los registros, activos e inactivos.
- `?activo=true`, devolver solo activos.
- `?activo=false`, devolver solo inactivos.
- Ordenar por `nombre` ascendente y, como segundo criterio, por `id` ascendente.
- No introducir paginación si el patrón existente de catálogos no la utiliza.

## 15. Editar

Endpoint: `PUT /api/tratamientos-luna/{id}`.

- Permitir modificar `nombre` y `descripcion`.
- Aplicar las mismas reglas de normalización y validación de creación.
- No permitir modificar `id`, `activo` ni `fecha_creacion`.
- Devolver `404` si el registro no existe.
- Devolver `409` si el nuevo nombre entra en conflicto con otro registro.
- Conservar el estado actual del registro.

## 16. Desactivar y reactivar

Utilizar la convención existente en la API. Si no hay una convención establecida, implementar:

- `PATCH /api/tratamientos-luna/{id}/desactivar`
- `PATCH /api/tratamientos-luna/{id}/activar`

Comportamiento:
- `200 OK` con el DTO actualizado si existe.
- `404 Not Found` si no existe.
- Operaciones idempotentes: repetirlas mantiene el estado solicitado.
- No modificar `fecha_creacion`.

## 17. Eliminación física

No exponer endpoint para eliminar físicamente registros. Utilizar desactivación lógica.

## 18. API y convenciones HTTP

Seguir las convenciones actuales de `Optica.Api` para Minimal API, serialización, agrupación de rutas y respuestas de error. Las rutas propuestas deben ajustarse solo si ya existe una convención equivalente establecida en el proyecto.

## 19. Autorización

Reutilizar el mecanismo de autorización existente. No crear roles, claims, políticas ni sistemas de permisos nuevos para esta tarea.

Si el proyecto utiliza únicamente `[Authorize]` o autenticación general, documentar esa limitación: esta especificación no define permisos diferenciados para administrar catálogos globales.

## 20. DTOs

Definir DTOs de entrada y salida separados.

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
- Longitud máxima de `nombre`: 45 caracteres.
- `descripcion` nullable, máximo 45 caracteres.
- Validar identificadores.
- Comprobar unicidad sin distinguir mayúsculas/minúsculas.
- La validación de tratamiento activo al asociarlo con atributos/productos se implementará en esa tarea futura.
- Mantener mensajes y formato de errores coherentes con la API existente.

## 22. Persistencia

- Usar EF Core con PostgreSQL y el proveedor Npgsql existente.
- Configurar explícitamente longitudes, nulabilidad, clave primaria, valor por defecto e índice único.
- Seguir los patrones de `Familia`, `TecnologiaLuna`, `MaterialLuna` y demás catálogos ya implementados.
- No introducir Dapper para este CRUD.

## 23. EF Core y migración

Crear una migración con nombre coherente, por ejemplo `AddTratamientoLuna`.

La migración debe crear `tratamiento_luna` con los campos, restricciones e índice único funcional sobre `lower(nombre)`.

**Restricción:** crear la migración y probarla contra `optica_test`. No ejecutar `database update` ni aplicar la migración a la base `optica`.

## 24. Arquitectura

Respetar la arquitectura existente:
- `Optica.Domain`: entidad y reglas del dominio.
- `Optica.Application`: casos de uso, contratos, validaciones y DTOs internos según el patrón existente.
- `Optica.Infrastructure`: configuración EF Core, repositorios y persistencia.
- `Optica.Api`: endpoints y DTOs HTTP según las convenciones existentes.
- Proyectos de pruebas ya existentes.

Reutilizar los patrones del proyecto; no crear capas o abstracciones innecesarias.

## 25. Errores

Mantener el mecanismo de errores existente:
- `400`: validación fallida.
- `401/403`: según autenticación/autorización existente.
- `404`: registro inexistente.
- `409`: nombre duplicado, incluida la violación concurrente de unicidad.
- `500`: error inesperado, sin exponer detalles internos.

## 26. Pruebas de dominio

Cubrir al menos:
- Creación con nombre válido.
- Rechazo de nombre vacío o compuesto solo por espacios.
- Rechazo de nombre superior a 45 caracteres.
- Descripción nula y válida.
- Normalización de espacios.
- Activación y desactivación conservando `fecha_creacion`.
- Inmutabilidad de `id` y `fecha_creacion` según el diseño de la entidad.

## 27. Pruebas de aplicación

Cubrir al menos:
- Crear un tratamiento válido.
- Rechazar nombre duplicado sin distinguir mayúsculas/minúsculas.
- Listar todos, solo activos y solo inactivos.
- Obtener por ID existente e inexistente.
- Editar conservando estado y fecha de creación.
- Desactivar/reactivar, incluyendo repetición idempotente.
- Traducir conflicto de persistencia al error de aplicación esperado.

## 28. Pruebas de integración

Cubrir al menos:
- Crear y leer registros en PostgreSQL de pruebas.
- Persistencia de `activo` y `fecha_creacion`.
- Índice único `lower(nombre)`.
- Respuesta `409` ante duplicados.
- Filtro de activos/inactivos.
- Actualización conservando `fecha_creacion`.
- Aplicación de la migración en `optica_test`.

No utilizar `optica` para las pruebas.

## 29. Fuera de alcance

- Relación efectiva con `producto` o `atributo_luna`.
- Inventario, compras, ventas y movimientos.
- Gestión de recetas o graduaciones.
- Detección de equivalencias entre tratamientos.
- Permisos diferenciados de administración global.

## 30. Criterios de aceptación

- CRUD y cambio de estado funcionan según la especificación.
- `nombre` es único sin distinguir mayúsculas/minúsculas, incluso en registros inactivos.
- La entidad contiene `activo` y `fecha_creacion` con las reglas definidas.
- Pasan las pruebas de dominio, aplicación e integración.
- `dotnet build` termina sin errores.
- La migración se crea y prueba en `optica_test`, sin aplicarse a `optica`.
- Se reportan archivos modificados, migración, pruebas y desviaciones.

## 31. Instrucciones para el agente

1. Inspeccionar primero los patrones implementados en `Familia`, `TecnologiaLuna` y `MaterialLuna`.
2. Confirmar nombres y convenciones reales de carpetas, DTOs, endpoints y errores antes de modificar.
3. Reutilizar patrones existentes y evitar duplicación innecesaria.
4. Crear la migración sin aplicarla a `optica`.
5. Ejecutar pruebas contra `optica_test` y ejecutar `dotnet build`.
6. No modificar datos ni esquema de `optica`.
7. No implementar asociaciones con productos en esta tarea.
8. Reportar archivos creados/modificados, nombre de migración, resultados reales y cualquier decisión pendiente.

## 32. Relación futura

La entidad de atributos de luna podrá referenciar este catálogo mediante una FK. Alinear el nombre exacto de la columna con el modelo final de `atributo_luna` y las convenciones reales del proyecto. Al crear o modificar la asociación, validar que el tratamiento esté activo.
