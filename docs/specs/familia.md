# SPEC --- Familia

## 1. Propósito

`Familia` representa una categoría global utilizada para clasificar los
productos del sistema SaaS de ópticas. El catálogo es compartido por
todas las organizaciones. Las organizaciones pueden utilizar las
familias existentes, pero no administran individualmente el catálogo
global.

## 2. Entidad

``` text
Familia
├── id
├── nombre
├── descripcion
├── activo
└── fecha_creacion
```

Tabla: `familia`.

## 3. Alcance

Implementar creación, listado, consulta por ID, edición, desactivación y
reactivación de familias, incluyendo validaciones, autorización,
persistencia PostgreSQL, migración EF Core y pruebas.

No incluye la entidad `Producto`, su relación con `Familia` ni
inventario.

## 4. Catálogo global

-   `familia` no contiene `organizacion_id` ni
    `id_organizacion_creadora`.
-   Todas las organizaciones comparten los mismos registros.
-   Los usuarios de una organización no pueden modificar el catálogo por
    el simple hecho de pertenecer a ella.
-   La administración requiere autorización global explícita conforme al
    sistema de permisos existente.
-   La autorización debe validarse en backend.

## 5. Id

-   Clave primaria generada mediante la estrategia ya utilizada por
    PostgreSQL en el proyecto.
-   No puede ser proporcionada por el cliente al crear.
-   No puede modificarse.
-   Las relaciones futuras utilizarán `familia.id`, no el nombre.

## 6. Nombre

`nombre` es obligatorio.

-   Aplicar `Trim` antes de validar y persistir.
-   Rechazar `NULL`, vacío o valores compuestos únicamente por espacios.
-   Longitud propuesta: `varchar(100)`; contrastar con las convenciones
    existentes antes de implementar.
-   Debe ser único globalmente, incluidos los registros inactivos.
-   La comparación ignora mayúsculas y minúsculas: `Monturas` y
    `monturas` son duplicados.
-   No modificar automáticamente la capitalización.
-   La aplicación valida para dar un error comprensible y PostgreSQL
    garantiza la unicidad ante concurrencia.
-   Se propone un índice único compatible con PostgreSQL sobre
    `lower(nombre)`.

Al editar, la comprobación de duplicidad debe excluir la propia familia.

## 7. Descripcion

-   Es opcional y admite `NULL`.
-   Aplicar `Trim` si se proporciona.
-   Si queda vacía tras normalizarla, almacenarla como `NULL`.
-   No participa en la identidad ni en la unicidad.
-   Tipo propuesto: `text`.

## 8. Activo

-   Una familia nueva se crea con `activo = true`.
-   La desactivación es lógica; no se elimina físicamente.
-   El listado debe admitir filtro por `activo=true|false`.
-   El comportamiento predeterminado del listado debe seguir la
    convención de los catálogos existentes. Si no existe convención,
    mostrar por defecto solo familias activas.
-   Los usuarios autorizados pueden consultar familias inactivas.
-   Desactivar una familia no debe eliminar ni modificar productos
    existentes que la referencien.
-   La futura implementación de `Producto` debe impedir asignar familias
    inactivas a productos nuevos.
-   Reactivar establece `activo = true` sin modificar el ID ni la fecha
    de creación.

## 9. FechaCreacion

-   Se genera automáticamente al crear el registro.
-   Tipo PostgreSQL propuesto: `timestamp with time zone`.
-   Se maneja en UTC.
-   No puede recibirse del cliente ni modificarse mediante edición o
    cambio de estado.
-   Reutilizar la convención de fechas existente en el proyecto.

## 10. Normalización

Antes de validar y persistir:

-   `nombre` → `Trim`.
-   `descripcion` → `Trim`; si queda vacía, almacenar `NULL`.

No modificar la capitalización. La comparación de unicidad del nombre
ignora mayúsculas y minúsculas.

## 11. Unicidad

El nombre debe ser único en todo el catálogo, incluso frente a familias
inactivas. La garantía se implementa tanto en la lógica de aplicación
como en PostgreSQL.

Ejemplos:

-   No puede existir más de una familia llamada `Monturas`.
-   `Monturas` y `monturas` se consideran duplicados.
-   Una familia inactiva llamada `Monturas` impide crear otra con el
    mismo nombre.

Los conflictos de unicidad concurrentes deben convertirse en respuestas
controladas.

## 12. Crear

-   Requiere autorización para administrar el catálogo global.
-   Acepta `nombre` y `descripcion`.
-   No acepta `id`, `activo` ni `fecha_creacion`.
-   Normaliza y valida los campos.
-   Establece `activo = true`.
-   Genera `fecha_creacion` automáticamente.
-   Rechaza nombres duplicados, aunque la familia existente esté
    inactiva.

## 13. Obtener por Id

-   Devuelve la familia si existe.
-   Los administradores autorizados pueden consultar familias activas e
    inactivas.
-   Si no existe, devuelve `404 Not Found`.
-   No modifica el registro.
-   Los permisos de lectura siguen la política existente; no habilitar
    acceso público sin decisión explícita.

## 14. Listar

-   Permite listar familias.
-   Admite filtro opcional `activo=true|false`.
-   Si no se indica filtro, seguir las convenciones existentes; si no
    hay una, listar solo activas por defecto.
-   Orden estable propuesto: `nombre` y luego `id`.
-   Búsqueda y paginación seguirán los patrones existentes, si los hay.
    No introducir un mecanismo distinto sin necesidad.

## 15. Editar

Permite modificar únicamente `nombre` y `descripcion`.

No permite modificar `id`, `activo` ni `fecha_creacion`.

-   Requiere autorización global.
-   Aplica normalización y validaciones.
-   Comprueba unicidad sin distinguir mayúsculas/minúsculas e incluyendo
    familias inactivas.
-   Excluye el registro actual de la comprobación de duplicidad.
-   Si la familia no existe, devuelve `404 Not Found`.

## 16. Desactivar

Cambia `activo = false`.

-   Requiere autorización global.
-   No elimina físicamente el registro.
-   No modifica otros campos.
-   No elimina ni modifica productos asociados.
-   Si no existe, devuelve `404 Not Found`.
-   Repetir la operación debe manejarse de forma coherente con las
    convenciones existentes.

## 17. Reactivar

Cambia `activo = true`.

-   Requiere autorización global.
-   No modifica el ID ni la fecha de creación.
-   Si no existe, devuelve `404 Not Found`.
-   Si ya está activa, manejar la solicitud de acuerdo con las
    convenciones existentes.

## 18. API

Las rutas definitivas deben seguir las convenciones de `Optica.Api` y de
los módulos `Proveedor` y `Laboratorio`.

Rutas propuestas:

-   Crear: `POST /api/familias`
-   Listar: `GET /api/familias`
-   Obtener: `GET /api/familias/{id}`
-   Editar: `PUT /api/familias/{id}`
-   Desactivar: `PATCH /api/familias/{id}/desactivar`
-   Reactivar: `PATCH /api/familias/{id}/reactivar`

El listado puede aceptar `activo=true|false`. No crear rutas distintas
de las convenciones existentes sin motivo.

## 19. Autenticación y Autorización

-   Reutilizar el sistema de autenticación y autorización existente.
-   Crear, editar, desactivar y reactivar requieren permiso explícito
    para administrar el catálogo global.
-   Pertenecer a una organización no concede ese permiso
    automáticamente.
-   La autorización se valida en backend, no solo en la interfaz.
-   No crear un mecanismo de autenticación paralelo.
-   Si la política de lectura no está definida, documentar la decisión
    antes de habilitar acceso público o de usuarios tenant.

## 20. DTOs

### CrearFamiliaDto

Campos: `nombre`, `descripcion`.

No aceptar `id`, `activo` ni `fecha_creacion`.

### ActualizarFamiliaDto

Campos editables: `nombre`, `descripcion`.

No aceptar `id`, `activo` ni `fecha_creacion`.

### FamiliaDto

Exponer `id`, `nombre`, `descripcion`, `activo` y `fecha_creacion`.

Los nombres exactos y la serialización JSON deben seguir las
convenciones existentes del proyecto.

## 21. Validaciones

Validar como mínimo:

-   Nombre ausente, vacío o compuesto por espacios.
-   Nombre que excede la longitud máxima.
-   Nombre duplicado con igual o distinta capitalización.
-   Nombre duplicado de una familia inactiva.
-   Edición, desactivación o reactivación de una familia inexistente.
-   Usuario sin autenticación cuando corresponda.
-   Usuario sin autorización global.
-   Conflictos de unicidad por solicitudes concurrentes.

Los errores previsibles no deben llegar como excepciones no controladas.

## 22. Persistencia

Tabla: `familia`.

  ----------------------------------------------------------------------------
  Columna                 Tipo propuesto               Restricción
  ----------------------- ---------------------------- -----------------------
  `id`                    `integer`                    PK, autogenerado

  `nombre`                `varchar(100)`               NOT NULL, único sin
                                                       distinguir
                                                       mayúsculas/minúsculas

  `descripcion`           `text`                       NULL permitido

  `activo`                `boolean`                    NOT NULL, default
                                                       `true`

  `fecha_creacion`        `timestamp with time zone`   NOT NULL
  ----------------------------------------------------------------------------

No existe FK hacia `organizacion`, porque el catálogo es global. La FK
futura `producto.familia_id → familia.id` se definirá en el SPEC de
producto, salvo que ya exista en el esquema real.

## 23. EF Core y Migración

-   Implementar `Familia` siguiendo las convenciones de Domain.
-   Configurar EF Core con el patrón existente.
-   Crear una migración específica para `familia` y sus índices.
-   Revisar el SQL generado antes de aplicar.
-   Comprobar el esquema real y el historial de migraciones para evitar
    duplicados o divergencias.
-   No crear manualmente la tabla en DBeaver si EF Core Migrations
    administra el esquema.
-   No modificar tablas o migraciones ajenas.
-   No aplicar la migración a producción como parte de esta tarea.

## 24. Arquitectura

Respetar la arquitectura existente:

-   **Domain:** entidad `Familia` y reglas propias.
-   **Application:** casos de uso, validaciones y DTOs según los
    patrones actuales.
-   **Infrastructure:** configuración EF Core, persistencia, índices y
    migración.
-   **API:** endpoints, autorización y respuestas HTTP.

Inspeccionar `Proveedor`, `Laboratorio` y otros catálogos ya
implementados. Reutilizar los patrones existentes y no introducir
paquetes o abstracciones sin necesidad concreta. Domain no debe depender
de ASP.NET Core, EF Core, PostgreSQL ni HTTP.

## 25. Manejo de Errores

Seguir el formato de errores existente.

-   Datos inválidos → `400 Bad Request`.
-   Familia inexistente → `404 Not Found`.
-   Nombre duplicado → `409 Conflict` o el código estándar del proyecto.
-   Sin autenticación → `401 Unauthorized`.
-   Sin autorización → `403 Forbidden`.

No exponer trazas, consultas SQL ni detalles internos de PostgreSQL.
Convertir los conflictos de unicidad en errores controlados.

## 26. Domain Tests

Probar:

-   Creación válida.
-   Rechazo de nombre vacío.
-   Normalización de espacios.
-   Rechazo de nombre demasiado largo.
-   Descripción opcional.
-   Estado inicial `activo = true`.
-   Reglas de dominio e inmutabilidad que correspondan a la entidad.

La unicidad persistente debe probarse también en Application e
Integration, porque depende de los datos existentes y de PostgreSQL.

## 27. Application Tests

Probar:

-   Creación exitosa.
-   Rechazo de nombre duplicado.
-   Rechazo de nombre que difiere solo por capitalización.
-   Rechazo de duplicado de una familia inactiva.
-   Listado y filtro por estado.
-   Consulta por ID.
-   Familia inexistente.
-   Edición de nombre y descripción.
-   Edición con nombre ya utilizado.
-   Desactivación y reactivación.
-   Rechazo de operaciones sin autorización, según la estructura
    existente.

## 28. Integration Tests

Utilizar PostgreSQL real para validar restricciones. No usar EF Core
InMemory como sustituto de integración.

Probar:

-   Creación persistida.
-   Generación de ID.
-   Valor predeterminado de `activo`.
-   Generación y persistencia de `fecha_creacion`.
-   Restricción de unicidad.
-   Unicidad sin distinguir mayúsculas/minúsculas.
-   Unicidad que incluye familias inactivas.
-   Manejo controlado de conflictos concurrentes, si la infraestructura
    permite probarlos de forma fiable.
-   Aplicación de la migración.
-   Consulta de familias activas e inactivas.
-   Respuestas HTTP para datos inválidos, recurso inexistente y nombre
    duplicado, si existen pruebas de API.

## 29. Fuera de Alcance

No implementar en esta iteración:

-   Entidad `Producto` ni asociación con familia.
-   Atributos de monturas, lunas o lentes de contacto.
-   Catálogos de material, diseño, focalidad, tecnología, índice de
    refracción o tratamiento.
-   Familias privadas por organización.
-   Precios, inventario, tiendas, vitrinas o movimientos.
-   Importación masiva.
-   Eliminación física.
-   Cambios de autenticación global ajenos al módulo.

## 30. Criterios de Aceptación

1.  Existe la entidad `Familia` y la tabla `familia`.
2.  La tabla contiene `id`, `nombre`, `descripcion`, `activo` y
    `fecha_creacion`.
3.  El catálogo es global y no tiene `organizacion_id` ni
    `id_organizacion_creadora`.
4.  El ID se genera mediante la estrategia existente.
5.  El nombre es obligatorio, normalizado con `Trim` y no vacío.
6.  La longitud máxima del nombre está definida y validada.
7.  El nombre es único globalmente, sin distinguir
    mayúsculas/minúsculas.
8.  La unicidad incluye familias inactivas y está protegida en
    PostgreSQL.
9.  La descripción es opcional y los valores vacíos se guardan como
    `NULL`.
10. Una familia nueva se crea activa.
11. `fecha_creacion` se genera automáticamente y no puede modificarse
    desde el cliente.
12. Se puede crear, listar, consultar y editar una familia.
13. Se puede filtrar el listado por estado.
14. Se puede desactivar y reactivar una familia.
15. La desactivación no elimina físicamente el registro.
16. La administración requiere autorización global explícita.
17. Los usuarios tenant no pueden modificar el catálogo por defecto.
18. Las rutas siguen las convenciones existentes.
19. Los errores se devuelven de forma controlada.
20. Los tests de Domain pasan.
21. Los tests de Application pasan.
22. Los tests de integración contra PostgreSQL real pasan.
23. La migración se revisa antes de aplicarse.
24. El build termina correctamente.
25. No se implementan funcionalidades fuera de este SPEC.

## 31. Instrucciones para el Agente

Antes de implementar:

1.  Leer este SPEC completo.
2.  Inspeccionar las implementaciones de `Proveedor` y `Laboratorio`.
3.  Revisar las convenciones de entidades, DTOs, endpoints,
    autorización, errores y pruebas.
4.  Verificar si ya existe una tabla o entidad equivalente a `familia`.
5.  Inspeccionar el esquema real de PostgreSQL y las migraciones.
6.  Contrastar la longitud de nombres y el manejo de fechas con las
    convenciones existentes.
7.  Informar discrepancias relevantes antes de cambios estructurales.

Durante la implementación:

-   Respetar este SPEC.
-   No cambiar decisiones de negocio sin autorización.
-   No modificar módulos no relacionados.
-   No aplicar migraciones en producción.
-   Revisar el SQL de la migración.
-   Ejecutar los tests pertinentes.
-   Informar archivos modificados, migración creada, pruebas ejecutadas
    y decisiones pendientes.

Si una decisión de este SPEC contradice una convención existente en el
código, informar la discrepancia antes de introducir un patrón nuevo.

## 32. Decisiones Pendientes

Antes de implementar, contrastar con el proyecto:

-   Si `varchar(100)` coincide con la convención de longitudes
    existente.
-   Si el listado por defecto muestra solo registros activos o todos.
-   Qué política de lectura se aplica a los catálogos globales.
-   Qué convención de rutas se utiliza para activar y desactivar.
-   Qué estrategia de generación de IDs y fechas está configurada.

La unicidad del nombre sin distinguir mayúsculas/minúsculas queda
propuesta en este SPEC. Si el proyecto ya define otra convención para
catálogos, debe señalarse antes de implementar.
