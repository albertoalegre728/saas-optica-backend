# SPEC — UsuarioRol

## 1. Objetivo

Definir la relación entre `Usuario` y `Rol` dentro de una `Organizacion`.

`UsuarioRol` representa una asignación de un rol a un usuario.

La relación entre `Usuario` y `Rol` es de muchos a muchos:

```text
Usuario N ─── N Rol
       │
   UsuarioRol

Tanto Usuario como Rol mantienen su propio ciclo de vida.
UsuarioRol es responsable únicamente de la asignación entre ambos.
2. Modelo
UsuarioRol
├── id
├── usuario_id
├── rol_id
└── fecha_creacion

Relaciones:
Organizacion
├── Usuario
│    └── UsuarioRol
│
└── Rol
     └── UsuarioRol

La organización del usuario y la organización del rol deben ser la misma.
3. Reglas de negocio
3.1 Pertenencia a la organización
Un UsuarioRol solamente puede relacionar:
Usuario.organizacion_id
=
Rol.organizacion_id

No se permite asignar un rol de una organización a un usuario de otra organización.
Ejemplo inválido:
Organización A
└── Usuario Juan

Organización B
└── Rol Administrador

UsuarioRol
└── Juan → Administrador   ❌

Ejemplo válido:
Organización A
├── Usuario Juan
└── Rol Administrador

UsuarioRol
└── Juan → Administrador   ✅

La validación debe existir tanto en la capa de aplicación como en la persistencia.
3.2 Usuario
El usuario debe existir antes de crear una asignación.
No se permite crear un UsuarioRol apuntando a un usuario inexistente.
El usuario debe pertenecer a la organización correspondiente al rol.
3.3 Rol
El rol debe existir antes de crear una asignación.
No se permite crear un UsuarioRol apuntando a un rol inexistente.
El rol debe pertenecer a la misma organización que el usuario.
3.4 Roles activos
Solo se pueden realizar nuevas asignaciones a roles activos.
No se permite asignar un rol que esté desactivado.
Ejemplo:
Rol VENDEDOR
activo = false

UsuarioRol
Usuario → VENDEDOR

debe rechazarse.
3.5 Usuarios activos
Solo se pueden realizar nuevas asignaciones a usuarios activos.
No se permite asignar roles a un usuario que esté desactivado.
3.6 Asignación duplicada
Un usuario no puede tener dos veces el mismo rol.
Ejemplo:
Usuario: Juan
Rol: VENDEDOR

UsuarioRol
Juan → VENDEDOR

No se permite crear nuevamente:
Juan → VENDEDOR

Debe producirse un conflicto de negocio.
La combinación:
(usuario_id, rol_id)

debe ser única.
4. Estado de la asignación
UsuarioRol no tendrá inicialmente un campo activo.
La existencia del registro representa que la asignación está vigente.
Para retirar un rol de un usuario se elimina la relación UsuarioRol.
Esto permite mantener simple la entidad mientras no exista un requerimiento de auditoría histórica de asignaciones.
No se implementará eliminación lógica para UsuarioRol en esta primera versión.
5. Comportamiento ante desactivación
5.1 Desactivar Usuario
Cuando un Usuario sea desactivado:
- Sus asignaciones UsuarioRol permanecen almacenadas.
- No se eliminan las asignaciones.
- Mientras el usuario esté inactivo, sus roles no podrán utilizarse para autenticación/autorización.
Si posteriormente el usuario es reactivado, sus asignaciones existentes continúan vigentes.
Ejemplo:
Juan
activo = false

UsuarioRol
Juan → VENDEDOR
Juan → SUPERVISOR

Al reactivar:
Juan
activo = true

continúa teniendo:
Juan → VENDEDOR
Juan → SUPERVISOR

No se requiere volver a asignarlos.
5.2 Desactivar Rol
Cuando un Rol sea desactivado:
- Sus asignaciones UsuarioRol permanecen almacenadas.
- No se eliminan automáticamente.
- No se permiten nuevas asignaciones a ese rol.
- Las asignaciones existentes dejan de ser efectivas mientras el rol permanezca inactivo.
Si posteriormente el rol es reactivado, las asignaciones existentes vuelven a estar disponibles.
Ejemplo:
Rol SUPERVISOR
activo = false

UsuarioRol
Juan → SUPERVISOR
Pedro → SUPERVISOR

Las relaciones permanecen.
Al reactivar:
Rol SUPERVISOR
activo = true

las asignaciones vuelven a ser efectivas.
6. Eliminación de asignación
Debe existir una operación específica para retirar un rol de un usuario.
Ejemplo:
Juan → VENDEDOR
Juan → SUPERVISOR

Si se retira SUPERVISOR:
Juan → VENDEDOR

La asignación Juan → SUPERVISOR se elimina físicamente.
Esto no elimina:
- el usuario.
- el rol.
- otras asignaciones del usuario.
7. Múltiples roles
Un usuario puede tener múltiples roles.
Ejemplo:
Usuario Juan

Roles:
├── VENDEDOR
├── SUPERVISOR
└── CAJERO

No existe un límite de roles por usuario en esta versión.
8. Usuario sin roles
Un usuario puede existir sin tener ningún rol asignado.
La creación de un usuario no requiere automáticamente la creación de un UsuarioRol.
La obligatoriedad de tener al menos un rol, si fuese necesaria, deberá definirse posteriormente como una regla de autorización o de operación.
9. Rol sin usuarios
Un rol puede existir sin usuarios asignados.
Esto permite crear y configurar previamente los roles de una organización.
10. Persistencia
La tabla deberá contener:
usuario_rol
├── id
├── usuario_id
├── rol_id
└── fecha_creacion

Restricciones:
PK:
    id

FK:
    usuario_id -> usuario.id
    rol_id     -> rol.id

UNIQUE:
    (usuario_id, rol_id)

fecha_creacion:
- se genera automáticamente.
- se almacena en UTC.
- no se modifica posteriormente.
11. Integridad de organización
La base de datos debe impedir que una asignación relacione usuarios y roles de organizaciones diferentes.
No es suficiente confiar únicamente en la validación de la aplicación.
La solución de persistencia debe garantizar:
Usuario.organizacion_id = Rol.organizacion_id

para cada UsuarioRol.
La implementación concreta de esta restricción deberá resolverse durante el diseño de persistencia, manteniendo la regla de negocio como requisito obligatorio.

> **Nota de implementación (persistencia).** El modelo lógico de `UsuarioRol` contiene cuatro campos. La implementación física añade la columna técnica `organizacion_id` como discriminador de dos claves foráneas compuestas:
>
> - `(usuario_id, organizacion_id) -> usuario(id, organizacion_id)`
> - `(rol_id, organizacion_id) -> rol(id, organizacion_id)`
>
> Esto garantiza en PostgreSQL que `Usuario.organizacion_id = Rol.organizacion_id` sin triggers, siguiendo el mismo patrón de `trabajador_tienda` y `profesional_salud`. La columna no se expone en los DTOs. Decisión completa en `docs/arquitectura/adr-usuario-rol-organizacion.md`.
12. Operaciones
Asignar rol
Permite asignar un rol a un usuario.
Validaciones:
1. Usuario existente.
2. Rol existente.
3. Usuario y rol pertenecen a la misma organización.
4. Usuario activo.
5. Rol activo.
6. La asignación no existe previamente.
Listar roles de usuario
Permite obtener los roles asignados a un usuario.
La consulta debe respetar el aislamiento por organización.
Solo deben considerarse como roles efectivos aquellos cuyo:
Usuario.activo = true
Rol.activo = true

La consulta puede devolver también los roles inactivos cuando explícitamente se solicite información administrativa.
Listar usuarios de un rol
Permite obtener los usuarios que tienen asignado un determinado rol.
La consulta debe respetar el aislamiento por organización.
Retirar rol
Elimina la relación entre el usuario y el rol.
No elimina el usuario ni el rol.
13. DTOs
La asignación no debe exponer información sensible del usuario.
Las respuestas pueden representar la relación utilizando identificadores y datos descriptivos:
UsuarioRolDto
├── id
├── usuario_id
├── rol_id
└── fecha_creacion

Cuando se necesite información enriquecida, podrá utilizarse un DTO específico que incluya:
usuario
rol

sin exponer password_hash ni otros datos sensibles.
14. Seguridad y aislamiento
Todas las operaciones deben ejecutarse dentro del contexto de una organización.
No se permite:
- consultar asignaciones de otra organización.
- crear asignaciones entre organizaciones.
- modificar asignaciones de otra organización.
- eliminar asignaciones de otra organización.
El organizacion_id no debe ser proporcionado libremente por el cliente para determinar el tenant de una asignación.
Debe derivarse del contexto autorizado y utilizarse para validar la pertenencia del usuario y del rol.
15. Fuera de alcance
No forma parte de este SPEC:
- permisos.
- relación RolPermiso.
- autorización por permisos.
- jerarquía de roles.
- herencia de roles.
- roles globales.
- roles de plataforma.
- auditoría histórica de asignaciones.
- fecha de expiración de una asignación.
- asignaciones temporales.
- prioridades entre roles.
- rol principal.
- límite máximo de roles por usuario.
- aprobación de asignaciones.
- workflow de aprobación.
16. Criterios de aceptación
1. Un usuario puede tener múltiples roles.
2. Un rol puede estar asignado a múltiples usuarios.
3. Un usuario puede existir sin roles.
4. Un rol puede existir sin usuarios.
5. No puede existir una asignación duplicada usuario + rol.
6. Solo se pueden crear asignaciones entre usuario y rol de la misma organización.
7. No se puede asignar un rol inactivo.
8. No se puede asignar un rol a un usuario inactivo.
9. Desactivar un usuario no elimina sus asignaciones.
10. Desactivar un rol no elimina sus asignaciones.
11. Las asignaciones de un usuario inactivo no son efectivas.
12. Las asignaciones de un rol inactivo no son efectivas.
13. Reactivar un usuario conserva sus asignaciones anteriores.
14. Reactivar un rol conserva sus asignaciones anteriores.
15. Retirar un rol elimina únicamente la relación UsuarioRol.
16. fecha_creacion es UTC e inmutable.
17. Las operaciones respetan el aislamiento por organización.
18. password_hash nunca se expone a través de UsuarioRol.