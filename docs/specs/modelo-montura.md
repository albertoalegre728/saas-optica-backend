# SPEC — Modelo de montura

**Proyecto:** Optica  
**Módulo:** Catálogos de productos / Monturas  
**Entidad:** `modelo_montura`  
**Estado:** Especificación para implementación  
**Objetivo de implementación:** crear entidad, persistencia, migración y API; ejecutar pruebas contra `optica_test`. No aplicar migraciones a la base `optica`.

---

## 1. Propósito

Definir el catálogo de modelos de montura. Cada modelo pertenece a una marca registrada en `marca_montura`. El catálogo permitirá crear, consultar, listar, editar, desactivar y reactivar modelos.

## 2. Entidad y campos

Crear la entidad de dominio `ModeloMontura` y mapearla a la tabla PostgreSQL `modelo_montura`.

| Campo | Tipo PostgreSQL | Requerido | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria generada por la base de datos. |
| `nombre` | `varchar(45)` | Sí | Nombre del modelo. |
| `marca_id` | `integer` | Sí | FK a `marca_montura.id`. |
| `activo` | `boolean` | Sí | `NOT NULL`, por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | `NOT NULL`, generada automáticamente al crear el registro e inmutable. |

No añadir `descripcion` ni otros campos: la entidad solicitada contiene únicamente los cinco campos indicados.

## 3. Alcance

Incluye:
- Entidad de dominio y configuración de persistencia con EF Core.
- Relación obligatoria con `MarcaMontura`.
- Migración de creación de tabla, FK e índices necesarios.
- Casos de uso para crear, consultar, listar, editar y cambiar el estado.
- Endpoints REST y DTOs.
- Pruebas de dominio, aplicación e integración.

No incluye:
- Asociación con productos ni atributos de montura.
- Inventario, compras, ventas ni movimientos de stock.
- Eliminación física desde la API.

## 4. Relación con marca_montura

Cada modelo debe pertenecer exactamente a una marca.

- `marca_id` es obligatorio y referencia `marca_montura.id`.
- La FK debe impedir que exista un modelo con una marca inexistente.
- Antes de crear un modelo o cambiar su marca, validar que la marca exista y esté activa.
- La marca se obtiene por su identificador; no duplicar el nombre de la marca en `modelo_montura`.
- Al desactivar una marca, no desactivar automáticamente sus modelos en esta tarea. Si una marca está inactiva, no se permitirá crear modelos nuevos ni cambiar modelos existentes para asociarlos a ella.
- No permitir eliminación física de una marca referenciada. La FK debe usar una política restrictiva (`RESTRICT` o equivalente).

## 5. Catálogo global

`modelo_montura` será un catálogo global compartido por las organizaciones, igual que `marca_montura`.

- No añadir `organizacion_id`.
- No añadir `id_organizacion_creadora`.
- Reutilizar el mecanismo de autorización existente; no crear roles o claims nuevos.

## 6. Identificador

`id` será un entero, clave primaria generada por la base de datos. No se podrá modificar después de crear el registro.

## 7. Nombre

`nombre` es obligatorio y admite un máximo de 45 caracteres.

- Aplicar `Trim()` antes de validar.
- Rechazar valores vacíos o compuestos solo por espacios.
- Rechazar valores de más de 45 caracteres.
- Conservar el valor después de recortar espacios, sin transformar automáticamente su capitalización.
- La unicidad será insensible a mayúsculas y minúsculas dentro de una misma marca.

## 8. Unicidad del modelo

La combinación de marca y nombre debe ser única sin distinguir mayúsculas y minúsculas, incluso cuando el modelo esté inactivo.

Crear un índice único funcional equivalente a:

`(marca_id, lower(nombre))`

Esto permite que dos marcas diferentes tengan modelos con el mismo nombre, pero impide duplicados dentro de la misma marca.

- Comprobar duplicados en la capa de aplicación.
- La restricción de base de datos será la garantía definitiva ante solicitudes concurrentes.
- Traducir la violación de unicidad PostgreSQL (`23505`) a HTTP `409 Conflict`.
- No permitir reutilizar el nombre de un modelo inactivo de la misma marca.

## 9. Estado activo

`activo` será `boolean NOT NULL DEFAULT true`.

- Los modelos nuevos se crean activos.
- La edición ordinaria no modifica el estado.
- La desactivación es lógica y no elimina el registro.
- Los modelos inactivos pueden consultarse y reactivarse.
- Para crear o cambiar un modelo a una marca, la marca debe estar activa.
- No se define en esta tarea una desactivación automática de modelos cuando se desactiva su marca.

## 10. Fecha de creación

`fecha_creacion` será `timestamptz NOT NULL`.

- Se genera automáticamente al crear el registro, siguiendo la convención UTC del proyecto.
- El cliente no puede proporcionarla ni modificarla.
- Editar, activar o desactivar el modelo no cambia la fecha original.

## 11. Normalización

Antes de validar o persistir:
- Recortar espacios al inicio y al final de `nombre`.
- Rechazar el nombre si queda vacío.
- No convertir el nombre almacenado a mayúsculas o minúsculas; la comparación insensible a mayúsculas se utiliza solo para unicidad.

## 12. Crear

Endpoint: `POST /api/modelos-montura`.

El cliente envía `nombre` y `marcaId`. El servidor establece `activo = true` y `fecha_creacion` automáticamente.

Validaciones:
- `nombre` válido.
- `marcaId` válido.
- La marca existe y está activa.
- No existe otro modelo con el mismo nombre dentro de la misma marca, sin distinguir mayúsculas/minúsculas.

Respuestas:
- `201 Created` con el DTO del modelo creado.
- `400 Bad Request` para datos inválidos.
- `404 Not Found` si la marca indicada no existe.
- `409 Conflict` si ya existe ese nombre para la marca.
- Si la marca existe pero está inactiva, devolver el error de negocio coherente con el patrón de la API (preferentemente `409 Conflict`).

No aceptar `id`, `activo` ni `fecha_creacion` en el DTO de creación.

## 13. Obtener por ID

Endpoint: `GET /api/modelos-montura/{id}`.

- Devolver modelos activos e inactivos.
- Incluir `marcaId` y, si el patrón de DTOs existente lo permite, `marcaNombre` como dato de lectura derivado de la relación. No almacenar `marcaNombre` en `modelo_montura`.
- `200 OK` si existe.
- `404 Not Found` si no existe o el identificador no es válido.

## 14. Listar

Endpoint: `GET /api/modelos-montura`.

Filtros opcionales:
- `activo=true|false`: filtrar por estado.
- `marcaId={id}`: filtrar por marca.

Comportamiento:
- Sin `activo`, devolver modelos activos e inactivos.
- Sin `marcaId`, devolver modelos de todas las marcas.
- Ordenar por nombre ascendente y después por `id` ascendente.
- No añadir paginación si los catálogos existentes no la utilizan.
- Incluir `marcaId` y, si resulta consistente con los DTOs actuales, `marcaNombre` para identificar la marca asociada.

## 15. Editar

Endpoint: `PUT /api/modelos-montura/{id}`.

Permitir modificar `nombre` y `marcaId`.

- Aplicar las reglas de normalización y validación.
- La marca de destino debe existir y estar activa.
- Comprobar la unicidad del nombre dentro de la marca de destino, excluyendo el propio registro.
- No permitir modificar `id`, `activo` ni `fecha_creacion`.
- Devolver `404` si el modelo no existe.
- Devolver `404` si la marca de destino no existe.
- Devolver `409` si el nombre ya existe dentro de la marca de destino o si la marca está inactiva, siguiendo el formato de errores del proyecto.
- Conservar el estado del modelo.

## 16. Desactivar y reactivar

Seguir la convención existente del proyecto. Si no existe, implementar:

- `PATCH /api/modelos-montura/{id}/desactivar`
- `PATCH /api/modelos-montura/{id}/activar`

Comportamiento:
- `200 OK` con el DTO actualizado si existe.
- `404 Not Found` si no existe.
- Operaciones idempotentes.
- No modificar `fecha_creacion`.
- Al reactivar un modelo, comprobar que su marca asociada existe y está activa. Si la marca está inactiva, rechazar la reactivación con un error de negocio coherente, preferentemente `409 Conflict`.

## 17. Eliminación física

No exponer endpoint para eliminar físicamente modelos. Usar desactivación lógica.

## 18. API y convenciones HTTP

Seguir las convenciones actuales de `Optica.Api` para Minimal API, serialización, agrupación de rutas y respuestas de error. Ajustar las rutas propuestas solo si el proyecto ya tiene una convención equivalente establecida.

## 19. Autorización

Reutilizar el mecanismo de autorización existente. No crear roles, claims, políticas ni sistemas de permisos nuevos.

Si el proyecto utiliza únicamente `[Authorize]` o autenticación general, documentar esa limitación: esta especificación no define permisos diferenciados para administrar catálogos globales.

## 20. DTOs

Definir DTOs de entrada y salida separados.

**Crear**
- `nombre`
- `marcaId`

**Actualizar**
- `nombre`
- `marcaId`

**Respuesta**
- `id`
- `nombre`
- `marcaId`
- `marcaNombre` opcional si sigue la convención de lectura existente
- `activo`
- `fechaCreacion`

No exponer la entidad EF Core directamente desde la API. No aceptar `id`, `activo` ni fecha de creación en las solicitudes.

## 21. Validaciones

- `nombre` obligatorio después de aplicar `Trim()`.
- Longitud máxima de `nombre`: 45 caracteres.
- `marcaId` debe ser un identificador válido.
- La marca debe existir y estar activa al crear o cambiar la asociación.
- La combinación `(marca_id, lower(nombre))` debe ser única.
- Al reactivar un modelo, comprobar que la marca asociada esté activa.
- Mantener los mensajes y el formato de error coherentes con el resto de la API.

## 22. Persistencia

- Usar EF Core y PostgreSQL con Npgsql.
- Configurar explícitamente clave primaria, longitud, nulabilidad, valor por defecto, FK e índices.
- Crear una relación obligatoria entre `ModeloMontura` y `MarcaMontura`.
- Configurar la eliminación de la marca referenciada como restrictiva; no usar cascada que elimine modelos.
- Seguir los patrones de los catálogos ya implementados.
- No introducir Dapper para este CRUD.

## 23. EF Core y migración

Crear una migración con nombre coherente, por ejemplo `AddModeloMontura`.

La migración debe crear `modelo_montura` con los cinco campos especificados, FK a `marca_montura(id)` e índice único funcional para `(marca_id, lower(nombre))`.

**Restricción:** crear la migración y probarla contra `optica_test`. No ejecutar `database update` ni aplicar la migración a la base `optica`.

Si `marca_montura` todavía no existe en el esquema de pruebas, informar de la dependencia y ordenar las migraciones correctamente; no crear una tabla duplicada ni modificar la especificación de la marca para sortear el problema.

## 24. Arquitectura

Respetar la arquitectura existente:
- `Optica.Domain`: entidad y reglas del dominio.
- `Optica.Application`: casos de uso, contratos y validaciones.
- `Optica.Infrastructure`: configuración EF Core, repositorios y persistencia.
- `Optica.Api`: endpoints y DTOs HTTP.
- Proyectos de pruebas existentes.

Reutilizar patrones existentes y evitar capas o abstracciones innecesarias.

## 25. Errores

Mantener el mecanismo de errores actual:
- `400`: datos inválidos.
- `401/403`: según autenticación/autorización existente.
- `404`: modelo o marca inexistente.
- `409`: nombre duplicado dentro de una marca, marca inactiva o conflicto de negocio.
- `500`: error inesperado, sin exponer detalles internos.

## 26. Pruebas de dominio

Cubrir al menos:
- Crear modelo con nombre y marca válidos.
- Rechazar nombre vacío o compuesto solo por espacios.
- Rechazar nombre de más de 45 caracteres.
- Normalizar espacios.
- Activar y desactivar conservando `fecha_creacion`.
- Mantener `id` y `fecha_creacion` inmutables según el diseño de la entidad.

## 27. Pruebas de aplicación

Cubrir al menos:
- Crear un modelo con una marca activa existente.
- Rechazar marca inexistente o inactiva.
- Rechazar nombre duplicado dentro de la misma marca sin distinguir mayúsculas/minúsculas.
- Permitir el mismo nombre en marcas distintas.
- Listar por estado y filtrar por `marcaId`.
- Obtener por ID existente e inexistente.
- Editar nombre y marca, comprobando unicidad en la marca de destino.
- Desactivar y reactivar de forma idempotente.
- Rechazar la reactivación si la marca está inactiva.
- Traducir conflictos de persistencia al error de aplicación esperado.

## 28. Pruebas de integración

Cubrir al menos:
- Crear y leer modelos contra PostgreSQL de pruebas.
- Verificar FK hacia `marca_montura`.
- Rechazar una marca inexistente.
- Verificar unicidad funcional de `(marca_id, lower(nombre))`.
- Permitir nombres iguales bajo marcas distintas.
- Verificar filtros `activo` y `marcaId`.
- Comprobar conservación de `fecha_creacion`.
- Aplicar la migración en `optica_test`.

No utilizar la base `optica` para las pruebas.

## 29. Fuera de alcance

- Asociación con `producto` o `atributo_montura`.
- Inventario, compras, ventas y movimientos.
- Catálogos de color, material o tipo de montura.
- Desactivación automática de modelos por desactivación de marca.
- Permisos diferenciados de administración global.

## 30. Criterios de aceptación

- CRUD y cambio de estado funcionan según la especificación.
- La FK obliga a que cada modelo pertenezca a una marca existente.
- La marca debe estar activa para crear, cambiar la asociación o reactivar un modelo.
- La combinación marca y nombre es única sin distinguir mayúsculas/minúsculas.
- La entidad contiene únicamente los campos indicados, incluida la FK `marca_id`.
- Pasan pruebas de dominio, aplicación e integración.
- `dotnet build` termina sin errores.
- La migración se crea y prueba en `optica_test`, sin aplicarse a `optica`.
- Se reportan archivos modificados, migración, pruebas y desviaciones.

## 31. Instrucciones para el agente

1. Inspeccionar `MarcaMontura` y los catálogos implementados para seguir los patrones reales.
2. Verificar la existencia y configuración de la tabla `marca_montura`.
3. Confirmar las convenciones de nombres de columnas, DTOs, rutas y errores antes de modificar.
4. Implementar la relación obligatoria y la unicidad compuesta usando una configuración compatible con PostgreSQL/Npgsql.
5. Crear la migración sin aplicarla a `optica`.
6. Ejecutar pruebas contra `optica_test` y `dotnet build`.
7. No modificar datos ni esquema de `optica`.
8. No implementar la asociación con productos en esta tarea.
9. Reportar archivos creados/modificados, nombre de migración, resultados reales y decisiones pendientes.

## 32. Relación futura

La futura entidad `atributo_montura` podrá referenciar el modelo mediante una FK. El nombre exacto de la columna debe alinearse con el modelo final y las convenciones del proyecto. El catálogo de modelos permitirá distinguir modelos de una misma marca y mantener nombres iguales en marcas diferentes.
