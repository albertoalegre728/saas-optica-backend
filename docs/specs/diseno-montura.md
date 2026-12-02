# SPEC — Diseño de montura

**Proyecto:** Optica  
**Módulo:** Catálogos de productos / Monturas  
**Entidad:** `diseno_montura`  
**Estado:** Especificación para implementación  
**Objetivo de implementación:** crear entidad, persistencia, migración y API; ejecutar pruebas contra `optica_test`. No aplicar migraciones a la base `optica`.

---

## 1. Propósito

Definir el catálogo global de diseños de montura. Permitirá registrar, consultar, listar, editar, desactivar y reactivar diseños que podrán utilizarse posteriormente al describir productos de tipo montura.

## 2. Entidad y campos

Crear la entidad de dominio `DisenoMontura` y mapearla a la tabla PostgreSQL `diseno_montura`.

| Campo | Tipo PostgreSQL | Requerido | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria generada por la base de datos. |
| `descripcion` | `varchar(45)` | Sí | Descripción identificadora del diseño. |
| `activo` | `boolean` | Sí | `NOT NULL`, por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | `NOT NULL`, generada automáticamente al crear el registro e inmutable. |

La entidad debe contener únicamente los cuatro campos indicados. No añadir `nombre` ni otros campos.

## 3. Alcance

Incluye:
- Entidad de dominio y configuración de persistencia con EF Core.
- Migración de creación de tabla e índice de unicidad.
- Casos de uso para crear, consultar, listar, editar y cambiar el estado.
- Endpoints REST y DTOs.
- Pruebas de dominio, aplicación e integración.

No incluye:
- Asociación con productos o atributos de montura.
- Inventario, compras, ventas ni movimientos de stock.
- Eliminación física desde la API.

## 4. Catálogo global

`diseno_montura` será un catálogo global compartido por las organizaciones.

- No añadir `organizacion_id`.
- No añadir `id_organizacion_creadora`.
- Los diseños no pertenecen a una óptica concreta.
- Reutilizar el mecanismo de autorización existente, sin crear roles ni claims nuevos.

## 5. Identificador

`id` será un entero, clave primaria generada por la base de datos. No se podrá modificar después de crear el registro.

## 6. Descripción

`descripcion` es obligatoria y admite un máximo de 45 caracteres.

- Aplicar `Trim()` antes de validar.
- Rechazar valores vacíos o compuestos solo por espacios.
- Rechazar valores de más de 45 caracteres.
- Conservar el texto después de recortar espacios; no transformar automáticamente su capitalización.
- La descripción será única sin distinguir mayúsculas y minúsculas, incluso cuando el registro esté inactivo.

## 7. Estado activo

`activo` será `boolean NOT NULL DEFAULT true`.

- Los diseños nuevos se crean activos.
- La edición ordinaria no modifica el estado.
- La desactivación es lógica y no elimina el registro.
- Los registros inactivos se pueden consultar y reactivar.
- Cuando se implemente la asociación con productos o atributos de montura, no se permitirá crear nuevas asociaciones que utilicen un diseño inactivo.

## 8. Fecha de creación

`fecha_creacion` será `timestamptz NOT NULL`.

- Se genera automáticamente al crear el registro, siguiendo la convención UTC del proyecto.
- El cliente no puede proporcionarla ni modificarla.
- Editar, activar o desactivar el diseño no cambia la fecha original.

## 9. Normalización

Antes de validar o persistir:
- Recortar espacios al inicio y al final de `descripcion`.
- Rechazar la descripción si queda vacía.
- No convertir el valor almacenado a mayúsculas o minúsculas; la comparación insensible a mayúsculas se aplica únicamente a la unicidad.

## 10. Unicidad

No pueden existir dos registros cuya `descripcion` sea igual sin distinguir mayúsculas y minúsculas, aunque uno esté inactivo.

Implementar un índice único funcional en PostgreSQL equivalente a `lower(descripcion)`, siguiendo el patrón de `Familia` y los catálogos implementados.

- Comprobar duplicados en la capa de aplicación.
- Mantener la restricción de base de datos como garantía ante solicitudes concurrentes.
- Traducir la violación PostgreSQL `23505` al conflicto HTTP `409`.
- No permitir reutilizar la descripción de un diseño inactivo.

## 11. Crear

Endpoint: `POST /api/disenos-montura`.

El cliente envía únicamente `descripcion`. El servidor establece `activo = true` y `fecha_creacion` automáticamente.

Respuestas:
- `201 Created` con el DTO de respuesta.
- `400 Bad Request` para datos inválidos.
- `409 Conflict` si la descripción ya existe.

No aceptar `id`, `activo` ni `fecha_creacion` en el DTO de creación.

## 12. Obtener por ID

Endpoint: `GET /api/disenos-montura/{id}`.

- Devolver diseños activos e inactivos.
- `200 OK` si existe.
- `404 Not Found` si no existe o el identificador no es válido.

## 13. Listar

Endpoint: `GET /api/disenos-montura`.

- Sin parámetro `activo`, devolver todos los registros, activos e inactivos.
- `?activo=true`, devolver solo diseños activos.
- `?activo=false`, devolver solo diseños inactivos.
- Ordenar por `descripcion` ascendente y, como segundo criterio, por `id` ascendente.
- No añadir paginación si los catálogos existentes no la utilizan.

## 14. Editar

Endpoint: `PUT /api/disenos-montura/{id}`.

- Permitir modificar únicamente `descripcion`.
- Aplicar las mismas reglas de normalización y validación de creación.
- No permitir modificar `id`, `activo` ni `fecha_creacion`.
- Devolver `404` si el diseño no existe.
- Devolver `409` si la nueva descripción entra en conflicto con otro diseño.
- Conservar el estado actual.

## 15. Desactivar y reactivar

Seguir la convención existente del proyecto. Si no existe una convención establecida, implementar:

- `PATCH /api/disenos-montura/{id}/desactivar`
- `PATCH /api/disenos-montura/{id}/activar`

Comportamiento:
- `200 OK` con el DTO actualizado si existe.
- `404 Not Found` si no existe.
- Operaciones idempotentes: repetirlas mantiene el estado solicitado.
- No modificar `fecha_creacion`.

## 16. Eliminación física

No exponer endpoint para eliminar físicamente diseños. Utilizar desactivación lógica.

## 17. API y convenciones HTTP

Seguir las convenciones actuales de `Optica.Api` para Minimal API, serialización, agrupación de rutas y respuestas de error. Ajustar las rutas propuestas solo si el proyecto ya tiene una convención equivalente establecida.

## 18. Autorización

Reutilizar el mecanismo de autorización existente. No crear roles, claims, políticas ni sistemas de permisos nuevos.

Si el proyecto utiliza únicamente `[Authorize]` o autenticación general, documentar esa limitación: esta especificación no define permisos diferenciados para administrar catálogos globales.

## 19. DTOs

Definir DTOs de entrada y salida separados.

**Crear**
- `descripcion`

**Actualizar**
- `descripcion`

**Respuesta**
- `id`
- `descripcion`
- `activo`
- `fechaCreacion`

No exponer la entidad EF Core directamente desde la API. No aceptar `id`, `activo` ni fecha de creación en las solicitudes.

## 20. Validaciones

- `descripcion` obligatoria después de aplicar `Trim()`.
- Longitud máxima: 45 caracteres.
- Validar el identificador de ruta.
- Comprobar unicidad sin distinguir mayúsculas y minúsculas.
- Al asociar un diseño con una montura en una tarea futura, validar que el diseño esté activo.
- Mantener los mensajes y el formato de error coherentes con el resto de la API.

## 21. Persistencia

- Usar EF Core y PostgreSQL con el proveedor Npgsql existente.
- Configurar explícitamente longitud, nulabilidad, clave primaria, valor por defecto e índice único.
- Seguir los patrones de `Familia`, `MarcaMontura` y los catálogos ya implementados.
- No introducir Dapper para este CRUD.

## 22. EF Core y migración

Crear una migración con nombre coherente, por ejemplo `AddDisenoMontura`.

La migración debe crear `diseno_montura` con los cuatro campos especificados y el índice único funcional sobre `lower(descripcion)`.

**Restricción:** crear la migración y probarla contra `optica_test`. No ejecutar `database update` ni aplicar la migración a la base `optica`.

## 23. Arquitectura

Respetar la arquitectura existente:
- `Optica.Domain`: entidad y reglas de dominio.
- `Optica.Application`: casos de uso, contratos y validaciones.
- `Optica.Infrastructure`: configuración EF Core, repositorios y persistencia.
- `Optica.Api`: endpoints y DTOs HTTP.
- Proyectos de pruebas existentes.

Reutilizar patrones existentes y evitar capas o abstracciones innecesarias.

## 24. Errores

Mantener el mecanismo de errores actual:
- `400`: validación fallida.
- `401/403`: según autenticación/autorización existente.
- `404`: diseño inexistente.
- `409`: descripción duplicada, incluida la violación concurrente de unicidad.
- `500`: error inesperado, sin exponer detalles internos.

## 25. Pruebas de dominio

Cubrir al menos:
- Creación con descripción válida.
- Rechazo de descripción vacía o compuesta solo por espacios.
- Rechazo de descripción superior a 45 caracteres.
- Normalización de espacios.
- Activación y desactivación conservando `fecha_creacion`.
- Inmutabilidad de `id` y `fecha_creacion` según el diseño de la entidad.

## 26. Pruebas de aplicación

Cubrir al menos:
- Crear un diseño válido.
- Rechazar descripción duplicada sin distinguir mayúsculas/minúsculas.
- Listar todos, solo activos y solo inactivos.
- Obtener por ID existente e inexistente.
- Editar conservando estado y fecha de creación.
- Desactivar y reactivar, incluyendo repetición idempotente.
- Traducir conflictos de persistencia al error de aplicación esperado.

## 27. Pruebas de integración

Cubrir al menos:
- Crear y leer registros contra PostgreSQL de pruebas.
- Persistencia de `activo` y `fecha_creacion`.
- Índice único funcional `lower(descripcion)`.
- Respuesta `409` ante duplicados.
- Filtro de activos/inactivos.
- Actualización conservando `fecha_creacion`.
- Aplicación de la migración en `optica_test`.

No utilizar la base `optica` para las pruebas.

## 28. Fuera de alcance

- Asociación con `producto` o `atributo_montura`.
- Inventario, compras, ventas y movimientos.
- Catálogos de color, material o tipo de montura.
- Detección automática de equivalencias entre diseños.
- Permisos diferenciados de administración global.

## 29. Criterios de aceptación

- CRUD y cambio de estado funcionan según la especificación.
- `descripcion` es única sin distinguir mayúsculas/minúsculas, incluso si el diseño está inactivo.
- La entidad contiene únicamente `id`, `descripcion`, `activo` y `fecha_creacion`.
- Pasan las pruebas de dominio, aplicación e integración.
- `dotnet build` termina sin errores.
- La migración se crea y prueba en `optica_test`, sin aplicarse a `optica`.
- Se reportan los archivos modificados, la migración, las pruebas ejecutadas y cualquier desviación.

## 30. Instrucciones para el agente

1. Inspeccionar los patrones existentes en `Familia`, `MarcaMontura` y otros catálogos implementados.
2. Confirmar convenciones reales de carpetas, DTOs, endpoints y errores.
3. Reutilizar los patrones existentes y evitar duplicación innecesaria.
4. Crear la migración sin aplicarla a `optica`.
5. Ejecutar pruebas contra `optica_test` y `dotnet build`.
6. No modificar datos ni esquema de `optica`.
7. No implementar asociaciones con productos en esta tarea.
8. Reportar archivos creados/modificados, nombre de migración, resultados reales y decisiones pendientes.

## 31. Relación futura

La futura entidad `atributo_montura` podrá referenciar este catálogo mediante una FK. El nombre exacto de la columna debe alinearse con el modelo final y las convenciones reales del proyecto. Al crear o modificar esa asociación, validar que el diseño esté activo.
