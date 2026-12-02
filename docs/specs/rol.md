# SPEC: Rol

## 1. Objetivo

Definir la entidad `Rol`, que representa un conjunto lógico de responsabilidades
dentro de una `Organizacion`.

Los roles son propios de cada organización y no son un catálogo global de la
plataforma.

Un rol podrá ser asignado posteriormente a uno o más usuarios de la misma
organización.

---

## 2. Alcance

Este SPEC cubre:

- creación de roles;
- consulta de roles;
- listado de roles por organización;
- edición de roles;
- activación y desactivación;
- unicidad del nombre dentro de una organización;
- pertenencia del rol a una organización.

Este SPEC NO cubre:

- permisos;
- relación Rol ↔ Permiso;
- autorización de endpoints;
- asignación de roles a usuarios;
- múltiples roles por usuario;
- roles globales de plataforma;
- jerarquía entre roles;
- herencia de roles.

Estos aspectos serán definidos posteriormente.

---

## 3. Modelo

```text
Organizacion 1 ─── N Rol

Cada rol pertenece exactamente a una organización.
Una organización puede tener múltiples roles.
Un rol no puede pertenecer a más de una organización.

4. Entidad
Rol
├── id
├── organizacion_id
├── nombre
├── descripcion
├── activo
└── fecha_creacion

id
- Identificador único del rol.
- Generado por el sistema.
- Inmutable.
organizacion_id
- Identifica la organización propietaria del rol.
- Obligatorio.
- La organización debe existir.
- Inmutable después de crear el rol.
nombre
- Obligatorio.
- Debe eliminar espacios al inicio y final (Trim).
- Debe ser único dentro de la organización.
- La comparación de unicidad debe ser case-insensitive.
- Se conserva la representación ingresada después de aplicar Trim.
- No se permite vacío.
Ejemplo:
Administrador
ADMINISTRADOR
 administrador

deben considerarse el mismo rol dentro de una organización.
Dos organizaciones diferentes pueden tener roles con el mismo nombre.
descripcion
- Opcional.
- Debe eliminar espacios al inicio y final.
- Una cadena vacía después de Trim se normaliza a null.
- No necesita ser única.
activo
- Obligatorio.
- Por defecto true al crear.
- Permite controlar si el rol está disponible para nuevas asignaciones.
- Desactivar un rol no elimina sus datos.
- Un rol puede ser reactivado.
fecha_creacion
- Obligatoria.
- Generada por el sistema.
- Debe almacenarse en UTC.
- Inmutable.
5. Reglas de negocio
RN-01 — Pertenencia a organización
Todo rol debe pertenecer exactamente a una organización existente.
RN-02 — Aislamiento por organización
Los roles pertenecen exclusivamente a su organización.
Una organización no puede consultar, modificar, desactivar o reactivar
roles pertenecientes a otra organización.
RN-03 — Nombre único por organización
No puede existir:
Organizacion 1
├── Administrador
└── ADMINISTRADOR   ❌

Pero sí:
Organizacion 1
└── Administrador

Organizacion 2
└── Administrador   ✓

RN-04 — Descripción opcional
La descripción puede ser omitida.
Si se recibe una cadena vacía o únicamente espacios, se almacena como null.
RN-05 — Activación
Todo rol nuevo se crea activo.
RN-06 — Desactivación lógica
Desactivar un rol no elimina físicamente el registro.
RN-07 — Reactivación
Un rol inactivo puede ser reactivado.
La reactivación no modifica fecha_creacion.
RN-08 — Inmutabilidad
No se pueden modificar mediante una operación normal de edición:
- id
- organizacion_id
- fecha_creacion
6. Estado del rol
El campo activo representa si el rol está disponible para nuevas asignaciones.
Un rol:
activo = true

puede ser utilizado para asignar usuarios.
Un rol:
activo = false

no debe estar disponible para nuevas asignaciones.
El comportamiento de los usuarios que ya tengan asignado un rol que posteriormente
sea desactivado será definido en el SPEC de asignación de roles a usuarios.
Este SPEC no define automáticamente la desasignación de usuarios.
7. Persistencia
La base de datos debe garantizar:
- FK organizacion_id hacia Organizacion;
- unicidad case-insensitive de nombre dentro de una organización;
- integridad de los campos obligatorios.
Conceptualmente:
UNIQUE (
    organizacion_id,
    lower(nombre)
)

La implementación concreta queda a criterio de Infrastructure, respetando esta
invariante.
8. Operaciones de aplicación
Crear rol
Entrada conceptual:
organizacion_id
nombre
descripcion?

Resultado:
Rol creado

Obtener rol
Debe devolver:
id
organizacion_id
nombre
descripcion
activo
fecha_creacion

Listar roles
Debe permitir consultar los roles pertenecientes a una organización.
Editar rol
Permite modificar:
- nombre;
- descripción.
No permite modificar:
- id;
- organizacion_id;
- fecha_creacion.
Desactivar
Cambia:
activo = false

Reactivar
Cambia:
activo = true

9. Relación futura con Usuario
La asignación de roles a usuarios será definida en un SPEC separado.
La relación prevista es:
Organizacion
│
├── Rol
│
└── Usuario
      │
      └── Rol

El rol asignado a un usuario debe pertenecer a la misma organización que
el usuario.
No se permitirá conceptualmente:
Usuario de Organizacion A
        ↓
Rol de Organizacion B   ❌

La regla de integridad correspondiente deberá reforzarse en la capa de aplicación
y, cuando corresponda, en la persistencia.
10. Fuera de alcance
No implementar en este SPEC:
- permisos;
- RolPermiso;
- autorización;
- políticas;
- claims de permisos;
- múltiples roles por usuario;
- jerarquía de roles;
- herencia de roles;
- roles globales de plataforma;
- asociación directa con trabajadores.
11. Criterios de aceptación
Creación
- [ ] Se puede crear un rol asociado a una organización existente.
- [ ] No se puede crear un rol sin organización.
- [ ] nombre es obligatorio.
- [ ] nombre se normaliza mediante Trim.
- [ ] Un rol nuevo queda activo.
- [ ] fecha_creacion se genera en UTC.
Unicidad
- [ ] El nombre es único dentro de la organización ignorando mayúsculas/minúsculas.
- [ ] El mismo nombre puede existir en otra organización.
Descripción
- [ ] La descripción es opcional.
- [ ] Una descripción vacía se almacena como null.
Estado
- [ ] Un rol puede ser desactivado.
- [ ] Un rol desactivado conserva sus datos.
- [ ] Un rol puede ser reactivado.
- [ ] Un rol inactivo no está disponible para nuevas asignaciones.
Edición
- [ ] Se puede modificar el nombre.
- [ ] Se puede modificar la descripción.
- [ ] No se puede modificar organizacion_id.
- [ ] No se puede modificar fecha_creacion.
Aislamiento
- [ ] Una organización no puede consultar roles de otra organización.
- [ ] Una organización no puede modificar roles de otra organización.
- [ ] Una organización no puede desactivar roles de otra organización.
- [ ] Una organización no puede reactivar roles de otra organización.