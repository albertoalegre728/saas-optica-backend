# SPEC — CausaMovimiento

> **Nota de implementación (2026-10-23).** Módulo implementado. Decisiones resueltas y documentadas en `docs/analisis/causa-movimiento.md`: `descripcion` `text` sin límite inventado, normalización `Trim` + `ToUpperInvariant`, unicidad global, listado con filtro `activo`, lectura con `[Authorize]` y escritura con la política existente `Platform`. Migración `20261023235434_AddCausaMovimiento`, aplicada únicamente en `optica_test`.

## 1. Propósito

`CausaMovimiento` representa el motivo por el cual se registra una operación que afecta o documenta el inventario de la óptica.

Es un catálogo global de la plataforma. Sus registros son compartidos por todas las organizaciones y tiendas; no pertenecen a una organización ni a una tienda específica.

Ejemplos ilustrativos de causas que podrían registrarse: `COMPRA DIRECTA`, `VENTA DE PRODUCTOS`, `INVENTARIO INICIAL`, `AJUSTE DE INVENTARIO`, `DEVOLUCIÓN`, `MERMA` y `TRASLADO ENTRE ALMACENES`. No constituyen una lista obligatoria ni cerrada.

Este SPEC define únicamente la administración del catálogo. La lógica de entradas, salidas, transferencias, ajustes y actualización de existencias pertenece al SPEC de inventario.

## 2. Entidad

```text
CausaMovimiento
├── id
├── descripcion
└── activo
```

| Campo | Descripción |
|---|---|
| `id` | Identificador único de la causa. |
| `descripcion` | Descripción que identifica el motivo del movimiento. |
| `activo` | Indica si la causa puede seleccionarse para movimientos nuevos. |

Los tipos concretos, longitudes, nulabilidad y valores por defecto deben seguir las convenciones existentes. Revisar entidades, configuraciones EF Core, migraciones y catálogos equivalentes antes de implementar.

No agregar `organizacion_id`, `tienda_id`, `tipo_movimiento` ni `visible`: no forman parte del modelo acordado.

## 3. Alcance global del catálogo

- Las causas son globales y compartidas por todas las organizaciones.
- No pertenecen a una organización ni a una tienda.
- No se filtran por `OrganizacionId` o `TiendaId`.
- La tabla no debe incorporar claves foráneas hacia organización o tienda.
- La administración debe estar restringida a usuarios autorizados para administrar catálogos globales.
- Reutilizar las políticas y los mecanismos de autorización existentes.
- No asumir que cualquier usuario autenticado puede crear, editar o desactivar causas.

La política exacta de administración debe contrastarse con los roles y políticas existentes. No inventar una política nueva sin revisar primero el patrón actual.

## 4. Descripción

`descripcion` es obligatoria.

Reglas acordadas:

- No puede ser nula.
- No puede quedar vacía después de eliminar los espacios exteriores.
- El backend elimina espacios iniciales y finales mediante `Trim`.
- El backend convierte la descripción a mayúsculas antes de comprobar duplicados y persistirla.
- La descripción normalizada es la que se almacena y devuelve.
- La normalización debe ser independiente de la cultura del servidor, siguiendo las convenciones del proyecto.
- El frontend puede mostrar la descripción en mayúsculas, pero no sustituye la validación del backend.
- No se ha acordado eliminar ni comprimir espacios internos.
- No se han definido caracteres permitidos ni una longitud máxima. Revisar las convenciones existentes antes de fijar restricciones; no inventar reglas de negocio.

Ejemplos:

| Valor recibido | Valor normalizado |
|---|---|
| `Compra directa` | `COMPRA DIRECTA` |
| `  compra directa  ` | `COMPRA DIRECTA` |
| `Inventario inicial` | `INVENTARIO INICIAL` |

## 5. Normalización

Aplicar en el backend antes de validar duplicados y persistir:

```text
descripcion → Trim
descripcion → Mayúsculas
```

Debe aplicarse tanto al crear como al actualizar. Seguir la convención del proyecto para convertir a mayúsculas independientemente de la cultura, por ejemplo, el equivalente a `ToUpperInvariant`.

No depender de que el frontend envíe valores normalizados.

## 6. Unicidad de la descripción

La descripción normalizada debe ser única globalmente.

No se permite registrar dos causas que terminen con `COMPRA DIRECTA`, aunque una petición envíe `Compra directa` y otra ` COMPRA DIRECTA `.

- Comprobar unicidad después de normalizar.
- La unicidad abarca todo el catálogo, sin segmentación por organización o tienda.
- En una actualización, excluir de la comprobación la propia causa.
- Proteger la unicidad en la aplicación y en PostgreSQL mediante una restricción o índice único.
- Los registros inactivos también participan en la unicidad; no se puede crear un duplicado porque la causa existente esté inactiva.
- Ante un conflicto, seguir el contrato de errores de la API; se propone `409 Conflict`.

No depender únicamente de una consulta previa en la aplicación, porque solicitudes concurrentes podrían intentar registrar la misma descripción.

## 7. Id

- Es generado por PostgreSQL según las convenciones existentes.
- No puede ser proporcionado por el cliente al crear.
- No puede modificarse mediante una actualización.
- El tipo de dato debe seguir el patrón de las entidades existentes.

## 8. Activo

`activo` indica si una causa está habilitada para nuevas operaciones de inventario.

- Una causa nueva se crea activa, salvo que las convenciones explícitas del proyecto indiquen otro comportamiento.
- Una causa activa puede seleccionarse para movimientos nuevos.
- Una causa inactiva no puede asignarse a movimientos nuevos.
- La desactivación es lógica y no elimina físicamente el registro.
- Una causa inactiva se conserva para consultar movimientos históricos que ya la referencian.
- Desactivar una causa no elimina ni modifica movimientos anteriores.
- Una causa inactiva puede reactivarse mediante una operación autorizada.
- La reactivación no modifica movimientos históricos.
- La validación de que la causa esté activa debe realizarse en el backend al registrar o confirmar el movimiento, no solamente en la interfaz.

Las consultas históricas deben poder mostrar la causa registrada aunque actualmente esté inactiva.

## 9. Relación con Movimiento

Relación prevista:

```text
CausaMovimiento 1 ─── N Movimiento
```

- Un movimiento referencia una causa mediante `causa_id`.
- La relación se implementará en el módulo de movimientos.
- La causa debe existir y estar activa al registrar o confirmar un movimiento nuevo.
- Los movimientos existentes conservan su referencia aunque la causa se desactive.
- No permitir eliminar físicamente una causa referenciada por movimientos.
- La FK y su comportamiento de borrado deben proteger el historial; no introducir cascadas destructivas.

La clasificación del movimiento —por ejemplo, entrada, salida o transferencia— es independiente de la causa. Por eso `tipo_movimiento` no forma parte de `CausaMovimiento`.

## 10. Operaciones

### Crear

Registrar una causa con descripción válida y única globalmente. Normalizar en el backend y crearla activa según las convenciones del proyecto.

### Obtener por ID

Consultar una causa por identificador respetando la autorización de acceso al catálogo global.

### Listar

Permitir consultar causas activas e inactivas. Ofrecer un filtro explícito `activo=true|false` o seguir el patrón que ya use el proyecto.

El comportamiento predeterminado debe seguir la convención de los catálogos existentes. Si no existe una convención clara, decidirlo antes de implementar para que las causas inactivas puedan administrarse.

### Editar

Permitir modificar la descripción, aplicando normalización y unicidad. No permitir modificar `id`.

Si cambia la descripción, los movimientos históricos seguirán relacionados con el mismo `causa_id` y mostrarán la descripción actual del catálogo. Si se necesita conservar la descripción exacta que existía al registrar cada movimiento, esa necesidad debe resolverse en el diseño de movimientos; no duplicar el dato aquí sin decisión explícita.

### Desactivar

Cambiar `activo` a `false`, sin borrar el registro ni alterar movimientos históricos. Rechazar su uso en movimientos nuevos.

### Reactivar

Cambiar `activo` a `true`, permitiendo que vuelva a usarse en movimientos nuevos.

## 11. API

Ruta base propuesta:

```text
/api/causas-movimiento
```

Debe contrastarse con las convenciones actuales de rutas y controladores.

### Crear

```http
POST /api/causas-movimiento
```

```json
{
  "descripcion": "Compra directa"
}
```

El cliente no envía `id` ni `activo` como valores confiables al crear.

### Listar

```http
GET /api/causas-movimiento
GET /api/causas-movimiento?activo=true
GET /api/causas-movimiento?activo=false
```

Si se omite el filtro, se aplica el comportamiento predeterminado acordado conforme a las convenciones existentes.

### Obtener por ID

```http
GET /api/causas-movimiento/{id}
```

### Editar

```http
PUT /api/causas-movimiento/{id}
```

```json
{
  "descripcion": "Compra directa nacional"
}
```

### Desactivar

```http
PATCH /api/causas-movimiento/{id}/desactivar
```

### Reactivar

```http
PATCH /api/causas-movimiento/{id}/reactivar
```

Las rutas y métodos son una propuesta funcional. Reutilizar el patrón existente y evitar rutas duplicadas o inconsistentes con otros catálogos.

## 12. Autenticación y autorización

- Todos los endpoints deben requerir autenticación conforme a las convenciones de la API.
- Crear, editar, desactivar y reactivar requieren autorización para administrar catálogos globales.
- La consulta debe seguir la política establecida para catálogos compartidos.
- No filtrar por organización o tienda porque la entidad es global.
- No interpretar el alcance global como permiso para todos los usuarios.
- Reutilizar políticas, roles y mecanismos de autorización existentes.
- No modificar el sistema general de autenticación ni crear roles nuevos en este SPEC.
- No exponer excepciones internas ni detalles de PostgreSQL.

La política exacta debe revisarse en el proyecto antes de implementar.

## 13. DTOs

Seguir las convenciones actuales de nombres y serialización.

### CrearCausaMovimientoDto

Únicamente:

```text
descripcion
```

No aceptar `id` ni `activo` como valores confiables desde el cuerpo.

### EditarCausaMovimientoDto

Únicamente:

```text
descripcion
```

No permitir modificar `id` ni el estado activo mediante la edición ordinaria.

### CausaMovimientoDto

Devolver como mínimo:

```text
id
descripcion
activo
```

La descripción devuelta debe estar normalizada.

## 14. Validaciones

La aplicación debe validar:

- Descripción obligatoria.
- Descripción no nula, vacía ni compuesta solo por espacios.
- Normalización antes de comprobar duplicados.
- Ausencia de otra causa con la misma descripción normalizada.
- En actualización, excluir el registro actual de la comprobación.
- Existencia de la causa objetivo en operaciones por ID.
- Estado activo de la causa al registrar o confirmar un movimiento nuevo.
- Desactivación y reactivación solo mediante operaciones autorizadas.
- Prohibición de eliminación física mediante operaciones normales.

PostgreSQL debe respaldar las reglas de integridad que le corresponden, especialmente la unicidad global.

## 15. Errores

Seguir el formato común de la API.

| Caso | Respuesta propuesta |
|---|---|
| Sin autenticación o token inválido | `401 Unauthorized` |
| Usuario autenticado sin permiso | `403 Forbidden`, según patrón existente |
| Causa inexistente | `404 Not Found` |
| Descripción nula, vacía o inválida | `400 Bad Request` |
| Descripción duplicada normalizada | `409 Conflict` |
| Uso de causa inactiva en movimiento nuevo | Error de validación de negocio según el contrato existente |

Confirmar los códigos contra el middleware y los contratos actuales. No exponer excepciones internas, sentencias SQL ni detalles de PostgreSQL.

## 16. Persistencia

Tabla propuesta: `causa_movimiento`.

Columnas:

```text
id
descripcion
activo
```

- `id` es la clave primaria.
- `descripcion` es obligatoria.
- `activo` es obligatorio.
- Debe existir una restricción o índice único global para `descripcion`.
- La descripción debe persistirse normalizada desde la aplicación.
- No agregar `organizacion_id`, `tienda_id`, `tipo_movimiento` ni `visible`.
- La relación futura con `Movimiento` usará una FK a `causa_movimiento.id`.
- La eliminación física debe quedar impedida cuando existan movimientos relacionados, conforme a las convenciones de integridad referencial.
- No introducir cascadas que puedan eliminar el historial.

Los tipos SQL, longitudes, valores por defecto y nombres definitivos deben seguir las convenciones existentes. No establecer una longitud máxima arbitraria.

## 17. Arquitectura

Seguir la arquitectura existente de la solución.

### Domain

- Entidad `CausaMovimiento`.
- Reglas de dominio propias que correspondan según los patrones actuales.

El dominio no debe depender de ASP.NET Core, EF Core, PostgreSQL, HTTP ni JWT.

### Application

Según las convenciones del proyecto:

- DTOs de creación, edición y respuesta.
- Servicio o casos de uso.
- Interfaces de repositorio necesarias.
- Validación de descripción y coordinación de operaciones.
- Validación del estado activo cuando el catálogo se utilice desde casos de uso de movimientos.

### Infrastructure

- Configuración EF Core.
- Repositorio, si se utiliza en catálogos equivalentes.
- Restricción única e índices.
- Migración correspondiente.

### API

Controlador o endpoint delgado que reutilice autenticación, autorización y manejo de errores existentes.

No introducir patrones arquitectónicos nuevos solo para este módulo.

## 18. Pruebas de dominio

Probar, según la responsabilidad que el proyecto asigne al dominio:

- Creación válida.
- Rechazo de descripción nula, vacía o compuesta solo por espacios.
- Normalización de espacios exteriores y mayúsculas en el componente responsable.
- Estado activo inicial conforme a la regla definida.
- Desactivación.
- Reactivación.
- Identificador no modificable mediante edición ordinaria.

## 19. Pruebas de aplicación

Probar como mínimo:

- Creación válida.
- Normalización antes de persistir.
- Rechazo de descripción vacía o inválida.
- Rechazo de duplicados después de normalizar.
- Actualización conservando el valor actual sin falso duplicado.
- Rechazo al cambiar a una descripción usada por otra causa.
- Consulta por ID y manejo de causa inexistente.
- Listado con y sin filtro de estado.
- Desactivación y reactivación.
- Causa inactiva no utilizable en movimientos nuevos.
- Causa inactiva consultable en historial.
- Autorización conforme a las políticas existentes.

## 20. Pruebas de integración

Usar PostgreSQL real conforme a las convenciones del proyecto; EF Core InMemory por sí solo no demuestra las restricciones reales de PostgreSQL.

Probar:

- Creación y persistencia de una causa.
- Persistencia de los tres campos.
- Descripción almacenada en mayúsculas y sin espacios exteriores.
- Restricción única global para descripción normalizada.
- Rechazo de descripciones duplicadas.
- Consulta por ID y listado.
- Filtrado por estado activo.
- Actualización de descripción.
- Desactivación y reactivación sin eliminación física.
- Integridad referencial cuando existan movimientos relacionados, una vez implementado ese módulo.
- Manejo de conflictos sin exponer detalles internos de PostgreSQL.

## 21. Migraciones

Antes de crear una migración:

1. Revisar entidades, configuraciones EF Core, migraciones y esquema actual.
2. Comprobar si ya existe una tabla o funcionalidad equivalente.
3. Seguir convenciones de nombres, tipos, claves e índices.
4. Confirmar explícitamente la cadena de conexión de la base de datos de pruebas.
5. Aplicar y probar la migración únicamente en `optica_test`.
6. No aplicar migraciones ni ejecutar cambios de esquema sobre `optica`.

La migración debe crear la tabla y restricciones requeridas sin modificar tablas o datos no relacionados. Si no puede confirmarse la base de datos de destino, detenerse antes de aplicar la migración y comunicar qué debe verificarse.

## 22. Fuera de alcance

Este SPEC no define ni autoriza implementar todavía:

- Tabla `Movimiento` y su ciclo de vida.
- Tabla `Inventario` y saldo por producto y ubicación.
- Entradas, salidas, transferencias, ajustes y conciliaciones.
- Impacto de movimientos en el stock.
- Identificación del trabajador responsable.
- Relación de un movimiento con una venta.
- Catálogo obligatorio o cerrado de causas.
- Clasificación de movimientos mediante `tipo_movimiento`.
- Copia histórica de la descripción de la causa dentro de cada movimiento.
- Cambios generales en autenticación, roles o permisos.
- Eliminación física de causas mediante operaciones normales.

Estos aspectos se definirán en sus SPEC correspondientes. La integración con `Movimiento` debe respetar las reglas para causas activas e inactivas establecidas aquí.

## 23. Decisiones pendientes antes de implementar

Revisar o confirmar:

1. La política y los roles existentes para administrar catálogos globales.
2. La longitud máxima de `descripcion`, según las convenciones del proyecto; no inventar una.
3. Tipos de datos, nulabilidad y valores por defecto usados por catálogos equivalentes.
4. Patrón actual de rutas, DTOs, respuestas y manejo de errores.
5. Estrategia de persistencia y repositorios usada en catálogos similares.
6. Comportamiento predeterminado del listado sin filtro `activo`.
7. Nombre definitivo de tabla, columnas, índices y restricciones, alineado con el esquema existente.

No convertir estos puntos técnicos pendientes en nuevas reglas de negocio sin revisarlos primero.

## 24. Criterios de aceptación

1. Existe la entidad `CausaMovimiento`.
2. La entidad contiene únicamente `id`, `descripcion` y `activo`.
3. Existe la tabla `causa_movimiento`.
4. El catálogo es global y no tiene relación con organización ni tienda.
5. La descripción es obligatoria.
6. El backend elimina espacios exteriores y convierte la descripción a mayúsculas.
7. La descripción normalizada se almacena y devuelve en las respuestas.
8. No se permiten descripciones duplicadas después de normalizar.
9. La unicidad está protegida en PostgreSQL.
10. Los registros inactivos también participan en la unicidad.
11. La causa se puede desactivar y reactivar sin eliminación física.
12. Una causa inactiva no puede usarse en movimientos nuevos.
13. Las causas inactivas se conservan para consultar movimientos históricos.
14. La administración requiere la autorización existente para catálogos globales.
15. Los DTO no permiten que el cliente determine `id` o el estado inicial al crear.
16. Las rutas y respuestas siguen las convenciones existentes de la API.
17. Las pruebas de dominio y aplicación cubren las reglas acordadas.
18. Las pruebas de integración verifican restricciones reales en PostgreSQL.
19. La migración se aplica únicamente en `optica_test`.
20. No se modifica la base de datos `optica`.
21. No se implementan funcionalidades fuera del alcance del SPEC.
22. La compilación y las pruebas se ejecutan y sus resultados se informan de forma veraz.
