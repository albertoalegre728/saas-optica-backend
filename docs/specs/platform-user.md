# SPEC — PlatformUser

## 1. Objetivo

Definir la entidad `PlatformUser`, que representa a una persona autorizada para
administrar la plataforma SaaS Optica Platform desde el backoffice de plataforma.

Un `PlatformUser` pertenece al ámbito de la plataforma y no pertenece a una
`Organizacion`.

La entidad `PlatformUser` es independiente de la entidad `Usuario`, que
representará posteriormente a los usuarios de una organización/tenant.

---

## 2. Alcance

Este SPEC define:

- Entidad `PlatformUser`.
- Reglas de dominio.
- Identidad y unicidad.
- Estado activo/inactivo.
- Credenciales almacenadas de forma segura.
- Creación y modificación del usuario.
- Desactivación y reactivación.

Este SPEC NO define todavía:

- JWT.
- Login.
- Refresh tokens.
- Recuperación de contraseña.
- MFA/2FA.
- Roles y permisos de plataforma.
- Auditoría avanzada.
- SSO/OAuth.
- Gestión de organizaciones.

Estos aspectos serán definidos en SPECs posteriores.

---

## 3. Entidad

### PlatformUser

Campos:

- `id`
- `username`
- `email`
- `password_hash`
- `nombre`
- `activo`
- `fecha_creacion`

### Reglas

`id`:

- Identificador único.
- Generado por el sistema.

`username`:

- Obligatorio.
- Debe eliminar espacios al inicio y final.
- Debe ser único.
- La comparación de unicidad debe ser case-insensitive.

`email`:

- Obligatorio.
- Debe tener un formato válido.
- Debe ser único.
- La comparación de unicidad debe ser case-insensitive.
- Debe almacenarse normalizado.

`password_hash`:

- Obligatorio para una cuenta autenticable.
- Nunca debe almacenarse la contraseña en texto plano.
- La contraseña nunca debe formar parte de logs, DTOs de respuesta
  ni mensajes de error.

`nombre`:

- Obligatorio.
- Representa el nombre visible del administrador de plataforma.

`activo`:

- Indica si el usuario puede utilizar la plataforma.
- Un usuario inactivo no podrá autenticarse.

`fecha_creacion`:

- Se establece al crear el usuario.
- No debe modificarse posteriormente.

---

## 4. Reglas de negocio

### 4.1 Unicidad

No pueden existir dos `PlatformUser` con el mismo:

- username, ignorando mayúsculas/minúsculas.
- email, ignorando mayúsculas/minúsculas.

La unicidad debe estar respaldada por la base de datos,
no solamente por una validación de aplicación.

### 4.2 Usuarios inactivos

Un `PlatformUser` inactivo:

- permanece almacenado.
- no puede autenticarse.
- puede ser reactivado posteriormente.

### 4.3 Eliminación

No se contempla eliminación física como operación normal.

La desactivación será el mecanismo normal para retirar el acceso.

### 4.4 Contraseña

La contraseña recibida durante la creación o cambio de contraseña:

- nunca se persiste directamente.
- debe transformarse mediante un mecanismo seguro de hashing.
- nunca debe devolverse en una respuesta API.

El algoritmo concreto de hashing será definido por el SPEC de autenticación.

---

## 5. Seguridad

`PlatformUser` pertenece exclusivamente al ámbito de plataforma.

Un `Usuario` perteneciente a una `Organizacion` no se considera automáticamente
un `PlatformUser`.

No debe existir una relación:

`PlatformUser -> Organizacion`

porque el usuario de plataforma administra el sistema desde el
ámbito del proveedor SaaS.

La autorización de las operaciones de plataforma será definida posteriormente.

---

## 6. Operaciones previstas

Las operaciones de aplicación previstas son:

- Crear PlatformUser.
- Obtener PlatformUser por id.
- Listar PlatformUsers.
- Editar datos permitidos.
- Desactivar PlatformUser.
- Reactivar PlatformUser.

El cambio de contraseña será una operación independiente y no debe aceptar
ni devolver `password_hash` directamente.

---

## 7. DTOs

Los DTOs de entrada y salida no deben exponer `password_hash`.

Ejemplo conceptual:

### CrearPlatformUserDto

- username
- email
- password
- nombre

### EditarPlatformUserDto

- username
- email
- nombre

### PlatformUserDto

- id
- username
- email
- nombre
- activo
- fecha_creacion

La contraseña solamente aparecerá en comandos específicos relacionados con
credenciales.

---

## 8. Fuera de alcance

No implementar en esta SPEC:

- JWT.
- Refresh tokens.
- Login.
- Logout server-side.
- MFA.
- Recuperación de contraseña.
- Roles.
- Permisos.
- Auditoría.
- Suscripciones.
- Organizaciones.
- Usuarios de tenant.

---

## 9. Criterios de aceptación

1. Se puede crear un PlatformUser válido.
2. No se puede crear un PlatformUser con username duplicado.
3. La comparación de username es case-insensitive.
4. No se puede crear un PlatformUser con email duplicado.
5. La comparación de email es case-insensitive.
6. El password nunca se almacena en texto plano.
7. El password_hash nunca aparece en DTOs de salida.
8. Un PlatformUser puede ser desactivado.
9. Un PlatformUser desactivado puede ser reactivado.
10. Un PlatformUser inactivo permanece almacenado.
11. La base de datos garantiza la unicidad de username y email.
12. La entidad no tiene dependencia con Organizacion.