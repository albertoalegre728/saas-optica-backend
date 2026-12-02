# SPEC — Focalidad de luna

## 1. Propósito

Implementar el catálogo global `focalidad_luna`, utilizado para clasificar la focalidad de los productos de tipo luna mediante la relación `atributo_luna.id_focalidad`.

Este SPEC define el comportamiento de dominio, persistencia, API, validaciones, autorización y pruebas para implementar el catálogo de acuerdo con el plano de entidades. La implementación debe respetar las convenciones actuales de la solución Optica y no debe introducir cambios en módulos ajenos.

## 2. Entidad

Entidad de dominio propuesta: `FocalidadLuna`.

Tabla PostgreSQL: `focalidad_luna`.

Campos definidos en el plano de entidades:

| Campo | Tipo propuesto | Obligatorio | Descripción |
|---|---|---:|---|
| `id` | `integer` | Sí | Identificador generado por la base de datos, según la estrategia existente. |
| `nombre` | `varchar(45)` | Sí | Nombre de la focalidad. |
| `descripcion` | `varchar(45)` | No especificado en el diagrama como obligatorio; tratar como opcional si coincide con las convenciones actuales. | Descripción de la focalidad. |

El diagrama muestra `descripcion VARCHAR(45)`, pero no permite determinar de forma concluyente su nulabilidad. El agente debe inspeccionar las convenciones existentes y, si no hay una regla que resuelva la duda, informar la discrepancia antes de fijar la nulabilidad.

## 3. Alcance

Este SPEC incluye:

- Crear, consultar, listar y editar focalidades de luna.
- Validar y normalizar `nombre`.
- Validar y normalizar `descripcion` si se incluye como campo editable.
- Evitar nombres duplicados en el catálogo.
- Integrar la entidad con las capas y convenciones existentes.
- Crear una migración y pruebas correspondientes.

Este SPEC no implementa `producto`, `atributo_luna`, inventario ni otros catálogos. La relación con `atributo_luna` se implementará cuando corresponda desarrollar esa entidad.

## 4. Catálogo global

`focalidad_luna` es un catálogo global compartido por las organizaciones.

La tabla no debe incluir `organizacion_id` ni `id_organizacion_creadora`, salvo que una decisión arquitectónica posterior cambie explícitamente el alcance del catálogo.

Los usuarios de una organización consumen los valores del catálogo, pero no deben poder modificarlos por el solo hecho de estar autenticados como usuarios de esa organización. Las operaciones de escritura deben utilizar el mecanismo de autorización global existente en el proyecto.

## 5. Id

- Tipo PostgreSQL: `integer`.
- Clave primaria.
- Generación automática mediante la estrategia de identidad que utilice actualmente el proyecto.
- El cliente no puede enviar ni modificar el identificador.
- No se deben asignar IDs manualmente en la lógica de aplicación.

Antes de implementar, revisar las entidades y migraciones existentes para reutilizar la estrategia establecida.

## 6. Nombre

`nombre` es el nombre visible de la focalidad.

Reglas:

1. Es obligatorio.
2. Aplicar `Trim` para eliminar espacios en blanco al inicio y al final.
3. Después de normalizarlo, no puede quedar vacío.
4. La longitud máxima propuesta es de 45 caracteres, según `VARCHAR(45)` en el diagrama.
5. Conservar la capitalización ingresada; no convertir automáticamente el valor almacenado a mayúsculas o minúsculas.
6. Validar en dominio o en la capa de validación utilizada por el proyecto; no depender exclusivamente de la API.
7. Mantener límites compatibles entre DTO, dominio y base de datos.

Si el proyecto utiliza `text` para los nombres de otros catálogos, documentar la discrepancia antes de cambiar el tipo o el límite que muestra el diagrama.

## 7. Descripción

El plano muestra `descripcion VARCHAR(45)`.

Reglas propuestas, sujetas a la inspección de convenciones del proyecto:

- Permitir que la descripción sea opcional.
- Aplicar `Trim`.
- Si se recibe `null`, conservar `null`.
- Si se recibe una cadena vacía o compuesta únicamente por espacios, normalizarla a `null`.
- Si tiene contenido, conservarlo sin cambiar su capitalización.
- No exceder 45 caracteres si se mantiene el tipo `varchar(45)`.

Como el diagrama no especifica de manera inequívoca la nulabilidad, el agente debe revisar las convenciones actuales. Si no puede resolverlo, debe informar la duda antes de fijar el esquema.

## 8. Estado activo

El plano de referencia no incluye un campo `activo` para `focalidad_luna`.

Por tanto, este SPEC no solicita agregarlo ni implementar operaciones de desactivación/reactivación. Si el proyecto aplica una convención obligatoria que exige `activo` en todos los catálogos, el agente debe documentar la discrepancia y solicitar confirmación antes de extender el esquema.

## 9. Fecha de creación

El plano de referencia no incluye `fecha_creacion` para `focalidad_luna`.

No agregarla dentro de este SPEC salvo que una convención obligatoria ya aplicada a los catálogos existentes lo requiera. En ese caso, documentar la diferencia antes de realizar cambios.

## 10. Normalización

Al crear o editar:

- Aplicar `Trim` a `nombre`.
- Rechazar nombre `null`, vacío o compuesto únicamente por espacios.
- Conservar la capitalización original después del `Trim`.
- No normalizar acentos ni eliminar caracteres internos.
- Aplicar a `descripcion` las reglas de la sección 7.
- No convertir automáticamente espacios internos múltiples en uno, salvo que exista una regla transversal establecida en el proyecto.

Ejemplos:

| Entrada de nombre | Resultado |
|---|---|
| `" Monofocal "` | Se almacena como `"Monofocal"`. |
| `"Bifocal"` | Se almacena como `"Bifocal"`. |
| `"   "` | Se rechaza como nombre vacío. |
| `null` | Se rechaza como nombre obligatorio. |

Estos son ejemplos ilustrativos, no una lista oficial ni exhaustiva de focalidades comerciales.

## 11. Unicidad

El nombre debe ser único globalmente y la comparación debe ignorar diferencias de mayúsculas y minúsculas.

Ejemplo: `Monofocal` y `monofocal` deben considerarse duplicados.

Requisitos:

- La aplicación debe comprobar duplicados para devolver un error de negocio claro.
- PostgreSQL debe proteger la unicidad para evitar duplicados ante solicitudes concurrentes.
- Se recomienda un índice único funcional sobre `lower(nombre)`, siguiendo el patrón de `familia` si continúa siendo compatible con las convenciones del proyecto.
- Si el índice se define mediante SQL en la migración, inspeccionar el SQL generado.
- Traducir una violación de unicidad a un conflicto controlado (`409 Conflict`) sin exponer detalles internos de SQL.
- Al editar, excluir el registro actual de la comprobación de duplicados.

Antes de crear el índice, revisar el esquema y los datos de la base de pruebas para detectar duplicados preexistentes. No eliminar ni modificar registros automáticamente.

## 12. Crear

La operación de creación debe:

1. Recibir `nombre` y, si se confirma que corresponde, `descripcion`.
2. Validar que `nombre` esté presente.
3. Aplicar `Trim` y validar la longitud máxima.
4. Normalizar `descripcion` conforme a la sección 7.
5. Comprobar que no exista un nombre equivalente sin distinguir mayúsculas/minúsculas.
6. Crear la entidad y persistirla mediante el mecanismo existente.
7. Devolver el registro creado con su ID generado.

No aceptar campos de infraestructura ni propiedades no incluidas en el DTO de creación.

## 13. Obtener por Id

Debe existir una operación para obtener una focalidad por ID.

- Si existe, devolver sus datos.
- Si no existe, responder `404 Not Found`.
- No devolver errores de base de datos ni excepciones internas al cliente.

## 14. Listar

Debe existir una operación para listar todas las focalidades de luna.

- Como el modelo de referencia no incluye `activo`, no se requiere filtro por estado.
- Ordenar por `nombre` ascendente, salvo que el proyecto tenga una convención distinta.
- Si no hay registros, devolver una lista vacía.
- El listado no debe modificar datos.

## 15. Editar

Debe existir una operación para editar una focalidad existente.

Reglas:

- El ID se recibe por la ruta y no puede cambiarse desde el DTO.
- Aplicar las mismas reglas de validación y normalización que al crear.
- Comprobar unicidad ignorando mayúsculas/minúsculas y excluyendo el propio registro.
- Permitir guardar el mismo nombre actual tras `Trim` sin producir un falso conflicto.
- Si el ID no existe, responder `404 Not Found`.
- No implementar edición parcial salvo que sea la convención de la API actual.

## 16. Eliminación

Este SPEC no solicita un endpoint para eliminar focalidades.

No implementar eliminación física ni desactivación lógica sin una decisión de dominio explícita. Cuando exista `atributo_luna`, las referencias a focalidades podrán impedir la eliminación física mediante una clave foránea; el comportamiento de borrado se debe definir en el SPEC de esa relación.

## 17. API

Rutas propuestas:

| Método | Ruta | Propósito |
|---|---|---|
| `POST` | `/api/focalidades-luna` | Crear una focalidad. |
| `GET` | `/api/focalidades-luna` | Listar focalidades. |
| `GET` | `/api/focalidades-luna/{id}` | Obtener una por ID. |
| `PUT` | `/api/focalidades-luna/{id}` | Actualizar una focalidad. |

Antes de implementarlas, el agente debe revisar las convenciones actuales de rutas, pluralización y versionado. Si la solución utiliza otra convención, reutilizarla y documentar la diferencia, sin crear un estilo paralelo.

## 18. Autenticación y autorización

Los endpoints deben utilizar el mecanismo de autenticación y autorización existente.

- Las operaciones de escritura deben requerir autorización para administrar el catálogo global.
- No crear nuevos roles, claims ni políticas solo para este módulo.
- No asumir que `[Authorize]` por sí solo diferencia a un administrador de plataforma de un usuario tenant.
- Revisar cómo se representa el JWT de plataforma y cómo se autorizan los catálogos globales existentes.
- Si todavía no existe una política específica de administración de catálogos globales, documentar la limitación y seguir la decisión arquitectónica vigente sin inventar permisos nuevos.

La lectura por usuarios tenant debe seguir la política que ya aplique a los catálogos globales.

## 19. DTOs

Los DTOs deben seguir las convenciones de nombres y ubicación del proyecto.

### CrearFocalidadLunaDto

- `Nombre`: string obligatorio, máximo 45 caracteres.
- `Descripcion`: string opcional, máximo 45 caracteres, si se confirma su nulabilidad opcional.

### ActualizarFocalidadLunaDto

- `Nombre`: string obligatorio, máximo 45 caracteres.
- `Descripcion`: string opcional, máximo 45 caracteres, si se confirma su nulabilidad opcional.

### FocalidadLunaDto

- `Id`: identificador generado.
- `Nombre`: nombre normalizado.
- `Descripcion`: descripción normalizada, si se mantiene en el modelo.

No exponer entidades EF Core directamente en las respuestas HTTP.

## 20. Validaciones

Validaciones mínimas:

- Nombre obligatorio.
- Nombre no vacío después de `Trim`.
- Máximo 45 caracteres para el nombre.
- Descripción de máximo 45 caracteres si se conserva el tipo del diagrama.
- Unicidad global del nombre sin distinguir mayúsculas/minúsculas.
- ID válido en las rutas.
- Registro existente para consultar o editar.

Los errores deben integrarse con el formato de errores que ya utiliza la API.

## 21. Persistencia

La tabla debe llamarse `focalidad_luna` y contener, conforme al plano:

- `id integer` como clave primaria autogenerada.
- `nombre varchar(45) NOT NULL`.
- `descripcion varchar(45)`, con nulabilidad por confirmar según las convenciones existentes.

Debe existir una protección de unicidad case-insensitive para `nombre`, preferiblemente mediante `lower(nombre)` en PostgreSQL.

No agregar `organizacion_id`, `id_organizacion_creadora`, `activo` ni `fecha_creacion` sin una discrepancia documentada y decisión explícita.

## 22. EF Core y migración

- Crear la entidad y su configuración de persistencia siguiendo las convenciones existentes.
- Registrar la entidad en `DbContext` si la arquitectura actual lo requiere.
- Crear una migración con nombre descriptivo, por ejemplo `AddFocalidadLuna`.
- Inspeccionar el SQL generado antes de dar por terminada la migración.
- Verificar que la tabla, nulabilidad de `descripcion` e índice único funcional sean correctos.
- No modificar migraciones históricas.
- No aplicar la migración a la base `optica` de desarrollo o producción sin autorización expresa.
- Ejecutar pruebas de integración contra la base de pruebas configurada.

## 23. Arquitectura

Respetar la separación actual de responsabilidades:

- **Domain:** entidad y reglas de negocio.
- **Application:** casos de uso, validación, contratos y coordinación de persistencia.
- **Infrastructure:** EF Core, configuración de tabla e índice y acceso a PostgreSQL.
- **API:** endpoints, autorización, DTOs y traducción a HTTP.
- **Tests:** pruebas de dominio, aplicación e integración en la estructura actual.

No agregar patrones, librerías ni capas nuevas si no son necesarias y no siguen la arquitectura existente.

## 24. Manejo de errores

Resultados HTTP esperados:

| Situación | Código esperado |
|---|---:|
| Creación correcta | `200 OK` o `201 Created`, según convención existente |
| Edición correcta | `200 OK` o código habitual del proyecto |
| Solicitud inválida | `400 Bad Request` |
| Focalidad inexistente | `404 Not Found` |
| Nombre duplicado | `409 Conflict` |
| Sin autenticación válida | `401 Unauthorized` |
| Sin autorización suficiente | `403 Forbidden` |

El formato de respuesta debe coincidir con el manejador de errores actual. No exponer mensajes internos de PostgreSQL, SQL ejecutado ni stack traces.

## 25. Domain Tests

Agregar pruebas de dominio para comprobar, como mínimo:

1. Crear una focalidad con nombre válido.
2. Aplicar `Trim` al nombre.
3. Conservar la capitalización.
4. Rechazar nombre nulo.
5. Rechazar nombre vacío.
6. Rechazar nombre compuesto solo por espacios.
7. Rechazar nombre de más de 45 caracteres.
8. Aceptar nombre de exactamente 45 caracteres.
9. Normalizar la descripción opcional según la decisión confirmada.
10. Rechazar una descripción superior a 45 caracteres si se mantiene el límite.
11. Editar con valores válidos.
12. Rechazar edición con nombre inválido.

## 26. Application Tests

Agregar pruebas de aplicación para comprobar, como mínimo:

1. Crear una focalidad correctamente.
2. Rechazar nombre duplicado ignorando mayúsculas/minúsculas.
3. Manejar un conflicto de unicidad originado en persistencia.
4. Listar focalidades.
5. Devolver lista vacía cuando no existen registros.
6. Obtener una focalidad existente.
7. Informar que un ID no existe.
8. Editar una focalidad.
9. Rechazar la edición con nombre duplicado de otro registro.
10. Permitir editar conservando el mismo nombre.
11. Rechazar nombre inválido al editar.
12. Verificar la normalización de la descripción si aplica.
13. Mantener las reglas de autorización según los patrones existentes, donde corresponda.

## 27. Integration Tests

Agregar pruebas de integración contra PostgreSQL real, siguiendo la infraestructura de tests actual:

1. Crear un registro y verificar ID, nombre y descripción cuando aplique.
2. Confirmar que `Trim` se refleja en los valores persistidos.
3. Confirmar que un nombre duplicado case-insensitive produce `409`.
4. Confirmar que un nombre vacío produce `400`.
5. Confirmar que un nombre superior a 45 caracteres produce `400`.
6. Listar registros.
7. Obtener un registro existente.
8. Obtener un registro inexistente y recibir `404`.
9. Editar un registro.
10. Editar un registro inexistente y recibir `404`.
11. Confirmar que un duplicado es rechazado al editar.
12. Confirmar que PostgreSQL impide duplicados case-insensitive incluso mediante inserción directa.
13. Comprobar autenticación y autorización según los patrones existentes.

Las pruebas deben aislar sus datos y no depender del contenido de la base `optica`. Utilizar la base de integración configurada para pruebas.

## 28. Fuera de alcance

No implementar en este SPEC:

- `producto`.
- `atributo_luna`.
- Otros catálogos de lunas, monturas o lentes de contacto.
- Inventario, vitrinas, movimientos, entradas o salidas.
- Precios por organización.
- Importación masiva de catálogos.
- Eliminación o desactivación de focalidades.
- Una lista cerrada de valores de focalidad sin validar los datos reales del negocio.
- Nuevos roles o claims de seguridad.
- Cambios no relacionados con este módulo.

## 29. Criterios de aceptación

1. Existe la entidad `FocalidadLuna` y la tabla `focalidad_luna`.
2. La tabla refleja las columnas del plano de entidades.
3. La nulabilidad de `descripcion` se decide según las convenciones existentes o se informa como discrepancia antes de implementar.
4. El catálogo es global y no contiene `organizacion_id`.
5. El ID se genera mediante la estrategia existente.
6. El nombre es obligatorio y se normaliza mediante `Trim`.
7. Se rechazan nombres vacíos o compuestos únicamente por espacios.
8. El nombre conserva la capitalización original.
9. El nombre tiene un máximo de 45 caracteres.
10. El nombre es único globalmente sin distinguir mayúsculas/minúsculas.
11. PostgreSQL protege la unicidad mediante un índice o mecanismo equivalente.
12. La descripción cumple la nulabilidad y el límite definidos.
13. Se puede crear, listar, consultar y editar una focalidad.
14. Los IDs inexistentes producen `404`.
15. Los nombres duplicados producen un conflicto controlado.
16. Las rutas respetan las convenciones existentes.
17. La autorización reutiliza el mecanismo existente.
18. Los errores no exponen detalles internos de PostgreSQL.
19. Las pruebas de dominio, aplicación e integración pasan.
20. La migración se inspecciona antes de aplicarse.
21. El build termina correctamente.
22. No se implementan funcionalidades fuera de este SPEC.

## 30. Instrucciones para el Agente

1. Leer este SPEC completo antes de realizar cambios.
2. Inspeccionar implementaciones de `Familia`, `TipoUso`, `Proveedor` y `Laboratorio`, así como otros catálogos existentes.
3. Revisar estructura de capas, DTOs, endpoints, validación, autorización y manejo de errores.
4. Verificar si ya existe una entidad o tabla equivalente a `focalidad_luna`.
5. Inspeccionar el esquema real y el historial de migraciones antes de crear una nueva.
6. Confirmar las convenciones sobre `varchar(45)`, descripción y nulabilidad.
7. No agregar `activo`, `fecha_creacion` ni campos de organización sin autorización explícita.
8. Asegurar que la unicidad case-insensitive esté protegida en la aplicación y en PostgreSQL.
9. No modificar módulos ajenos ni corregir deuda técnica no relacionada.
10. Crear la migración, revisar el SQL generado y comprobar el índice funcional.
11. No aplicar la migración a la base `optica`; dejarla pendiente para revisión del usuario.
12. Ejecutar los tests relevantes, `dotnet test Optica.sln` y el build según las convenciones del repositorio.
13. Informar archivos modificados, nombre de migración, pruebas ejecutadas y resultados.
14. Informar explícitamente cualquier discrepancia entre este SPEC, el esquema existente y las convenciones del proyecto.
15. No afirmar que una migración fue aplicada si solo fue creada.

## 31. Decisiones pendientes

Resolver mediante inspección del repositorio cuando sea posible:

1. Nulabilidad exacta de `descripcion`.
2. Si el tipo y límite `varchar(45)` se mantienen como en el diagrama o existe una convención obligatoria distinta.
3. Convención exacta de autorización para lectura y escritura de catálogos globales.
4. Si la tabla ya existe o hay datos preexistentes que requieran una estrategia de migración.

Si una decisión no puede resolverse mediante el esquema y las convenciones existentes, informar al usuario antes de cambiar el modelo.

## 32. Nota de relación futura

Cuando se implemente `atributo_luna`, deberá definirse la clave foránea desde `atributo_luna.id_focalidad` hacia `focalidad_luna.id`, junto con la nulabilidad y la regla de borrado.

El diagrama muestra esa relación, pero este SPEC no decide si `id_focalidad` será obligatorio ni cómo se manejarán las referencias al catálogo. Esa decisión pertenece al SPEC de `atributo_luna` y debe validarse con las reglas reales del negocio.
