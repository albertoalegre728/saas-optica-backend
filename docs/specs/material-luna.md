# SPEC — Material de luna

## 1. Propósito
Implementar el catálogo global `material_luna`, utilizado para clasificar el material de los productos de tipo luna mediante la relación `atributo_luna.id_material`.

Este SPEC define dominio, persistencia, API, validaciones, autorización, migración y pruebas. Debe respetar las convenciones actuales de la solución Optica y la decisión de incluir `activo` y `fecha_creacion` en todas las entidades de catálogo.

## 2. Entidad y campos
Entidad propuesta: `MaterialLuna`. Tabla PostgreSQL: `material_luna`.

| Campo | Tipo propuesto | Obligatorio | Regla |
|---|---|---:|---|
| `id` | `integer` | Sí | Clave primaria autogenerada según la estrategia existente. |
| `nombre` | `varchar(45)` | Sí | Nombre del material. |
| `descripcion` | `varchar(45)` | No | Descripción opcional. |
| `activo` | `boolean` | Sí | Estado lógico; por defecto `true`. |
| `fecha_creacion` | `timestamptz` | Sí | Fecha de creación generada automáticamente según la convención existente; representa un instante UTC. |

El plano muestra los campos base del catálogo. Por decisión del usuario, se incluyen además `activo` y `fecha_creacion`.

## 3. Alcance
Incluye crear, consultar, listar, editar, filtrar por estado, desactivar y reactivar materiales de luna; validaciones, unicidad, migración y pruebas. No implementa `producto`, `atributo_luna`, inventario ni otros catálogos.

## 4. Catálogo global
`material_luna` es global y compartido entre organizaciones. No debe incluir `organizacion_id` ni `id_organizacion_creadora`. Las operaciones de escritura deben usar el mecanismo de autorización global existente.

## 5. Identificador
`id` será `integer`, clave primaria autogenerada. El cliente no puede enviarlo ni modificarlo. Reutilizar la estrategia de identidad existente.

## 6. Nombre
`nombre` es obligatorio. Aplicar `Trim`, rechazar `null`, vacío o solo espacios, conservar capitalización y limitar a 45 caracteres según el tipo del plano. Validar en dominio o mediante el mecanismo transversal del proyecto, no exclusivamente en la API. Mantener DTO, dominio y base de datos alineados.

## 7. Descripción
`descripcion` es opcional y admite `NULL`. Aplicar `Trim`; si llega vacía o contiene solo espacios, normalizar a `NULL`. Conservar capitalización y limitar a 45 caracteres.

## 8. Estado activo
`activo` es obligatorio, `boolean`, y los registros nuevos se crean con `true`. El DTO de creación no permite establecerlo. Editar nombre o descripción no cambia el estado. Desactivar establece `false`; reactivar establece `true`. Estas operaciones no eliminan el registro ni cambian `fecha_creacion`. Deben ser idempotentes de acuerdo con las convenciones actuales.

Las nuevas asignaciones en `atributo_luna` no deberían poder seleccionar un material inactivo; esa validación pertenece al SPEC de `atributo_luna`.

## 9. Fecha de creación
`fecha_creacion` es obligatoria y `timestamptz`. Se genera automáticamente según la convención del proyecto, representa un instante UTC y no puede enviarse ni modificarse desde la API. Editar, desactivar o reactivar no cambia su valor.

## 10. Normalización
Al crear y editar, aplicar `Trim` a `nombre` y `descripcion`. Rechazar nombre nulo o vacío. Descripción nula, vacía o con espacios se normaliza a `NULL`. Conservar capitalización y caracteres acentuados. No colapsar espacios internos salvo que exista una regla transversal vigente.

Ejemplos ilustrativos: `" Policarbonato "` se almacena como `"Policarbonato"`; `"CR-39"` conserva esa capitalización; `"   "` se rechaza como nombre vacío. Estos ejemplos no constituyen una lista oficial ni exhaustiva de materiales comerciales.

## 11. Unicidad
El nombre debe ser único globalmente, ignorando mayúsculas/minúsculas, incluso entre registros inactivos.

- Validar duplicados en la aplicación.
- Proteger la unicidad en PostgreSQL, preferiblemente con índice único funcional sobre `lower(nombre)`, siguiendo el patrón de `familia`.
- Al editar, excluir el registro actual.
- Traducir violaciones de unicidad a `409 Conflict` sin exponer detalles SQL.
- Desactivar un material no libera su nombre.
- Revisar duplicados preexistentes antes de crear el índice; no modificar registros automáticamente.

## 12. Crear
Recibir solo `nombre` y `descripcion`; validar y normalizar; comprobar unicidad; crear con `activo=true`; generar `fecha_creacion` automáticamente; persistir y devolver el ID generado. No aceptar `id`, `activo` ni `fecha_creacion` desde el DTO.

## 13. Obtener por ID
Consultar por ID y devolver `id`, `nombre`, `descripcion`, `activo` y `fecha_creacion`. Si no existe, responder `404 Not Found`.

## 14. Listar
Sin filtro `activo`, devolver todos los registros, activos e inactivos, conforme a la convención de listado existente. `?activo=true` devuelve activos; `?activo=false` devuelve inactivos. Ordenar por `nombre` ascendente salvo convención distinta. Sin resultados, devolver lista vacía.

## 15. Editar
Permitir editar `nombre` y `descripcion`. El ID viene de la ruta. Aplicar validaciones y normalización; comprobar unicidad excluyendo el registro actual. Permitir el mismo nombre tras `Trim`. La edición no debe reactivar registros ni modificar `fecha_creacion`. ID inexistente: `404`.

## 16. Desactivar y reactivar
Implementar operaciones explícitas:
- Desactivar: establecer `activo=false`.
- Reactivar: establecer `activo=true`.
- No eliminar físicamente ni cambiar `fecha_creacion`.
- ID inexistente: `404`.
- Si ya está en el estado solicitado, responder de forma idempotente según el patrón actual.

## 17. Eliminación física
No implementar endpoint de eliminación física. La desactivación lógica preserva referencias históricas. La política de uso de materiales inactivos se definirá al implementar `atributo_luna`.

## 18. API propuesta
| Método | Ruta | Propósito |
|---|---|---|
| `POST` | `/api/materiales-luna` | Crear |
| `GET` | `/api/materiales-luna` | Listar, opcionalmente `?activo=true` o `?activo=false` |
| `GET` | `/api/materiales-luna/{id}` | Obtener por ID |
| `PUT` | `/api/materiales-luna/{id}` | Editar |
| `PATCH` | `/api/materiales-luna/{id}/desactivar` | Desactivar |
| `PATCH` | `/api/materiales-luna/{id}/reactivar` | Reactivar |

Antes de implementar, revisar rutas, pluralización y versionado existentes; reutilizar la convención del proyecto.

## 19. Autenticación y autorización
Reutilizar autenticación y autorización actuales. Escrituras requieren la autorización global que corresponda. No crear roles, claims ni políticas nuevas para este módulo. No asumir que `[Authorize]` por sí solo distingue plataforma de tenant. Si no existe política específica, documentar la limitación conforme a la decisión arquitectónica vigente.

## 20. DTOs
- `CrearMaterialLunaDto`: `Nombre` obligatorio, máximo 45; `Descripcion` opcional, máximo 45.
- `ActualizarMaterialLunaDto`: `Nombre` obligatorio, máximo 45; `Descripcion` opcional, máximo 45.
- `MaterialLunaDto`: `Id`, `Nombre`, `Descripcion`, `Activo`, `FechaCreacion`.
No exponer entidades EF Core directamente.

## 21. Validaciones
Validar nombre obligatorio, no vacío tras `Trim`, máximo 45; descripción opcional máximo 45; unicidad case-insensitive; ID válido y existencia para operaciones por ID. `activo` y `fecha_creacion` no son editables mediante DTOs. Integrar errores con el formato actual de la API.

## 22. Persistencia
Tabla `material_luna`:
- `id integer` PK autogenerada.
- `nombre varchar(45) NOT NULL`.
- `descripcion varchar(45) NULL`.
- `activo boolean NOT NULL DEFAULT true`.
- `fecha_creacion timestamptz NOT NULL`, generada automáticamente según convención existente.
Añadir protección de unicidad case-insensitive, preferiblemente índice único sobre `lower(nombre)`. No agregar columnas de organización.

## 23. EF Core y migración
Crear entidad/configuración y registrarla en `DbContext` según la arquitectura existente. Crear migración descriptiva, por ejemplo `AddMaterialLuna`. Inspeccionar SQL, tipos, nulabilidad, default de `activo`, generación de `fecha_creacion` e índice. No modificar migraciones históricas. No aplicar la migración a `optica` sin autorización expresa. Usar la base de integración para pruebas.

## 24. Arquitectura
Respetar las capas actuales:
- Domain: entidad y reglas.
- Application: casos de uso, contratos y validación.
- Infrastructure: EF Core y PostgreSQL.
- API: endpoints, DTOs, autorización y respuestas HTTP.
- Tests: pruebas de dominio, aplicación e integración.
No introducir librerías, capas ni patrones innecesarios.

## 25. Errores HTTP
- Creación: `201 Created` o convención actual.
- Edición y cambios de estado: código habitual del proyecto.
- Validación: `400 Bad Request`.
- No encontrado: `404 Not Found`.
- Nombre duplicado: `409 Conflict`.
- Sin autenticación: `401 Unauthorized`.
- Sin autorización: `403 Forbidden`.
No exponer SQL, stack traces ni mensajes internos de PostgreSQL.

## 26. Domain Tests
Probar: creación válida; `Trim`; capitalización; rechazo de nombre nulo, vacío o espacios; límite de 45 y aceptación del límite exacto; descripción nula/vacía/normalizada y límite; creación activa; generación de fecha; edición sin cambiar estado/fecha; desactivar/reactivar sin cambiar fecha; edición inválida.

## 27. Application Tests
Probar: creación; duplicado case-insensitive; conflicto de persistencia; listado sin filtro y con `activo=true|false`; lista vacía; obtener existente e inexistente; edición; duplicado al editar; mismo nombre permitido; edición no cambia estado ni fecha; desactivar/reactivar; ID inexistente; normalización de descripción y autorización según los patrones actuales.

## 28. Integration Tests
Contra PostgreSQL real, probar: persistencia de campos; estado inicial activo; fecha generada; normalización; duplicado case-insensitive `409`; nombre vacío y longitudes excesivas `400`; listado y filtros; GET inexistente `404`; edición y preservación de estado/fecha; duplicado al editar; desactivar/reactivar preservando fecha; índice de unicidad mediante inserción directa; autenticación y autorización. Aislar datos y no usar la base `optica`.

## 29. Fuera de alcance
No implementar `producto`, `atributo_luna`, otros catálogos, inventario, precios por organización, importación masiva, eliminación física, lista comercial cerrada, nuevos roles/claims ni cambios no relacionados.

## 30. Criterios de aceptación
1. Existe `MaterialLuna` y `material_luna`.
2. La tabla contiene los cinco campos definidos.
3. El catálogo es global.
4. ID autogenerado.
5. Nombre obligatorio, `Trim`, máximo 45.
6. Descripción opcional, máximo 45 y vacía normalizada a `NULL`.
7. Unicidad global case-insensitive incluso para inactivos, protegida por PostgreSQL.
8. Nuevos registros activos.
9. Fecha generada automáticamente e inmutable.
10. Crear, listar, consultar, editar, desactivar y reactivar funcionan.
11. El listado permite filtrar por estado y sin filtro devuelve todos.
12. Errores `400/404/409/401/403` controlados.
13. Se reutiliza la autorización existente.
14. Pruebas y build pasan.
15. Migración inspeccionada y no aplicada a `optica`.
16. Sin cambios fuera de alcance.

## 31. Instrucciones para el Agente
1. Leer todo el SPEC.
2. Inspeccionar `Familia`, `TipoUso`, `FocalidadLuna`, `DisenoLuna`, `TecnologiaLuna` y otros catálogos.
3. Revisar convenciones de capas, rutas, DTOs, autorización, `activo` y `fecha_creacion`.
4. Verificar si ya existe tabla o entidad equivalente.
5. Inspeccionar esquema e historial de migraciones.
6. No modificar módulos ajenos.
7. Implementar unicidad tanto en aplicación como en PostgreSQL.
8. Crear migración e inspeccionar SQL.
9. No aplicar la migración a `optica`.
10. Ejecutar `dotnet test Optica.sln` y build.
11. Informar archivos, migración, pruebas, resultados y discrepancias.
12. No afirmar que una migración fue aplicada si solo fue creada.

## 32. Relación futura
Al implementar `atributo_luna`, definir FK desde `atributo_luna.id_material` a `material_luna.id`, su nulabilidad y regla de borrado. Ese SPEC debe definir si un material inactivo puede mantenerse en productos existentes y prohibirse en nuevas asignaciones.
