# SPEC — Marca de montura

**Proyecto:** Optica  
**Módulo:** Catálogos de productos / Monturas  
**Entidad:** `marca_montura`  
**Estado:** Especificación para implementación  
**Objetivo de implementación:** crear entidad, persistencia, migración y API; ejecutar pruebas contra `optica_test`. No aplicar migraciones a la base `optica`.

---

## 1. Propósito

Definir el catálogo global de marcas de monturas. Permitirá registrar, consultar, listar, editar, desactivar y reactivar marcas que puedan utilizarse al describir productos de tipo montura.

## 2. Entidad y campos

Crear la entidad de dominio `MarcaMontura` y mapearla a la tabla PostgreSQL `marca_montura`.

| Campo | Tipo PostgreSQL | Requerido | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria generada por la base de datos. |
| `nombre` | `varchar(45)` | Sí | Nombre de la marca. |
| `activo` | `boolean` | Sí | `NOT NULL`, por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | `NOT NULL`, generada automáticamente al crear el registro e inmutable. |

No añadir `descripcion` ni otros campos: la entidad solicitada contiene únicamente los cuatro campos indicados.

## 3. Alcance

Incluye:
- Entidad de dominio y configuración de persistencia con EF Core.
- Migración de creación de tabla e índice único.
- Casos de uso para crear, consultar, listar, editar y cambiar el estado.
- Endpoints REST y DTOs.
- Pruebas de dominio, aplicación e integración.

No incluye:
- Asociación con productos o atributos de montura.
- Inventario, compras, ventas ni movimientos de stock.
- Eliminación física desde la API.

## 4. Catálogo global

`marca_montura` será un catálogo global compartido por las organizaciones.

- No añadir `organizacion_id`.
- No añadir `id_organizacion_creadora`.
- Las marcas no pertenecen a una óptica concreta.
- Reutilizar el mecanismo de autorización existente; no crear roles ni claims nuevos.

## 5. Identificador

`id` será un entero, clave primaria generada por la base de datos. No se puede modificar después de crear el registro.

## 6. Nombre

`nombre` es obligatorio y admite un máximo de 45 caracteres.

- Aplicar `Trim()` antes de validar.
- Rechazar valores vacíos o compuestos solo por espacios.
- Rechazar valores de más de 45 caracteres.
- Conservar el nombre después de recortar espacios, sin transformar automáticamente su capitalización.
- La unicidad será insensible a mayúsculas y minúsculas.

## 7. Estado activo

`activo` será `boolean NOT NULL DEFAULT true`.

- Toda marca nueva se crea activa.
- La edición ordinaria no modifica el estado.
- La desactivación es lógica; no elimina el registro.
- Los registros inactivos se pueden consultar y reactivar.
- Cuando se implemente la asociación con monturas, no se permitirá crear nuevas asociaciones que utilicen una marca inactiva.

## 8. Fecha de creación

`fecha_creacion` será `timestamptz NOT NULL`.

- Se genera automáticamente al crear el registro, siguiendo la convención UTC del proyecto.
- El cliente no puede proporcionarla ni modificarla.
- Editar, activar o desactivar una marca no cambia la fecha original.

## 9. Normalización

Antes de validar o persistir:
- Recortar espacios al inicio y al final de `nombre`.
- Rechazar el nombre si queda vacío.
- No convertir el valor almacenado a mayúsculas o minúsculas; aplicar la comparación insensible a mayúsculas únicamente a la unicidad.

## 10. Unicidad

No pueden existir dos marcas cuyo `nombre` sea igual sin distinguir mayúsculas y minúsculas, aunque una de ellas esté inactiva.

Implementar un índice único funcional de PostgreSQL equivalente a `lower(nombre)`, siguiendo el patrón de `Familia` y los catálogos ya implementados.

- Verificar duplicados en la capa de aplicación.
- Mantener la restricción de base de datos como garantía ante solicitudes concurrentes.
- Traducir la violación PostgreSQL `23505` al conflicto HTTP `409`.
- No permitir reutilizar el nombre de una marca inactiva.

## 11. Crear

Endpoint: `POST /api/marcas-montura`.

El cliente envía únicamente `nombre`. El servidor establece `activo = true` y `fecha_creacion` automáticamente.

Respuestas:
- `201 Created` con el DTO de respuesta.
- `400 Bad Request` para datos inválidos.
- `409 Conflict` si el nombre ya existe.

No aceptar `id`, `activo` ni `fecha_creacion` en el DTO de creación.

## 12. Obtener por ID

Endpoint: `GET /api/marcas-montura/{id}`.

- Devolver marcas activas e inactivas.
- `200 OK` si existe.
- `404 Not Found` si no existe o el identificador no es válido.

## 13. Listar

Endpoint: `GET /api/marcas-montura`.

- Sin parámetro `activo`, devolver todos los registros, activos e inactivos.
- `?activo=true`, devolver solo marcas activas.
- `?activo=false`, devolver solo marcas inactivas.
- Ordenar por `nombre` ascendente y, como segundo criterio, por `id` ascendente.
- No añadir paginación si los catálogos existentes no la utilizan.

## 14. Editar

Endpoint: `PUT /api/marcas-montura/{id}`.

- Permitir modificar únicamente `nombre`.
- Aplicar las reglas de normalización y validación.
- No permitir modificar `id`, `activo` ni `fecha_creacion`.
- Devolver `404` si la marca no existe.
- Devolver `409` si el nombre entra en conflicto con otra marca.
- Conservar el estado actual.

## 15. Desactivar y reactivar

Seguir la convención existente del proyecto. Si no existe una convención establecida, implementar:

- `PATCH /api/marcas-montura/{id}/desactivar`
- `PATCH /api/marcas-montura/{id}/activar`

Comportamiento:
- `200 OK` con el DTO actualizado si existe.
- `404 Not Found` si no existe.
- Operaciones idempotentes: repetirlas mantiene el estado solicitado.
- No modificar `fecha_creacion`.

## 16. Eliminación física

No exponer un endpoint para eliminar físicamente marcas. Utilizar desactivación lógica.

## 17. API y convenciones HTTP

Seguir las convenciones actuales de `Optica.Api` para Minimal API, serialización, agrupación de rutas y respuestas de error. Ajustar las rutas propuestas solo si el proyecto ya cuenta con una convención equivalente establecida.

## 18. Autorización

Reutilizar el mecanismo de autorización existente. No crear roles, claims, políticas ni sistemas de permisos nuevos.

Si el proyecto solo utiliza `[Authorize]` o autenticación general, documentar esa limitación: esta especificación no define permisos diferenciados para administrar catálogos globales.

## 19. DTOs

Definir DTOs de entrada y salida separados.

**Crear**
- `nombre`

**Actualizar**
- `nombre`

**Respuesta**
- `id`
- `nombre`
- `activo`
- `fechaCreacion`

No exponer la entidad EF Core directamente desde la API. No aceptar `id`, `activo` ni fecha de creación en las solicitudes.

## 20. Validaciones

- `nombre` obligatorio después de aplicar `Trim()`.
- Longitud máxima de `nombre`: 45 caracteres.
- Validar el identificador de ruta.
- Comprobar unicidad sin distinguir mayúsculas y minúsculas.
- Al asociar una marca con una montura en una tarea futura, validar que la marca esté activa.
- Mantener los mensajes y el formato de error coherentes con el resto de la API.

## 21. Persistencia

- Usar EF Core y PostgreSQL con el proveedor Npgsql ya configurado.
- Configurar explícitamente longitud, nulabilidad, clave primaria, valor por defecto e índice único.
- Seguir los patrones de `Familia`, `TecnologiaLuna`, `MaterialLuna` y demás catálogos implementados.
- No introducir Dapper para este CRUD.

## 22. EF Core y migración

Crear una migración con nombre coherente, por ejemplo `AddMarcaMontura`.

La migración debe crear `marca_montura` con los cuatro campos especificados y el índice único funcional sobre `lower(nombre)`.

**Restricción:** crear la migración y probarla contra `optica_test`. No ejecutar `database update` ni aplicar la migración a la base de datos `optica`.

## 23. Arquitectura

Respetar la arquitectura existente:
- `Optica.Domain`: entidad y reglas de dominio.
- `Optica.Application`: casos de uso, contratos y validaciones según los patrones del proyecto.
- `Optica.Infrastructure`: configuración EF Core, repositorios y persistencia.
- `Optica.Api`: endpoints y DTOs HTTP.
- Proyectos de pruebas ya existentes.

Reutilizar patrones existentes y evitar capas o abstracciones innecesarias.

## 24. Errores

Mantener el mecanismo de errores actual:
- `400`: validación fallida.
- `401/403`: según autenticación y autorización existentes.
- `404`: marca inexistente.
- `409`: nombre duplicado, incluida la violación concurrente de unicidad.
- `500`: error inesperado, sin exponer detalles internos.

## 25. Pruebas de dominio

Cubrir al menos:
- Creación con nombre válido.
- Rechazo de nombre vacío o compuesto solo por espacios.
- Rechazo de nombre superior a 45 caracteres.
- Normalización de espacios.
- Activación y desactivación conservando `fecha_creacion`.
- Inmutabilidad de `id` y `fecha_creacion` según el diseño de la entidad.

## 26. Pruebas de aplicación

Cubrir al menos:
- Crear una marca válida.
- Rechazar nombre duplicado sin distinguir mayúsculas/minúsculas.
- Listar todas, solo activas y solo inactivas.
- Obtener por ID existente e inexistente.
- Editar conservando estado y fecha de creación.
- Desactivar y reactivar, incluyendo repetición idempotente.
- Traducir conflictos de persistencia al error de aplicación esperado.

## 27. Pruebas de integración

Cubrir al menos:
- Crear y leer registros en PostgreSQL de pruebas.
- Persistencia de `activo` y `fecha_creacion`.
- Índice único `lower(nombre)`.
- Respuesta `409` ante duplicados.
- Filtro de activos/inactivos.
- Actualización conservando `fecha_creacion`.
- Aplicación de la migración en `optica_test`.

No utilizar `optica` para las pruebas.

## 28. Fuera de alcance

- Asociación con `producto` o `atributo_montura`.
- Inventario, compras, ventas y movimientos.
- Catálogos de color, material o tipo de montura.
- Detección automática de equivalencia entre marcas.
- Permisos diferenciados de administración global.

## 29. Criterios de aceptación

- CRUD y cambio de estado funcionan según la especificación.
- `nombre` es único sin distinguir mayúsculas/minúsculas, incluso si la marca está inactiva.
- La entidad contiene únicamente los campos solicitados: `id`, `nombre`, `activo`, `fecha_creacion`.
- Pasan las pruebas de dominio, aplicación e integración.
- `dotnet build` termina sin errores.
- La migración se crea y prueba en `optica_test`, sin aplicarse a `optica`.
- Se reportan los archivos modificados, la migración, las pruebas ejecutadas y cualquier desviación.

## 30. Instrucciones para el agente

1. Inspeccionar primero los patrones de `Familia` y los catálogos implementados más recientemente.
2. Confirmar las convenciones reales de carpetas, DTOs, endpoints y errores.
3. Reutilizar los patrones existentes y evitar duplicación innecesaria.
4. Crear la migración sin aplicarla a `optica`.
5. Ejecutar pruebas contra `optica_test` y `dotnet build`.
6. No modificar datos ni esquema de `optica`.
7. No implementar la asociación con monturas en esta tarea.
8. Reportar archivos creados/modificados, nombre de migración, resultados reales y decisiones pendientes.

## 31. Relación futura

La futura entidad `atributo_montura` podrá referenciar `marca_montura` mediante una clave foránea. El nombre exacto de la columna deberá alinearse con el modelo final y las convenciones reales del proyecto. Al crear o modificar esa asociación, validar que la marca esté activa.
