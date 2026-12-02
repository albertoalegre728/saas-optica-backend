# SPEC — Tipo de uso

## 1. Propósito

Implementar el catálogo global `tipo_uso`, utilizado para clasificar el tipo de uso de un producto de lentes de contacto mediante la relación `atributo_lente_contacto.id_tipouso`.

El objetivo de este SPEC es definir el comportamiento de dominio, persistencia, API, validaciones, autorización y pruebas antes de implementar. La implementación debe respetar las convenciones actuales de la solución Optica y no debe introducir cambios en módulos ajenos.

## 2. Entidad

Entidad de dominio: `TipoUso`.

Tabla PostgreSQL: `tipo_uso`.

Campos definidos a partir del plano de entidades:

| Campo | Tipo propuesto | Obligatorio | Descripción |
|---|---|---:|---|
| `id` | `integer` | Sí | Identificador generado por la base de datos, según la estrategia existente. |
| `nombre` | `varchar(45)` | Sí | Nombre del tipo de uso. |

El diagrama de referencia muestra únicamente `id` y `nombre`. No agregar columnas como `descripcion`, `activo`, `fecha_creacion` ni `organizacion_id` sin verificar primero una convención existente del proyecto y justificar la discrepancia.

## 3. Alcance

Este SPEC incluye:

- Crear, consultar, listar y editar tipos de uso.
- Validar y normalizar el nombre.
- Evitar nombres duplicados en el catálogo.
- Integrar la entidad con las capas y convenciones existentes.
- Crear la migración y pruebas correspondientes.

Este SPEC no implementa `producto`, `atributo_lente_contacto`, inventario ni otros catálogos. La relación con `atributo_lente_contacto` se implementará cuando corresponda desarrollar esa entidad.

## 4. Catálogo global

`tipo_uso` es un catálogo global compartido por las organizaciones.

La tabla no debe incluir `organizacion_id` ni `id_organizacion_creadora`, salvo que una decisión arquitectónica posterior cambie explícitamente el alcance del catálogo.

Los usuarios de una organización consumen los valores del catálogo, pero no deben poder modificarlos por el solo hecho de estar autenticados como usuarios de esa organización. Las operaciones de escritura deben usar el mecanismo de autorización global que ya exista en el proyecto.

## 5. Id

- Tipo PostgreSQL: `integer`.
- Clave primaria.
- Generación automática mediante la estrategia de identidad que utilice actualmente el proyecto.
- El cliente no puede enviar ni modificar el identificador.
- No se deben asignar IDs manualmente en la lógica de aplicación.

Antes de implementar, revisar las entidades y migraciones existentes para reutilizar la estrategia establecida, sin crear una convención distinta para este catálogo.

## 6. Nombre

`nombre` es el único atributo de negocio definido en el plano actual.

Reglas:

1. Es obligatorio.
2. Debe eliminarse el espacio en blanco al inicio y al final mediante `Trim`.
3. Después de normalizarlo, no puede quedar vacío.
4. Su longitud máxima es de 45 caracteres, de acuerdo con el `VARCHAR(45)` del diagrama de referencia.
5. Debe conservarse la capitalización ingresada; no convertir automáticamente el valor almacenado a mayúsculas o minúsculas.
6. La validación debe ejecutarse en el dominio o en la capa de validación que siga la arquitectura actual, y no depender exclusivamente de la API.
7. El DTO y la base de datos deben mantener límites compatibles.

Si el proyecto utiliza actualmente `text` para los nombres de otros catálogos, documentar esta diferencia antes de cambiar el tipo indicado en el plano. No cambiar silenciosamente el límite de 45 caracteres.

## 7. Descripción

El plano de entidades de referencia no incluye `descripcion` en `tipo_uso`.

Por tanto:

- No agregar una propiedad `Descripcion`.
- No crear una columna `descripcion`.
- Si durante la inspección del esquema existente se descubre que la tabla ya tiene este campo, informar la discrepancia antes de modificar el modelo o generar una migración.

## 8. Estado activo

El plano de referencia no incluye un campo `activo` para `tipo_uso`.

Por tanto, este SPEC no solicita agregarlo ni implementar operaciones de desactivación/reactivación. Si el proyecto tiene una convención transversal que exige `activo` en todos los catálogos, el agente debe detenerse e informar la discrepancia antes de extender el esquema.

## 9. Fecha de creación

El plano de referencia no incluye `fecha_creacion` para `tipo_uso`.

No agregarla dentro de este SPEC salvo que una convención obligatoria y ya aplicada a los catálogos existentes lo requiera. En ese caso, documentar la diferencia antes de realizar cambios.

## 10. Normalización

Al crear o editar:

- Aplicar `Trim` al nombre.
- Rechazar `null`, cadena vacía o texto compuesto únicamente por espacios.
- Conservar la capitalización original del nombre después del `Trim`.
- No normalizar acentos ni eliminar caracteres internos.
- No convertir automáticamente espacios internos múltiples en uno, salvo que exista una regla transversal ya establecida en el proyecto.

Ejemplos:

| Entrada | Resultado |
|---|---|
| `" Diario "` | Se almacena como `"Diario"`. |
| `"Mensual"` | Se almacena como `"Mensual"`. |
| `"   "` | Se rechaza como nombre vacío. |
| `null` | Se rechaza como nombre obligatorio. |

Los ejemplos ilustran la normalización; no constituyen una lista oficial de tipos de uso del negocio.

## 11. Unicidad

El nombre debe ser único globalmente y la comparación debe ignorar diferencias de mayúsculas y minúsculas.

Ejemplo: `Diario` y `diario` deben considerarse duplicados.

Requisitos:

- La aplicación debe comprobar duplicados para devolver un error de negocio claro.
- La base de datos PostgreSQL debe proteger la unicidad para evitar duplicados ante solicitudes concurrentes.
- Se recomienda un índice único funcional sobre `lower(nombre)`, siguiendo el patrón empleado en `familia`, si ese patrón continúa siendo compatible con las convenciones del proyecto.
- El índice debe declararse en la migración con SQL explícito si no existe una representación equivalente en el modelo EF Core.
- La aplicación debe traducir una violación de unicidad de PostgreSQL a un conflicto controlado (`409 Conflict`), sin exponer detalles internos de SQL.
- La comprobación de unicidad debe excluir el registro actual al editar.

Antes de crear el índice, revisar el esquema y los datos de la base de pruebas para detectar duplicados preexistentes. No eliminar ni modificar registros automáticamente.

## 12. Crear

La operación de creación debe:

1. Recibir únicamente el nombre.
2. Validar que el nombre esté presente.
3. Aplicar `Trim`.
4. Validar el máximo de 45 caracteres.
5. Comprobar que no exista un nombre equivalente sin distinguir mayúsculas/minúsculas.
6. Crear la entidad.
7. Persistirla mediante el mecanismo de persistencia existente.
8. Devolver el registro creado con su ID generado.

No se deben aceptar campos de infraestructura ni propiedades no incluidas en el DTO de creación.

## 13. Obtener por Id

Debe existir una operación para obtener un tipo de uso por ID.

- Si existe, devolver sus datos.
- Si no existe, responder `404 Not Found`.
- No devolver errores de base de datos ni excepciones internas al cliente.

## 14. Listar

Debe existir una operación para listar todos los tipos de uso.

Como el modelo de referencia no tiene un campo `activo`, no se necesita filtro por estado.

- La respuesta debe ser estable y ordenada por `nombre` ascendente, salvo que el proyecto tenga una convención de ordenamiento distinta.
- El listado no debe modificar registros.
- Si no hay registros, devolver una lista vacía y no un error.

## 15. Editar

Debe existir una operación para editar el nombre de un tipo de uso existente.

Reglas:

- El ID se recibe por la ruta y no puede cambiarse desde el DTO.
- Aplicar las mismas reglas de validación y normalización que al crear.
- Comprobar unicidad ignorando mayúsculas/minúsculas y excluyendo el propio registro.
- Si el nuevo nombre equivale al nombre actual tras `Trim`, permitir la operación sin producir un falso conflicto.
- Si el ID no existe, responder `404 Not Found`.
- No implementar una operación de edición parcial salvo que sea la convención establecida por la API actual.

## 16. Eliminación

Este SPEC no solicita un endpoint para eliminar tipos de uso.

No implementar eliminación física ni desactivación lógica sin una decisión de dominio explícita. Cuando exista `atributo_lente_contacto`, las referencias a tipos de uso podrán impedir la eliminación física mediante una clave foránea; el comportamiento de borrado se debe definir en el SPEC de esa relación.

## 17. API

Las rutas propuestas son:

| Método | Ruta | Propósito |
|---|---|---|
| `POST` | `/api/tipos-uso` | Crear un tipo de uso. |
| `GET` | `/api/tipos-uso` | Listar todos los tipos de uso. |
| `GET` | `/api/tipos-uso/{id}` | Obtener uno por ID. |
| `PUT` | `/api/tipos-uso/{id}` | Actualizar el nombre. |

Estas rutas son una propuesta inicial. Antes de implementarlas, el agente debe revisar las convenciones de rutas, pluralización y versionado existentes. Si la solución usa otra convención, reutilizarla y documentar la diferencia; no crear un estilo paralelo.

## 18. Autenticación y autorización

Los endpoints deben utilizar el mecanismo de autenticación y autorización existente en la solución.

- Las operaciones de escritura deben requerir autorización para administrar el catálogo global.
- No crear nuevos roles, claims ni políticas solo para este módulo.
- No asumir que `[Authorize]` por sí solo diferencia a un administrador de plataforma de un usuario tenant.
- Revisar cómo se representa actualmente el JWT de plataforma y qué autorización se utiliza en los catálogos globales existentes.
- Si todavía no hay una política específica de administración de catálogos globales, documentar la limitación y seguir la decisión arquitectónica vigente, sin inventar permisos nuevos.

La lectura por usuarios tenant debe seguir la política que ya aplique a los catálogos globales.

## 19. DTOs

Los DTOs deben seguir las convenciones de nombres y ubicación del proyecto.

### CrearTipoUsoDto

- `Nombre`: string obligatorio, máximo 45 caracteres.

### ActualizarTipoUsoDto

- `Nombre`: string obligatorio, máximo 45 caracteres.

### TipoUsoDto

- `Id`: identificador generado.
- `Nombre`: nombre normalizado que se almacenó.

No exponer entidades EF Core directamente en las respuestas HTTP. No incluir `activo`, `descripcion` ni `fecha_creacion`, porque no forman parte del modelo definido en este plano.

## 20. Validaciones

Validaciones mínimas:

- Nombre obligatorio.
- Nombre no vacío después de `Trim`.
- Máximo 45 caracteres después de la normalización.
- Unicidad global sin distinguir mayúsculas/minúsculas.
- ID válido en las rutas.
- Registro existente para consultar o editar.

Los errores de validación deben integrarse con el formato de errores que ya utiliza la API. Evitar introducir un formato de respuesta exclusivo para este módulo.

## 21. Persistencia

La tabla debe llamarse `tipo_uso` y contener inicialmente:

- `id integer` como clave primaria autogenerada.
- `nombre varchar(45) NOT NULL`.

Debe existir un índice único case-insensitive para `nombre`, preferiblemente mediante `lower(nombre)` en PostgreSQL.

No agregar `organizacion_id`, `id_organizacion_creadora`, `descripcion`, `activo` ni `fecha_creacion` sin una discrepancia documentada y una decisión explícita.

## 22. EF Core y migración

- Crear la entidad de dominio y su configuración de persistencia siguiendo las convenciones existentes.
- Registrar la entidad en `DbContext` si la arquitectura actual lo requiere.
- Crear una migración con nombre descriptivo, por ejemplo `AddTipoUso`.
- Inspeccionar el SQL generado antes de considerar la migración terminada.
- Verificar que la migración cree la tabla y el índice único funcional correctamente.
- No modificar migraciones históricas.
- No aplicar la migración a la base `optica` de desarrollo o producción sin autorización expresa del usuario.
- Ejecutar las pruebas de integración contra la base de pruebas configurada para este propósito.

## 23. Arquitectura

Respetar la separación actual de responsabilidades:

- **Domain:** entidad y reglas de negocio propias de `TipoUso`.
- **Application:** casos de uso, validación, contratos y coordinación de persistencia.
- **Infrastructure:** EF Core, configuración de tabla e índice y acceso a PostgreSQL.
- **API:** endpoints, autorización, DTOs y traducción de resultados a HTTP.
- **Tests:** pruebas de dominio, aplicación e integración, ubicadas según la estructura actual.

No agregar patrones, librerías ni capas nuevas si no son necesarias y no siguen la arquitectura existente.

## 24. Manejo de errores

Resultados HTTP esperados:

| Situación | Código esperado |
|---|---:|
| Creación o edición correcta | `200 OK` o `201 Created`, según convención existente |
| Solicitud inválida | `400 Bad Request` |
| Tipo de uso inexistente | `404 Not Found` |
| Nombre duplicado | `409 Conflict` |
| Sin autenticación válida | `401 Unauthorized` |
| Sin autorización suficiente | `403 Forbidden` |

El formato de respuesta debe coincidir con el manejador de errores actual. No exponer mensajes internos de PostgreSQL, SQL ejecutado, stack traces ni datos sensibles.

## 25. Domain Tests

Agregar pruebas de dominio para comprobar, como mínimo:

1. Crear un tipo de uso con nombre válido.
2. Aplicar `Trim` al nombre.
3. Conservar la capitalización.
4. Rechazar nombre nulo.
5. Rechazar nombre vacío.
6. Rechazar nombre compuesto solo por espacios.
7. Rechazar nombre de más de 45 caracteres.
8. Aceptar nombre de exactamente 45 caracteres.
9. Permitir editar con un nombre válido.
10. Rechazar edición con nombre inválido.

Ajustar la cantidad y estilo de pruebas a las convenciones del proyecto sin reducir la cobertura de estas reglas.

## 26. Application Tests

Agregar pruebas de aplicación para comprobar, como mínimo:

1. Crear un tipo de uso correctamente.
2. Rechazar un nombre duplicado ignorando mayúsculas/minúsculas.
3. Rechazar duplicados aunque la capitalización sea distinta.
4. Manejar un conflicto de unicidad originado en persistencia.
5. Listar tipos de uso.
6. Devolver una lista vacía cuando no existen registros.
7. Obtener un tipo de uso existente.
8. Informar que un ID no existe.
9. Editar un tipo de uso.
10. Rechazar la edición con un nombre duplicado de otro registro.
11. Permitir editar conservando el mismo nombre.
12. Rechazar un nombre inválido al editar.
13. Mantener las reglas de autorización según los patrones existentes, donde sea responsabilidad de la capa probada.

## 27. Integration Tests

Agregar pruebas de integración contra PostgreSQL real, siguiendo la infraestructura de tests actual:

1. Crear un registro y verificar ID y nombre persistidos.
2. Confirmar que `Trim` se refleja en el valor persistido.
3. Confirmar que un nombre duplicado case-insensitive produce `409`.
4. Confirmar que un nombre vacío produce `400`.
5. Confirmar que un nombre superior a 45 caracteres produce `400`.
6. Listar registros.
7. Obtener un registro existente.
8. Obtener un registro inexistente y recibir `404`.
9. Editar un registro.
10. Editar un registro inexistente y recibir `404`.
11. Confirmar que un duplicado es rechazado al editar.
12. Confirmar que la base de datos impide duplicados case-insensitive, incluso cuando se intenta insertar directamente sin pasar por la validación de aplicación.
13. Comprobar los resultados de autenticación y autorización de acuerdo con los patrones existentes.

Las pruebas deben aislar los datos entre casos y no depender del contenido de la base `optica`. Usar la base de integración configurada para pruebas.

## 28. Fuera de alcance

No implementar en este SPEC:

- `producto`.
- `atributo_lente_contacto`.
- Atributos o catálogos de lunas y monturas.
- Inventario, vitrinas, movimientos, entradas o salidas.
- Precios por organización.
- Importación masiva de catálogos.
- Eliminación o desactivación de tipos de uso.
- Una lista cerrada de valores comerciales (por ejemplo, diario, quincenal o mensual) sin validar primero los datos reales del negocio.
- Nuevos roles o claims de seguridad.
- Cambios no relacionados con este módulo.

## 29. Criterios de aceptación

1. Existe la entidad `TipoUso` y la tabla `tipo_uso`.
2. La tabla contiene `id` y `nombre`, de acuerdo con el plano de entidades.
3. El catálogo es global y no contiene `organizacion_id`.
4. El ID se genera mediante la estrategia existente.
5. El nombre es obligatorio y se normaliza mediante `Trim`.
6. Se rechazan nombres vacíos o compuestos únicamente por espacios.
7. El nombre conserva la capitalización original.
8. El nombre tiene un máximo de 45 caracteres.
9. El nombre es único globalmente sin distinguir mayúsculas/minúsculas.
10. PostgreSQL protege la unicidad mediante un índice o mecanismo equivalente.
11. Se puede crear, listar, consultar y editar un tipo de uso.
12. Los IDs inexistentes producen `404`.
13. Los nombres duplicados producen un conflicto controlado.
14. Las rutas respetan las convenciones existentes.
15. La autorización reutiliza el mecanismo existente y no introduce roles o claims nuevos.
16. No se agregan columnas que no estén justificadas.
17. Los errores no exponen detalles internos de PostgreSQL.
18. Las pruebas de dominio pasan.
19. Las pruebas de aplicación pasan.
20. Las pruebas de integración contra PostgreSQL real pasan.
21. La migración se inspecciona antes de aplicarse.
22. El build termina correctamente.
23. No se implementan funcionalidades fuera de este SPEC.

## 30. Instrucciones para el Agente

1. Leer este SPEC completo antes de realizar cambios.
2. Inspeccionar las implementaciones existentes de `Familia`, `Proveedor` y `Laboratorio`, así como los catálogos que ya existan.
3. Revisar la estructura de las capas, convenciones de nombres, DTOs, endpoints, validación, autorización y manejo de errores.
4. Verificar si ya existe una entidad o tabla equivalente a `tipo_uso`.
5. Inspeccionar el esquema real de PostgreSQL y el historial de migraciones antes de crear una nueva.
6. Contrastar `varchar(45)` con las convenciones actuales de los catálogos. Si existe una discrepancia relevante, informar antes de cambiar el diseño.
7. Confirmar que el nombre se valida tanto en la aplicación como en la base de datos para la unicidad case-insensitive.
8. No agregar `descripcion`, `activo`, `fecha_creacion` ni campos de organización sin autorización explícita.
9. No modificar módulos ajenos ni corregir deuda técnica no relacionada.
10. Crear la migración, revisar el SQL generado y comprobar el índice funcional.
11. No aplicar la migración a la base `optica`; dejarla pendiente para revisión del usuario.
12. Ejecutar los tests relevantes, `dotnet test Optica.sln` y el build según las convenciones del repositorio.
13. Informar los archivos modificados, nombre de migración, pruebas ejecutadas y resultados.
14. Informar explícitamente cualquier discrepancia encontrada entre este SPEC, el esquema existente y las convenciones del proyecto.
15. No afirmar que una migración fue aplicada si solo fue creada.

## 31. Decisiones pendientes

Antes o durante la implementación, confirmar solo si la inspección del repositorio no permite resolverlo:

1. Si `varchar(45)` debe mantenerse tal como figura en el diagrama o ajustarse a una convención actual obligatoria.
2. Si los endpoints de lectura de catálogos globales siguen el patrón de autorización existente o tienen una política específica.
3. Si la tabla ya existe o hay datos preexistentes que requieran una estrategia de migración.

No bloquear la implementación por decisiones que ya estén resueltas por las convenciones reales del proyecto. Cualquier cambio al modelo definido debe documentarse antes de ejecutarlo.

## 32. Nota de relación futura

Cuando se implemente `atributo_lente_contacto`, deberá definirse la clave foránea desde `atributo_lente_contacto.id_tipouso` hacia `tipo_uso.id`, junto con las reglas de nulabilidad y borrado.

El diagrama sugiere que un atributo de lente de contacto referencia un tipo de uso. Este SPEC no decide si la relación será obligatoria ni el comportamiento de borrado: esas decisiones pertenecen al SPEC de `atributo_lente_contacto` y deben validarse con las reglas reales del negocio.
