# SPEC --- UbicacionInventario

> **Nota de implementación (2026-10-23).** Módulo implementado. Las decisiones pendientes de §25 se resolvieron y documentaron en `docs/analisis/ubicacion-inventario.md`: nombre `text` sin límite inventado, normalización `Trim` + `ToUpperInvariant`, listado con filtro `activo`, autorización por `usuario_tienda`, ruta `/api/tiendas/{tiendaId}/ubicaciones-inventario` y columna `tienda_id` según la convención del proyecto. Migración `20261023122921_AddUbicacionInventario`, aplicada únicamente en `optica_test`.

## 1. Propósito

`UbicacionInventario` representa un espacio físico dentro de una tienda
que permite organizar los productos por grupos para controlar sus
existencias.

Una ubicación puede representar una vitrina, estante, módulo, almacén u
otro espacio que el responsable de la tienda identifique mediante un
nombre.

Cada tienda organiza sus ubicaciones según las características de su
local. El sistema no debe crear ubicaciones automáticamente ni imponer
una distribución física predeterminada.

El propósito de esta entidad es permitir que el inventario pueda
revisarse y administrarse por ubicación física, por ejemplo, realizar un
conteo de una vitrina específica o identificar las monturas que
pertenecen a un módulo.

Este SPEC define la gestión de las ubicaciones. El detalle del stock,
los movimientos, los conteos físicos y el etiquetado se definirán en el
SPEC general de inventario.

------------------------------------------------------------------------

## 2. Entidad

``` text
UbicacionInventario
├── id
├── nombre
├── idtienda
├── activo
└── fecha_creacion
```

### Descripción de campos

  -----------------------------------------------------------------------
  Campo                               Descripción
  ----------------------------------- -----------------------------------
  `id`                                Identificador de la ubicación.

  `nombre`                            Nombre asignado por el responsable
                                      de la tienda.

  `idtienda`                          Identificador de la tienda a la que
                                      pertenece la ubicación.

  `activo`                            Indica si la ubicación está activa.

  `fecha_creacion`                    Fecha y hora en que se creó la
                                      ubicación.
  -----------------------------------------------------------------------

Los tipos concretos, longitudes, nulabilidad y valores por defecto deben
seguir las convenciones existentes en el proyecto. Antes de implementar,
revisar las entidades, configuraciones EF Core y migraciones
relacionadas.

------------------------------------------------------------------------

## 3. Relación con Tienda

La relación es:

``` text
Tienda 1 ─── N UbicacionInventario
```

Reglas:

-   `idtienda` es obligatorio.
-   Una ubicación pertenece exclusivamente a una tienda.
-   Una tienda puede tener múltiples ubicaciones.
-   Una tienda puede no tener ubicaciones.
-   Las ubicaciones son creadas manualmente por usuarios autorizados.
-   No se crea automáticamente una ubicación al crear una tienda.
-   La tienda propietaria no puede cambiarse mediante una actualización
    ordinaria de la ubicación.
-   La ubicación solo puede consultarse y manipularse dentro del
    contexto autorizado de la organización y tienda correspondientes.

------------------------------------------------------------------------

## 4. Organización y aislamiento multi-tenant

La tienda pertenece a una organización dentro de la plataforma SaaS. Por
ello, las ubicaciones deben respetar el aislamiento existente entre
organizaciones y tiendas.

Reglas:

-   El backend debe comprobar que la tienda existe.
-   El backend debe comprobar que el usuario autenticado está autorizado
    para operar sobre la tienda.
-   No se debe confiar únicamente en un identificador enviado por el
    frontend.
-   Un usuario no puede consultar ni manipular ubicaciones de una tienda
    no autorizada.
-   No se debe permitir acceder a ubicaciones de otra organización
    modificando un ID en la ruta.
-   Las operaciones por ID deben comprobar la pertenencia de la
    ubicación a la tienda y organización autorizadas.
-   Deben reutilizarse las políticas, `IUsuarioContext`, las
    asignaciones usuario-tienda y los patrones de autorización
    existentes en el proyecto.
-   No se debe inventar un mecanismo de autorización alternativo si ya
    existe uno equivalente.

Si una ubicación no existe o no pertenece al ámbito autorizado, se debe
seguir el comportamiento de aislamiento y respuesta de errores
establecido por la API actual. No se debe revelar información de
recursos pertenecientes a otra organización.

------------------------------------------------------------------------

## 5. Creación manual de ubicaciones

Las ubicaciones son creadas manualmente por el usuario autorizado de
cada tienda.

Ejemplos de nombres:

-   `VITRINA PRINCIPAL`
-   `VITRINA DE SOL`
-   `ESTANTE 02`
-   `MODULO DE LUNAS`
-   `ALMACEN POSTERIOR`

Estos ejemplos son ilustrativos; no constituyen un catálogo cerrado.

Reglas:

-   El sistema no debe crear ubicaciones por defecto.
-   El sistema no debe exigir que una tienda tenga una ubicación.
-   El usuario puede crear las ubicaciones que necesite para organizar
    su local.
-   El nombre puede describir cualquier grupo físico que el responsable
    utilice para organizar el inventario.
-   No se define en esta iteración un catálogo obligatorio de tipos como
    vitrina, estante o almacén.
-   El nombre es la identificación principal visible para el usuario.

------------------------------------------------------------------------

## 6. Nombre

`nombre` es obligatorio.

Reglas acordadas:

-   No puede ser nulo.
-   No puede estar vacío después de aplicar `Trim`.
-   El backend elimina los espacios al inicio y al final.
-   El backend convierte el nombre a mayúsculas antes de validar la
    unicidad y persistirlo.
-   La normalización debe ser independiente de la cultura del servidor.
-   El nombre normalizado es el que se almacena y devuelve en las
    respuestas de la API.
-   El frontend puede convertir el texto a mayúsculas mientras el
    usuario escribe, pero esa conversión es solo una ayuda de interfaz.
-   La integridad no debe depender del frontend.

Ejemplos:

  Valor recibido        Valor almacenado
  --------------------- ---------------------
  `Vitrina Principal`   `VITRINA PRINCIPAL`
  `vitrina principal`   `VITRINA PRINCIPAL`
  `Vitrina Principal`   `VITRINA PRINCIPAL`
  `Estante 02`          `ESTANTE 02`

No se han definido reglas para eliminar o comprimir espacios internos,
aceptar o rechazar caracteres especiales ni una longitud máxima
específica. Antes de implementar, revisar las convenciones existentes
del proyecto. Si no hay una convención, informar el punto pendiente en
lugar de inventar una regla de negocio.

------------------------------------------------------------------------

## 7. Unicidad del nombre

El nombre debe ser único dentro de una misma tienda.

La unicidad se define mediante:

``` text
idtienda
nombre
```

Conceptualmente:

``` sql
UNIQUE (idtienda, nombre)
```

Ejemplo:

Dentro de la Tienda A, no se pueden registrar dos ubicaciones cuyo
nombre normalizado sea `VITRINA PRINCIPAL`.

La Tienda B sí puede tener una ubicación llamada `VITRINA PRINCIPAL`.

La unicidad debe protegerse en dos niveles:

1.  En la lógica de aplicación, para proporcionar un error entendible.
2.  En PostgreSQL mediante una restricción o índice único, como garantía
    de integridad incluso ante solicitudes concurrentes.

La comprobación de unicidad se realiza después de normalizar el nombre.

En una actualización, la comprobación debe excluir la propia ubicación
que se está modificando.

Si se produce un conflicto de unicidad, la API debe responder con el
código de conflicto utilizado por las convenciones del proyecto; se
propone `409 Conflict`.

------------------------------------------------------------------------

## 8. Id

-   Es generado por PostgreSQL según las convenciones existentes.
-   No puede ser proporcionado por el cliente al crear.
-   No puede modificarse mediante una actualización.
-   El tipo de dato debe seguir el patrón usado por las entidades
    existentes.

------------------------------------------------------------------------

## 9. IdTienda

-   Es obligatorio.
-   Debe corresponder a una tienda existente.
-   La tienda debe pertenecer a la organización autorizada para la
    operación.
-   El usuario debe estar autorizado para operar sobre esa tienda.
-   No puede cambiarse mediante la actualización ordinaria de una
    ubicación.
-   El backend debe obtener y validar la tienda objetivo de acuerdo con
    el patrón de contexto y autorización existente.

El contrato final debe evitar que un usuario pueda crear una ubicación
en otra tienda cambiando un identificador enviado por el cliente.

La ruta exacta y la fuente de la tienda objetivo deben alinearse con los
endpoints y el `IUsuarioContext` existentes antes de implementar.

------------------------------------------------------------------------

## 10. Activo

`activo` indica si la ubicación está disponible para su uso operativo.

Reglas:

-   Una ubicación nueva se crea activa, salvo que las convenciones
    existentes del proyecto definan otro comportamiento que deba
    revisarse antes de implementar.
-   La desactivación es lógica.
-   La ubicación no se elimina físicamente mediante las operaciones
    normales.
-   La reactivación cambia `activo` a `true`.
-   Desactivar una ubicación no debe borrar el registro ni eliminar su
    historial.
-   La regla para desactivar una ubicación que todavía contiene stock
    queda pendiente de definición en el SPEC general de inventario.
-   No debe asumirse que desactivar una ubicación descuenta, transfiere
    o elimina existencias.

------------------------------------------------------------------------

## 11. FechaCreacion

-   Se genera automáticamente al crear la ubicación.
-   Debe seguir la convención de almacenamiento de fechas del proyecto.
-   No puede ser proporcionada por el cliente al crear.
-   No puede modificarse mediante una actualización.
-   Si el proyecto almacena fechas en UTC, esta entidad debe seguir la
    misma convención.

------------------------------------------------------------------------

## 12. Normalización

Antes de validar y persistir:

``` text
nombre → Trim
nombre → Mayúsculas
```

La normalización se realiza en el backend y se aplica tanto al crear
como al actualizar una ubicación.

El frontend puede mostrar el nombre en mayúsculas mientras se escribe,
pero el backend es la autoridad final.

No se debe cambiar la capitalización de otros datos de la aplicación
como consecuencia de esta regla; aplica únicamente al nombre de la
ubicación de inventario.

------------------------------------------------------------------------

## 13. Operaciones

### Crear

Crear una ubicación asociada a una tienda autorizada.

### Obtener por ID

Obtener una ubicación específica dentro del ámbito autorizado de tienda
y organización.

### Listar

Obtener las ubicaciones de una tienda autorizada.

El comportamiento respecto a ubicaciones inactivas debe permitir su
administración; el filtro exacto y el comportamiento por defecto deben
seguir el contrato acordado para la API antes de implementar.

### Editar

Permitir modificar el nombre de la ubicación.

No permite modificar:

-   `id`
-   `idtienda`
-   `fecha_creacion`

El nombre se normaliza y se valida de nuevo.

### Desactivar

Cambiar:

``` text
activo = false
```

No se elimina físicamente la ubicación.

### Reactivar

Cambiar:

``` text
activo = true
```

La ubicación vuelve a estar activa, sujeta a las reglas que se definan
para el inventario general.

------------------------------------------------------------------------

## 14. API

La gestión de ubicaciones pertenece al contexto autenticado de una
tienda y organización.

La ruta base propuesta es:

``` text
/api/tiendas/{tiendaId}/ubicaciones-inventario
```

Esta ruta es una propuesta funcional y debe contrastarse con las
convenciones de los controladores actuales antes de implementarse.

### Crear

``` http
POST /api/tiendas/{tiendaId}/ubicaciones-inventario
```

### Listar

``` http
GET /api/tiendas/{tiendaId}/ubicaciones-inventario
```

### Obtener por ID

``` http
GET /api/tiendas/{tiendaId}/ubicaciones-inventario/{id}
```

### Editar

``` http
PUT /api/tiendas/{tiendaId}/ubicaciones-inventario/{id}
```

### Desactivar

``` http
PATCH /api/tiendas/{tiendaId}/ubicaciones-inventario/{id}/desactivar
```

### Reactivar

``` http
PATCH /api/tiendas/{tiendaId}/ubicaciones-inventario/{id}/reactivar
```

No se deben implementar rutas duplicadas si el proyecto ya tiene un
patrón equivalente. Los métodos, rutas, DTO y códigos de respuesta
finales deben mantener coherencia con la API existente.

------------------------------------------------------------------------

## 15. Autenticación y autorización

-   Todos los endpoints requieren autenticación válida.
-   Las operaciones deben ejecutarse bajo el contexto autorizado de la
    organización y tienda.
-   El backend no debe confiar únicamente en un `tiendaId` enviado por
    el frontend.
-   La autorización debe seguir las políticas y los servicios de
    contexto existentes.
-   Un usuario no puede crear, consultar, editar, desactivar ni
    reactivar ubicaciones de una tienda para la que no tenga
    autorización.
-   No se deben exponer excepciones internas, cadenas de conexión ni
    detalles de PostgreSQL.

------------------------------------------------------------------------

## 16. DTOs

Los DTO deben seguir las convenciones existentes de nombres y
serialización.

### CrearUbicacionInventarioDto

Debe contener únicamente los datos editables que el usuario proporciona:

``` text
nombre
```

No debe aceptar como valores confiables desde el cuerpo:

-   `id`
-   `idtienda`
-   `activo`
-   `fecha_creacion`

`tiendaId` se resuelve y valida mediante la ruta y el contexto de
autorización.

### EditarUbicacionInventarioDto

Debe contener:

``` text
nombre
```

No debe permitir modificar:

-   `id`
-   `idtienda`
-   `activo`
-   `fecha_creacion`

La activación y desactivación se gestionan mediante sus operaciones
específicas.

### UbicacionInventarioDto

Debe devolver, como mínimo:

``` text
id
nombre
idtienda
activo
fecha_creacion
```

La representación exacta de fechas y nombres debe seguir las
convenciones actuales de la API.

------------------------------------------------------------------------

## 17. Errores

Los errores deben seguir el formato común utilizado por la API.

Casos esperados:

  -----------------------------------------------------------------------
  Caso                                Respuesta propuesta
  ----------------------------------- -----------------------------------
  Sin autenticación o token inválido  `401 Unauthorized`

  Usuario autenticado sin             Según la política existente
  autorización                        (`403 Forbidden` o el
                                      comportamiento de aislamiento
                                      establecido)

  Tienda inexistente o fuera del      `404 Not Found`, si ese es el
  ámbito autorizado                   patrón de aislamiento actual

  Ubicación inexistente o fuera del   `404 Not Found`
  ámbito autorizado                   

  Nombre vacío o datos inválidos      `400 Bad Request`

  Nombre duplicado dentro de la       `409 Conflict`
  tienda                              
  -----------------------------------------------------------------------

Los códigos propuestos deben confirmarse contra los patrones ya
existentes. No se debe revelar si una ubicación existe en otra
organización o tienda cuando eso viole el aislamiento multi-tenant.

Los errores no deben exponer excepciones internas ni detalles de
PostgreSQL.

------------------------------------------------------------------------

## 18. Persistencia

Tabla:

``` text
ubicacion_inventario
```

Columnas:

``` text
id
nombre
idtienda
activo
fecha_creacion
```

Relación:

``` text
ubicacion_inventario.idtienda → tienda.id
```

Debe existir una restricción de integridad referencial con la tabla de
tiendas.

Debe existir una restricción única sobre:

``` text
(idtienda, nombre)
```

Debe existir un índice sobre `idtienda` si no queda cubierto de forma
adecuada por la restricción y según las convenciones de indexación del
proyecto.

La estrategia de eliminación de una tienda no debe permitir borrar
accidentalmente ubicaciones o inventario asociado. El comportamiento
exacto de borrado debe seguir las restricciones y convenciones del
modelo existente; no se debe introducir cascada destructiva sin una
regla aprobada.

------------------------------------------------------------------------

## 19. Arquitectura

La implementación debe seguir la arquitectura existente de la solución.

### Domain

Debe contener:

-   `UbicacionInventario`
-   Reglas de dominio propias de la ubicación, si corresponden a los
    patrones actuales.

El dominio no debe depender de ASP.NET Core, EF Core, PostgreSQL, HTTP
ni JWT.

### Application

Debe contener, siguiendo las convenciones del proyecto:

-   DTOs de creación, edición y respuesta.
-   Servicio o casos de uso de ubicaciones.
-   Interfaces de repositorio necesarias.
-   Validaciones y coordinación de operaciones.

### Infrastructure

Debe contener:

-   Configuración EF Core de `UbicacionInventario`.
-   Repositorio, si el proyecto utiliza repositorios para entidades
    equivalentes.
-   Relación con Tienda.
-   Restricción única e índices.
-   Migración correspondiente.

### API

Debe contener el controlador o endpoint correspondiente, manteniéndolo
delgado y reutilizando autenticación, autorización y manejo de errores
existentes.

No introducir patrones arquitectónicos nuevos solo para este módulo.

------------------------------------------------------------------------

## 20. Pruebas de dominio

Probar como mínimo:

-   Creación válida de una ubicación.
-   Nombre obligatorio.
-   Rechazo de nombre nulo, vacío o compuesto solo por espacios, según
    el contrato del dominio.
-   Normalización de espacios exteriores y mayúsculas, en el componente
    donde el proyecto ubique esa responsabilidad.
-   Estado activo inicial según la regla acordada.
-   Desactivación.
-   Reactivación.
-   Inmutabilidad conceptual del identificador, tienda y fecha de
    creación en las operaciones de edición.

No duplicar en el dominio reglas que, por la arquitectura existente,
pertenecen exclusivamente a persistencia o infraestructura.

------------------------------------------------------------------------

## 21. Pruebas de aplicación

Probar como mínimo:

-   Creación de una ubicación para una tienda válida y autorizada.
-   Tienda inexistente.
-   Usuario sin autorización sobre la tienda.
-   Nombre normalizado antes de guardar.
-   Nombre vacío o inválido.
-   Nombre duplicado en la misma tienda.
-   Mismo nombre permitido en tiendas diferentes.
-   Obtención por ID.
-   Ubicación inexistente.
-   Aislamiento entre tiendas y organizaciones.
-   Listado de ubicaciones de la tienda correcta.
-   Actualización del nombre.
-   Actualización conservando el nombre actual sin falso duplicado.
-   Actualización al nombre de otra ubicación de la misma tienda.
-   Desactivación y reactivación.
-   Confirmación de que las operaciones no permiten modificar `idtienda`
    ni `fecha_creacion`.

------------------------------------------------------------------------

## 22. Pruebas de integración

Utilizar PostgreSQL real conforme a las convenciones del proyecto; no
usar EF Core InMemory para afirmar que se han probado las restricciones
reales de PostgreSQL.

Probar como mínimo:

-   Creación persistida de una ubicación.
-   Persistencia de los cinco campos.
-   Normalización almacenada del nombre.
-   Restricción única compuesta `(idtienda, nombre)`.
-   Mismo nombre permitido en tiendas diferentes.
-   Rechazo de nombre duplicado normalizado en una misma tienda.
-   Relación con una tienda existente.
-   Rechazo de acceso a ubicaciones de otra tienda u organización.
-   Listado y consulta por ID.
-   Actualización del nombre.
-   Desactivación y reactivación.
-   Confirmación de que la desactivación no elimina físicamente la
    ubicación.
-   Manejo de conflicto de unicidad sin exponer detalles internos de
    PostgreSQL.

------------------------------------------------------------------------

## 23. Migraciones

Antes de crear una migración:

1.  Revisar las entidades, configuraciones EF Core, migraciones y el
    esquema actual.
2.  Comprobar si ya existe una tabla o funcionalidad equivalente.
3.  Seguir las convenciones de nombres, tipos, claves e índices del
    proyecto.
4.  Confirmar explícitamente la cadena de conexión de la base de datos
    de pruebas.
5.  Aplicar y probar la migración únicamente en `optica_test`.
6.  No aplicar migraciones ni ejecutar cambios de esquema sobre
    `optica`.

La migración debe crear la tabla y las restricciones requeridas sin
modificar tablas o datos no relacionados.

Si no puede confirmarse con seguridad la base de datos de destino,
detenerse antes de aplicar la migración y comunicar qué debe
verificarse.

------------------------------------------------------------------------

## 24. Fuera de alcance

Este SPEC no define ni autoriza implementar todavía:

-   Tabla `inventario` y cantidades de stock por producto y ubicación.
-   Entradas, salidas, ventas, devoluciones y ajustes de stock.
-   Transferencias entre ubicaciones o tiendas.
-   Kardex o historial de movimientos.
-   Conteos físicos, conciliaciones y diferencias de inventario.
-   Etiquetado de productos por vitrina o módulo.
-   Regla para desactivar ubicaciones que tengan stock.
-   Eliminación o traslado automático de existencias al desactivar una
    ubicación.
-   Catálogo obligatorio de tipos de ubicación.
-   Creación automática de ubicaciones.
-   Cambios en autenticación, usuarios, roles o permisos.
-   Eliminación física de ubicaciones mediante operaciones normales.

Estos aspectos se definirán en el SPEC general de inventario.

------------------------------------------------------------------------

## 25. Decisiones pendientes antes de implementar

Las siguientes decisiones no están cerradas en la conversación y deben
resolverse o contrastarse con convenciones ya existentes antes de
implementar:

1.  **Longitud máxima del nombre:** revisar si el proyecto tiene una
    convención común. Si no existe, consultar antes de establecer una.
2.  **Caracteres permitidos:** no se ha decidido si se aceptan todos los
    caracteres, signos o espacios internos.
3.  **Listado de ubicaciones inactivas:** definir si se devuelven por
    defecto, se excluyen por defecto o se controlan mediante un filtro.
4.  **Desactivación con stock:** definir en el SPEC general de
    inventario si se bloquea la operación o se requiere una acción
    previa.
5.  **Ruta final y fuente de `tiendaId`:** revisar la API y
    `IUsuarioContext` existentes.
6.  **Formato exacto de errores:** seguir el middleware y los contratos
    actuales de la API.
7.  **Tipos, nulabilidad y valores por defecto:** confirmar con las
    entidades y configuraciones existentes antes de generar la
    migración.

No inventar estas reglas si no están documentadas. Informar los puntos
que requieran decisión del usuario.

------------------------------------------------------------------------

## 26. Criterios de aceptación

1.  Existe la entidad `UbicacionInventario`.
2.  Existe la tabla `ubicacion_inventario`.
3.  La entidad contiene `id`, `nombre`, `idtienda`, `activo` y
    `fecha_creacion`.
4.  Una ubicación pertenece obligatoriamente a una tienda.
5.  Una tienda puede tener múltiples ubicaciones.
6.  Las ubicaciones son creadas manualmente.
7.  No se crea una ubicación automáticamente al registrar una tienda.
8.  El nombre es obligatorio y no puede quedar vacío tras `Trim`.
9.  El backend elimina espacios exteriores y convierte el nombre a
    mayúsculas.
10. El frontend puede ayudar a mostrar el nombre en mayúsculas, pero no
    sustituye la normalización del backend.
11. El nombre se almacena normalizado.
12. El nombre es único dentro de una tienda.
13. El mismo nombre se permite en tiendas diferentes.
14. La unicidad está protegida por una restricción o índice único en
    PostgreSQL.
15. La actualización no produce un falso duplicado cuando se conserva el
    nombre actual.
16. Las operaciones respetan el aislamiento por organización y tienda.
17. El usuario no puede cambiar la tienda propietaria mediante una
    edición ordinaria.
18. La ubicación puede desactivarse y reactivarse sin eliminación
    física.
19. La desactivación no borra por sí misma existencias ni historial.
20. Los DTO no permiten confiar en valores de `id`, `activo` o
    `fecha_creacion` enviados al crear, ni modificar campos inmutables
    en la edición.
21. Las pruebas de dominio y aplicación cubren las reglas acordadas.
22. Las pruebas de integración verifican las restricciones reales en
    PostgreSQL.
23. La compilación y las pruebas se ejecutan y sus resultados se
    informan de forma veraz.
24. La migración se aplica únicamente en `optica_test`.
25. No se implementan funcionalidades fuera de este SPEC.
