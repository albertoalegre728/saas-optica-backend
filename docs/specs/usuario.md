# SPEC — Usuario

## 1. Objetivo

Definir la entidad `Usuario`, responsable de representar una cuenta de acceso perteneciente a una `Organizacion`.

`Usuario` representa una identidad de autenticación dentro de un tenant.

La asignación de roles y permisos no forma parte de esta entidad y será definida
posteriormente mediante entidades y SPECs independientes.

---

## 2. Modelo

```text
Usuario
├── id
├── organizacion_id
├── username
├── email
├── password_hash
├── nombre
├── activo
└── fecha_creacion

Relación:
Organizacion 1 ─── N Usuario

Cada usuario pertenece exactamente a una organización.
3. Reglas de negocio
3.1 Organización
- organizacion_id es obligatorio.
- El usuario debe pertenecer exactamente a una organización.
- organizacion_id no puede modificarse después de crear el usuario.
- Todas las operaciones sobre usuarios deben respetar el aislamiento por organización.
- Un usuario de una organización no puede ser consultado ni modificado desde otra organización.
3.2 Username
- username es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
- La comparación para unicidad es case-insensitive.
- La unicidad se aplica dentro de la organización.
- El valor almacenado conserva la capitalización proporcionada después del Trim.
Ejemplo:
admin
Admin
 ADMIN

representan el mismo username para efectos de unicidad dentro de una organización.
Un mismo username puede existir en organizaciones diferentes.
3.3 Email
- email es obligatorio.
- Debe aplicarse Trim.
- Debe tener formato válido.
- La comparación para unicidad es case-insensitive.
- La unicidad se aplica dentro de la organización.
- El email se almacena normalizado a minúsculas.
Ejemplo:
Usuario@Empresa.com
usuario@empresa.com

representan el mismo email para efectos de unicidad dentro de una organización.
Un mismo email puede existir en organizaciones diferentes.
3.4 Password
- La entidad almacena únicamente password_hash.
- Nunca se almacena la contraseña en texto plano.
- La contraseña nunca debe formar parte de DTOs de respuesta.
- La contraseña nunca debe aparecer en logs.
- El cambio de contraseña debe realizarse mediante una operación específica.
- La generación y verificación del hash pertenece a una abstracción de seguridad y no al dominio.
3.5 Nombre
- nombre es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
- Representa el nombre visible del usuario dentro de la aplicación.
3.6 Estado
- activo indica si la cuenta puede utilizarse para autenticación.
- Al crear un usuario, activo = true.
- Un usuario inactivo no puede autenticarse.
- La desactivación es lógica.
- La reactivación vuelve a habilitar la cuenta.
- No existe eliminación física como operación normal.
3.7 Fecha de creación
- fecha_creacion se genera automáticamente.
- Debe almacenarse en UTC.
- No puede modificarse posteriormente.
4. Persistencia
La tabla deberá contener:
usuario
├── id
├── organizacion_id
├── username
├── email
├── password_hash
├── nombre
├── activo
└── fecha_creacion

Restricciones:
PK:
    id

FK:
    organizacion_id -> organizacion.id

UNIQUE:
    (organizacion_id, lower(username))
    (organizacion_id, lower(email))

Se deben utilizar restricciones/índices únicos en PostgreSQL para garantizar la
unicidad case-insensitive dentro de cada organización.
5. Operaciones
5.1 Crear usuario
Debe permitir crear un usuario asociado a una organización.
Validaciones:
- organización existente.
- username válido.
- username no duplicado dentro de la organización.
- email válido.
- email no duplicado dentro de la organización.
- nombre válido.
- contraseña procesada como hash.
El usuario se crea inicialmente como activo.
5.2 Obtener usuario
Debe permitir obtener un usuario por id.
La consulta debe validar que el usuario pertenece a la organización del contexto.
5.3 Listar usuarios
Debe permitir listar los usuarios pertenecientes a una organización.
Debe poder filtrarse por estado:
activo
inactivo

5.4 Editar usuario
Debe permitir modificar:
- username
- email
- nombre
No se permite modificar:
- id
- organizacion_id
- fecha_creacion
La contraseña no forma parte de esta operación.
5.5 Desactivar usuario
Cambia:
activo = false

No elimina físicamente el registro.
5.6 Reactivar usuario
Cambia:
activo = true

5.7 Cambiar contraseña
Debe existir como operación independiente.
El cambio de contraseña no debe mezclarse con la edición general del usuario.
La contraseña recibida debe transformarse inmediatamente en un hash seguro.
Nunca debe almacenarse ni devolverse la contraseña en texto plano.
6. DTOs
Las respuestas nunca deben exponer:
password_hash

Un DTO de respuesta puede contener:
id
organizacion_id
username
email
nombre
activo
fecha_creacion

La contraseña solamente se recibe en operaciones específicas que requieran
establecerla o cambiarla y nunca se devuelve.
7. Seguridad
La autenticación y autorización no forman parte de este SPEC.
Este SPEC únicamente define la cuenta de usuario y sus reglas de ciclo de vida.
Los mecanismos de:
- login
- JWT
- refresh tokens
- logout
- MFA
- recuperación de contraseña
- permisos
- autorización
se definirán en SPECs independientes.
8. Aislamiento multi-tenant
Usuario es una entidad perteneciente a una organización.
Todas las operaciones deben ejecutarse dentro del contexto de una organización.
No se permite:
- consultar usuarios de otra organización.
- modificar usuarios de otra organización.
- desactivar usuarios de otra organización.
- reactivar usuarios de otra organización.
- cambiar la contraseña de usuarios de otra organización.
La organización del usuario no puede cambiarse mediante las operaciones normales.
9. Fuera de alcance
No forma parte de este SPEC:
- roles.
- asignación de roles.
- permisos.
- relación Rol-Permiso.
- autorización por permisos.
- jerarquía de roles.
- roles globales.
- roles de plataforma.
- relación con Trabajador.
- múltiples organizaciones por usuario.
- sesiones.
- refresh tokens.
- MFA.
- recuperación de contraseña.
- bloqueo por intentos fallidos.
- auditoría avanzada.
10. Criterios de aceptación
1. No puede existir un usuario sin organización.
2. username es único dentro de la organización ignorando mayúsculas/minúsculas.
3. email es único dentro de la organización ignorando mayúsculas/minúsculas.
4. El mismo username puede existir en organizaciones diferentes.
5. El mismo email puede existir en organizaciones diferentes.
6. Un usuario inactivo no puede autenticarse.
7. La contraseña nunca se almacena en texto plano.
8. password_hash nunca se devuelve en un DTO.
9. organizacion_id no puede modificarse.
10. fecha_creacion no puede modificarse.
11. La desactivación no elimina físicamente al usuario.
12. El cambio de contraseña es independiente de la edición general.
13. Todas las operaciones respetan el aislamiento por organización.
14. La creación de un usuario establece activo = true.
15. La reactivación establece activo = true.
16. La desactivación establece activo = false.
