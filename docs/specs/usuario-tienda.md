# SPEC: UsuarioTienda

**Proyecto:** Optica  
**Entidad:** `UsuarioTienda`  
**Tabla:** `usuario_tienda`  
**Estado:** Implementado (Parte A + Parte B con login directo)

> **Decisión aprobada (2026-10-18):** en esta etapa el login selecciona automáticamente la tienda activa asignada con menor `tienda_id` y emite el claim `tienda_id`. No se implementan todavía `GET /api/auth/tiendas-disponibles` ni `POST /api/auth/seleccionar-tienda`. Ver `docs/analisis/autenticacion-organizacion.md` y `docs/analisis/usuario-tienda.md`.

## 1. Objetivo

Definir la relación explícita entre un usuario de una organización y las tiendas a las que tiene permitido acceder. Esta asignación permitirá validar la selección de tienda y utilizar `tienda_id` como claim del JWT de organización.

## 2. Contexto del dominio

- `Usuario` pertenece a una organización mediante `usuario.organizacion_id`.
- `Tienda` pertenece a una organización mediante `tienda.organizacion_id`.
- Una organización puede tener múltiples usuarios y tiendas.
- Un usuario puede tener acceso a una o varias tiendas de su organización.
- Las operaciones de ventas, caja e inventario podrán requerir una tienda seleccionada.
- Los productos continúan siendo de ámbito organización; su creación no debe exigir una tienda.
- Existe `TrabajadorTienda`, cuya función debe distinguirse de la asignación de acceso de una cuenta `Usuario`.

## 3. Decisión de diseño

Crear una tabla intermedia independiente `usuario_tienda`.

No reutilizar automáticamente `trabajador_tienda`: primero se debe comprobar que ambas relaciones representan el mismo concepto. La asignación laboral de una persona a una tienda no implica necesariamente que su cuenta de usuario tenga acceso autorizado a ella.

`usuario_tienda` representa las tiendas autorizadas para el usuario, no una tienda seleccionada permanentemente.

## 4. Modelo lógico

| Campo | Obligatorio | Descripción |
|---|---|---|
| `id` | Sí | Identificador generado por el backend. |
| `organizacion_id` | Sí | Organización propietaria de la asignación. |
| `usuario_id` | Sí | Usuario al que se concede acceso. |
| `tienda_id` | Sí | Tienda a la que se concede acceso. |
| `fecha_creacion` | Sí | Fecha de creación generada por el backend. |

Los tipos físicos, la generación de ID y la precisión temporal deben seguir las convenciones existentes.

No agregar `activo`, `es_principal`, `fecha_modificacion` ni otros campos sin una justificación explícita.

## 5. Restricciones de base de datos

PostgreSQL debe garantizar:

1. FK compuesta `(usuario_id, organizacion_id)` hacia `usuario`.
2. FK compuesta `(tienda_id, organizacion_id)` hacia `tienda`.
3. Ambas FK utilizan el mismo `organizacion_id`, impidiendo asociar un usuario con una tienda de otra organización.
4. Restricción única sobre `(usuario_id, tienda_id)`.
5. Campos de relación obligatorios.
6. Política de borrado coherente con las restricciones existentes, sin cascadas destructivas no justificadas.

Revisar el patrón de `UsuarioRol`, que utiliza `organizacion_id` para garantizar la integridad multi-organización mediante claves foráneas compuestas. Comprobar primero si ya existen las claves únicas necesarias en las tablas padre.

## 6. Reglas de dominio

1. Usuario y tienda deben existir.
2. Ambos deben pertenecer a la misma organización.
3. No se permiten asignaciones duplicadas.
4. Los identificadores de organización, usuario y tienda no se cambian mediante una edición ordinaria.
5. La asignación no crea ni modifica `TrabajadorTienda`.
6. Validar que el usuario y la tienda estén activos si esa es la regla aplicada por las entidades y los casos de uso existentes.
7. La fecha de creación no se acepta libremente desde el cliente HTTP.
8. Las validaciones de aplicación no sustituyen las restricciones de PostgreSQL.

## 7. Operaciones del módulo

El módulo debe permitir, siguiendo las convenciones existentes:

- Crear una asignación usuario-tienda.
- Listar las tiendas asignadas a un usuario.
- Revocar una asignación.
- Consultar una asignación si el patrón actual de `UsuarioRol` contempla esa operación.

No crear un CRUD genérico innecesario. Inspeccionar primero el módulo `UsuarioRol` para reutilizar sus DTOs, rutas, validaciones, manejo de errores y autorización.

## 8. Flujo de autenticación y selección de tienda

El flujo objetivo es:

1. El usuario inicia sesión mediante `POST /api/auth/login`.
2. El backend valida credenciales, estado del usuario y organización con el mecanismo existente.
3. Consulta las tiendas asignadas al usuario mediante `usuario_tienda`.
4. Si hay una sola tienda disponible, se podrá seleccionar automáticamente si el contrato actual de autenticación lo permite.
5. Si hay varias, el frontend presenta las opciones.
6. El usuario selecciona una tienda.
7. El backend vuelve a comprobar que la tienda existe, pertenece a la organización y está asignada al usuario.
8. El backend emite un JWT de organización con el claim `tienda_id`.
9. Si no hay tiendas asignadas, no se debe inventar una tienda ni emitir un token con una tienda arbitraria.
10. Para cambiar de tienda, el backend debe validar nuevamente la asignación y emitir un contexto/token actualizado.

La tabla intermedia no implementa por sí sola el login ni la selección. El agente debe inspeccionar el contrato actual de `POST /api/auth/login` y proponer el cambio mínimo necesario, sin reescribir el módulo de autenticación.

## 9. JWT e `IUsuarioContext`

El JWT de organización conserva:

- `sub`: ID del usuario.
- `organizacion_id`: ID de la organización.
- `scope`: `organizacion`.

Cuando la tienda haya sido seleccionada y validada, debe incluir:

- `tienda_id`: ID de la tienda autorizada.

Extender `IUsuarioContext` con `int? TiendaId` y leer el claim en `HttpUsuarioContext`, siguiendo el patrón existente para `UsuarioId`, `OrganizacionId` y `Scope`.

El token de plataforma no cambia ni recibe un `tienda_id` tenant.

Si el token no contiene `tienda_id`, el contexto debe exponer `null`. Los endpoints que requieran tienda deben rechazar el contexto incompleto; no convertir `null` en cero ni asumir una tienda predeterminada.

## 10. Autorización y aislamiento

- Reutilizar las políticas existentes `Organizacion` y `Platform`.
- No depender únicamente de `[Authorize]`.
- Derivar la organización de `IUsuarioContext` para las operaciones de organización.
- Validar que los IDs solicitados pertenecen a la organización autorizada.
- No permitir que un usuario consulte, cree o revoque asignaciones de otra organización.
- La selección de tienda debe comprobarse en el backend aunque el frontend conserve la última selección en `localStorage`.
- Un claim de tienda no sustituye la validación de pertenencia y asignación.

## 11. DTOs

Para crear una asignación, el cliente proporciona:

- `usuario_id`
- `tienda_id`

No recibe ni modifica `id` o `fecha_creacion`. El `organizacion_id` debe derivarse del contexto autenticado para las operaciones de organización.

La respuesta podrá incluir `id`, `usuario_id`, `tienda_id` y `fecha_creacion`, siguiendo los DTOs actuales. Nunca exponer `password_hash` ni otros datos sensibles.

## 12. Endpoints propuestos

Las rutas son orientativas y deben alinearse con el módulo `UsuarioRol`:

| Método | Ruta | Propósito |
|---|---|---|
| `POST` | `/api/usuarios/{usuarioId}/tiendas` | Asignar una tienda. |
| `GET` | `/api/usuarios/{usuarioId}/tiendas` | Listar las tiendas asignadas. |
| `DELETE` | `/api/usuarios/{usuarioId}/tiendas/{tiendaId}` | Revocar la asignación. |
| `GET` | `/api/auth/tiendas-disponibles` | Consultar tiendas disponibles del usuario autenticado, si hace falta. |
| `POST` | `/api/auth/seleccionar-tienda` | Validar selección y emitir JWT con `tienda_id`, si se separa del login. |

Los dos últimos endpoints requieren revisar el flujo actual de autenticación. No ampliar automáticamente el alcance sin documentar el cambio mínimo necesario.

## 13. Validaciones de creación

Antes de persistir:

1. Obtener la organización autorizada desde el contexto.
2. Comprobar que el usuario existe y pertenece a ella.
3. Comprobar que la tienda existe y pertenece a ella.
4. Validar los estados activos si aplica.
5. Rechazar asignaciones duplicadas.
6. Persistir la relación como una única operación.
7. Manejar conflictos concurrentes de unicidad de forma controlada.

## 14. Listados

- Limitar el listado al usuario y organización autorizados.
- Para la selección, mostrar solo tiendas asignadas y disponibles.
- No revelar tiendas de otras organizaciones.
- Utilizar un orden estable, siguiendo las convenciones existentes.
- Devolver una lista vacía si no hay resultados, salvo que el contrato vigente indique otra cosa.

## 15. Revocación

La revocación elimina únicamente la relación `usuario_tienda`.

No debe eliminar el usuario, la tienda ni la relación `trabajador_tienda`. Debe validar la organización autorizada y seguir las convenciones del módulo `UsuarioRol`.

Si la política existente impide eliminar físicamente esta relación, el agente debe informar la discrepancia antes de proponer otro mecanismo.

## 16. Integridad multi-organización

Preferir claves foráneas compuestas y restricciones declarativas de PostgreSQL, siguiendo el precedente de `UsuarioRol`.

No depender exclusivamente de validaciones C#. No agregar triggers si las restricciones declarativas existentes pueden garantizar la integridad.

## 17. Arquitectura

Respetar la arquitectura actual:

- **Domain:** entidad `UsuarioTienda` y reglas de dominio.
- **Application:** casos de uso, contratos y validaciones.
- **Infrastructure:** configuración EF Core, repositorio y migración.
- **API:** endpoints y DTOs HTTP.
- **Tests:** proyectos actuales de pruebas.

Reutilizar los patrones existentes. No crear capas ni abstracciones paralelas.

## 18. Manejo de errores

Seguir el mecanismo de errores existente:

- `400`: datos inválidos.
- `401`: autenticación ausente o inválida.
- `403`: scope o permisos insuficientes.
- `404`: usuario, tienda o asignación no encontrada dentro del ámbito permitido.
- `409`: asignación duplicada o conflicto de unicidad.
- `500`: error inesperado, sin exponer detalles internos de PostgreSQL.

No revelar información de otras organizaciones mediante los errores.

## 19. Concurrencia y tokens existentes

La restricción única de PostgreSQL es la garantía definitiva ante solicitudes concurrentes.

Antes de emitir un token con tienda, volver a validar la asignación. La revocación de una asignación no invalida automáticamente un JWT ya emitido; la revocación inmediata de tokens queda fuera de este módulo y debe respetar el mecanismo de expiración vigente.

## 20. Migración

- Crear la migración solo si la tabla no existe.
- Inspeccionar el esquema real y el historial de migraciones.
- Revisar el SQL generado, las FK compuestas y los índices.
- No borrar ni modificar datos existentes automáticamente.
- No aplicar migraciones a `optica` como parte de esta tarea.
- Probar la migración en `optica_test`.
- Si el esquema real difiere, informar antes de hacer cambios destructivos.

## 21. Pruebas de dominio

Cubrir al menos:

- Creación válida.
- Rechazo de identificadores inválidos según el patrón existente.
- Inmutabilidad de organización, usuario y tienda.
- Fecha de creación.
- Reglas de duplicidad en el caso de uso correspondiente.

## 22. Pruebas de aplicación

Cubrir al menos:

- Asignación válida.
- Usuario inexistente.
- Tienda inexistente.
- Usuario de otra organización.
- Tienda de otra organización.
- Usuario y tienda de organizaciones distintas.
- Usuario o tienda inactivos, si aplica.
- Asignación duplicada.
- Listado aislado por organización.
- Usuario sin tiendas asignadas.
- Selección de tienda válida.
- Rechazo de tienda no asignada.
- Revocación existente e inexistente.
- Conflictos de unicidad controlados.

## 23. Pruebas de integración

Utilizar PostgreSQL real; no usar EF Core InMemory como sustituto de pruebas relacionales.

Verificar:

- Persistencia de asignaciones.
- Integridad referencial de usuario y tienda.
- Restricción de organización compartida por las FK compuestas.
- Unicidad de `(usuario_id, tienda_id)`.
- Rechazo de relaciones entre organizaciones distintas.
- Aislamiento de listados.
- Revocación sin eliminar usuario, tienda o `trabajador_tienda`.
- Respuestas HTTP de autenticación y autorización.
- Aplicación de la migración en `optica_test`.

## 24. Pruebas del contexto JWT

Si el cambio de autenticación se implementa, cubrir:

- `IUsuarioContext.TiendaId` lee correctamente el claim.
- El token de organización seleccionado incluye `tienda_id`.
- Sin selección, no se inventa una tienda.
- El token de plataforma no recibe un `tienda_id` tenant.
- La selección rechaza tiendas no asignadas.
- Los endpoints que requieren tienda rechazan tokens sin contexto.
- Los endpoints de ámbito organización, como productos, siguen funcionando sin `tienda_id`.
- Se conservan `sub`, `organizacion_id` y `scope`.

## 25. Seguridad

- No confiar en IDs proporcionados por el cliente sin validarlos.
- Derivar la organización del contexto autenticado.
- Validar siempre la asignación usuario-tienda.
- No exponer hashes ni credenciales.
- Reutilizar las políticas existentes.
- Mantener aislamiento multi-tenant en consultas y repositorios.
- No registrar tokens JWT completos en logs.

## 26. Fuera de alcance

No implementar en esta tarea:

- CRUD completo de usuarios o tiendas.
- Reestructuración de `TrabajadorTienda`.
- Roles o permisos nuevos.
- Horarios, turnos o tienda principal permanente.
- Ventas, caja, compras, inventario o movimientos.
- Productos por tienda.
- Reescritura completa del login o refresh tokens.
- Revocación inmediata de JWT.
- Auditoría avanzada, RLS o cambios no relacionados.
- Aplicación de migraciones a `optica`.

## 27. Criterios de aceptación

1. Existe `UsuarioTienda` y `usuario_tienda`, si aún no existen.
2. Los campos coinciden con el modelo aprobado y las convenciones reales.
3. Usuario y tienda deben pertenecer a la misma organización.
4. PostgreSQL protege esa regla mediante restricciones declarativas.
5. No hay asignaciones duplicadas.
6. Un usuario puede tener varias tiendas asignadas.
7. No se modifica `TrabajadorTienda`.
8. Se respetan las políticas de autorización existentes.
9. No se manipulan asignaciones de otras organizaciones.
10. La selección de tienda se valida en el servidor.
11. `IUsuarioContext` puede exponer `TiendaId` cuando se implemente el cambio de autenticación.
12. Los endpoints de ámbito organización no requieren tienda por defecto.
13. Los endpoints de ámbito tienda pueden exigir un `tienda_id` válido.
14. Los errores se controlan adecuadamente.
15. Pasan las pruebas de dominio, aplicación e integración.
16. La migración se prueba en `optica_test`.
17. La base `optica` no se modifica como parte de esta tarea.
18. `dotnet build` termina sin errores.
19. Se reportan archivos modificados, migración y pruebas reales.
20. No se implementa funcionalidad fuera del alcance aprobado.

## 28. Instrucciones para el agente

1. Leer este SPEC completo.
2. Inspeccionar `UsuarioRol`, `Usuario`, `Tienda`, `TrabajadorTienda`, sus configuraciones EF Core, repositorios, casos de uso, controladores, políticas y pruebas.
3. Revisar `IUsuarioContext`, `HttpUsuarioContext`, `POST /api/auth/login`, `ITokenGenerator`, `JwtTokenGenerator` y las políticas `Organizacion`/`Platform`.
4. Verificar si ya existe una entidad, tabla, migración o endpoint equivalente.
5. Confirmar nombres y tipos de claves primarias/foráneas y claves únicas compuestas.
6. Determinar si `TrabajadorTienda` representa una relación distinta del acceso de cuenta; no fusionar modelos por su nombre.
7. Describir el cambio mínimo necesario para seleccionar tienda y emitir `tienda_id`; no romper el login ni modificar el token de plataforma.
8. Si la ampliación del login requiere una decisión no definida, reportarla antes de ampliar el alcance.
9. Crear la migración y revisar el SQL generado.
10. No aplicar la migración a `optica`; usar `optica_test`.
11. No modificar datos existentes ni ejecutar borrados automáticos.
12. Ejecutar pruebas y `dotnet build`.
13. Informar archivos modificados, migración, pruebas y resultados reales.
14. Documentar discrepancias entre el SPEC, el esquema y las convenciones.
15. No afirmar que una migración se aplicó si solo fue creada.

## 29. Implementación por fases

**Parte A — Relación `UsuarioTienda`:** entidad, configuración EF Core, restricciones, casos de uso de asignación/listado/revocación, autorización y pruebas.

**Parte B — Contexto de tienda en autenticación:** tiendas disponibles, selección validada, emisión de JWT con `tienda_id` y exposición de `IUsuarioContext.TiendaId`.

La Parte B depende de la Parte A, pero debe revisarse contra el contrato actual del login. Si se implementan juntas, mantener las responsabilidades separadas e informar claramente los cambios de cada parte.
