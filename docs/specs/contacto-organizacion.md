# SPEC — Contacto de Organización

## 1. Propósito

`ContactoOrganizacion` representa a una persona de contacto asociada a una
`Organizacion`.

Una organización puede tener cero, uno o múltiples contactos.

Un contacto pertenece exclusivamente a una organización.

Un `ContactoOrganizacion` no representa una cuenta de acceso al sistema.

La existencia de un contacto no le concede autenticación ni permisos.

---

## 2. Entidad

ContactoOrganizacion
├── id
├── organizacion_id
├── nombres
├── apellido_paterno
├── apellido_materno
├── dni
├── email
├── telefono
├── celular
├── cargo
├── es_principal
├── activo
└── fecha_creacion

---

## 3. Relación

La relación es:

Organizacion 1 ─── N ContactoOrganizacion

`organizacion_id` es obligatorio y representa la organización propietaria
del contacto.

Un contacto no puede existir sin una organización.

---

## 4. Reglas de dominio

### 4.1 Id

- Generado por PostgreSQL.
- No puede ser proporcionado por el cliente al crear.
- No puede modificarse.

### 4.2 OrganizacionId

- Obligatorio.
- Debe corresponder a una organización existente.
- No puede modificarse después de crear el contacto.
- Un contacto pertenece a una única organización.

### 4.3 Nombres

- Obligatorio.
- No puede estar vacío después de `Trim`.
- Se almacena sin espacios externos.

### 4.4 Apellidos

- Obligatorio.
- No puede estar vacío después de `Trim`.
- Se almacena sin espacios externos.

### 4.5 DNI

- Obligatorio.
- Debe contener exactamente 8 dígitos numéricos.
- Debe aceptar únicamente caracteres ASCII del 0 al 9.
- Se aplica `Trim` antes de validar.
- El DNI no es necesariamente único globalmente.
- La unicidad, si corresponde, debe evaluarse dentro del contexto de la
  organización.

### 4.6 Email

- Opcional.
- Si se proporciona, debe eliminar espacios externos.
- Si se proporciona, debe tener un formato de email válido.
- No se establece unicidad global en esta iteración.

### 4.7 Teléfono

- Opcional.
- Se aplica `Trim`.
- No se establece una validación específica de formato en esta iteración.

### 4.8 Celular

- Opcional.
- Se aplica `Trim`.
- No se establece una validación específica de formato en esta iteración.

### 4.9 Cargo

- Opcional.
- Se aplica `Trim`.
- No se utiliza un catálogo de cargos en esta iteración.

### 4.10 EsPrincipal

- Indica si el contacto es el contacto principal de la organización.
- Al crear un contacto, por defecto será `false`, salvo que el caso de uso
  indique explícitamente que será principal.
- Una organización puede tener como máximo un contacto principal activo.

Si un contacto se establece como principal, el contacto principal activo
anterior debe dejar de ser principal.

### 4.11 Activo

- Se crea como `true`.
- La desactivación es lógica.
- Un contacto inactivo no debe considerarse disponible como contacto operativo.
- No se elimina físicamente mediante las operaciones normales.

### 4.12 FechaCreacion

- Se genera automáticamente.
- Se almacena en UTC.
- No puede ser proporcionada por el cliente.
- No puede modificarse.

---

## 5. Normalización

Antes de validar y persistir:

- nombres → `Trim`
- apellidos → `Trim`
- DNI → `Trim`
- email → `Trim`
- telefono → `Trim`
- celular → `Trim`
- cargo → `Trim`

Los valores opcionales vacíos deben almacenarse como `null`.

No se debe modificar la capitalización de nombres, apellidos o cargo.

---

## 6. Unicidad

No se establece unicidad global para DNI, email, teléfono o celular.

La relación entre contacto y organización constituye el contexto natural
del contacto.

La regla de contacto principal debe estar protegida tanto a nivel de
aplicación como de persistencia cuando sea posible.

Debe existir como máximo un contacto principal activo por organización.

---

## 7. Operaciones

### Crear

Crear un contacto asociado a una organización existente.

### Obtener por ID

Obtener un contacto específico.

### Listar por organización

Obtener los contactos pertenecientes a una organización.

Debe poder filtrarse por:

- activos
- inactivos
- todos

### Editar

Permite modificar:

- nombres
- apellidos
- DNI
- email
- teléfono
- celular
- cargo
- es_principal

No permite modificar:

- id
- organizacion_id
- activo
- fecha_creacion

### Desactivar

Cambia:

`activo = false`

Si el contacto era principal, deja de ser contacto principal.

### Reactivar

Cambia:

`activo = true`

La reactivación no debe convertir automáticamente al contacto en principal.

---

## 8. API

El CRUD pertenece al contexto de plataforma.

Ruta base:

`/api/platform/organizaciones/{organizacionId}/contactos`

Endpoints:

### Crear

`POST /api/platform/organizaciones/{organizacionId}/contactos`

### Listar

`GET /api/platform/organizaciones/{organizacionId}/contactos`

Parámetro opcional:

`activo=true|false`

### Obtener

`GET /api/platform/organizaciones/{organizacionId}/contactos/{id}`

### Editar

`PUT /api/platform/organizaciones/{organizacionId}/contactos/{id}`

### Desactivar

`PATCH /api/platform/organizaciones/{organizacionId}/contactos/{id}/desactivar`

### Reactivar

`PATCH /api/platform/organizaciones/{organizacionId}/contactos/{id}/reactivar`

---

## 9. Autenticación

Todos los endpoints requieren:

- JWT válido.
- contexto `platform`.

Debe reutilizarse la autenticación y política de plataforma existente.

No debe implementarse un mecanismo de autenticación nuevo.

---

## 10. Autorización

Este SPEC no implementa roles ni permisos.

La autorización granular de PlatformUser será definida posteriormente.

Mientras tanto, los endpoints requieren autenticación de plataforma.

---

## 11. Validación de Organización

Al crear un contacto:

- La organización debe existir.
- Si no existe → `404 Not Found`.

No se debe aceptar un `organizacionId` inexistente.

El contacto debe quedar asociado únicamente a la organización indicada en
la ruta.

---

## 12. Seguridad y aislamiento

Un contacto pertenece a una organización específica.

La API no debe permitir manipular un contacto perteneciente a otra
organización mediante un `organizacionId` diferente.

Debe verificarse que:

`contacto.organizacion_id == organizacionId de la ruta`

Si no coincide, el recurso no debe ser manipulado.

---

## 13. Persistencia

Tabla:

`contacto_organizacion`

Columnas:

- `id`
- `organizacion_id`
- `nombres`
- `apellidos`
- `dni`
- `email`
- `telefono`
- `celular`
- `cargo`
- `es_principal`
- `activo`
- `fecha_creacion`

`organizacion_id` será foreign key hacia:

`organizacion.id`

Debe existir un índice sobre `organizacion_id`.

Debe existir una restricción de integridad referencial.

La eliminación física de una organización no debe provocar eliminación
automática de contactos en esta iteración.

---

## 14. DTOs

### CrearContactoOrganizacionDto

- nombres
- apellidos
- dni
- email
- telefono
- celular
- cargo
- es_principal

`organizacionId` proviene de la ruta.

### EditarContactoOrganizacionDto

- nombres
- apellidos
- dni
- email
- telefono
- celular
- cargo
- es_principal

### ContactoOrganizacionDto

- id
- organizacion_id
- nombres
- apellidos
- dni
- email
- telefono
- celular
- cargo
- es_principal
- activo
- fecha_creacion

---

## 15. Errores

### Organización inexistente

`404 Not Found`

### Contacto inexistente

`404 Not Found`

### Contacto perteneciente a otra organización

`404 Not Found`

No se debe revelar mediante un error diferente que el contacto existe
en otra organización.

### Datos inválidos

`400 Bad Request`

### Sin autenticación

`401 Unauthorized`

Los errores no deben exponer excepciones internas ni detalles de PostgreSQL.

---

## 16. Arquitectura

### Domain

- `ContactoOrganizacion`
- reglas de dominio relacionadas con el contacto.

Sin dependencias de:

- ASP.NET Core
- EF Core
- PostgreSQL
- HTTP
- JWT

### Application

- `IContactoOrganizacionRepository`
- `ContactoOrganizacionService`
- DTOs
- validaciones
- casos de uso.

### Infrastructure

- configuración EF Core
- repositorio
- foreign key
- índices
- migración.

### API

- controller de contactos.
- rutas anidadas bajo organizaciones.
- JWT/policy existente.
- middleware de errores existente.

El controller debe permanecer delgado.

---

## 17. Tests

### Domain

Probar:

- creación válida.
- nombres obligatorios.
- apellidos obligatorios.
- DNI válido.
- DNI inválido.
- email válido.
- email inválido.
- campos opcionales.
- normalización.
- creación activa.
- fecha de creación.
- reglas de contacto principal.

### Application

Probar:

- creación.
- organización inexistente.
- obtener.
- contacto inexistente.
- listado por organización.
- filtro activo/inactivo.
- edición.
- desactivación.
- reactivación.
- contacto principal.
- intento de manipular contacto de otra organización.

### Integration

Utilizar PostgreSQL real.

Probar:

- creación persistida.
- foreign key.
- listado por organización.
- edición.
- desactivación.
- reactivación.
- contacto principal.
- organización inexistente.
- contacto inexistente.
- contacto de otra organización.
- sin JWT → 401.
- JWT inválido/expirado → 401.

No utilizar EF Core InMemory para integración.

---

## 18. Fuera de alcance

No implementar:

- Usuarios tenant.
- Login de usuarios tenant.
- Roles.
- Permisos.
- Contactos como cuentas de usuario.
- Recuperación de contraseña.
- EmpresaFiscal.
- CRM.
- Historial de comunicaciones.
- WhatsApp.
- envío de emails.
- auditoría avanzada.
- RLS.
- suscripciones SaaS.
- facturación.
- eliminación física.
- consulta a SUNAT.

---

## 19. Criterios de aceptación

1. Existe la entidad `ContactoOrganizacion`.
2. Existe la tabla `contacto_organizacion`.
3. Tiene relación FK con `organizacion`.
4. Una organización puede tener múltiples contactos.
5. Un contacto pertenece a una única organización.
6. Nombres y apellidos son obligatorios.
7. DNI obligatorio y de 8 dígitos.
8. Email, teléfono, celular y cargo son opcionales.
9. Los campos de texto se normalizan con `Trim`.
10. Los campos opcionales vacíos se almacenan como `null`.
11. Un contacto se crea activo.
12. `fecha_creacion` es automática e inmutable.
13. `organizacion_id` no puede modificarse mediante edición.
14. Existe como máximo un contacto principal activo por organización.
15. La desactivación es lógica.
16. La reactivación funciona.
17. El CRUD requiere JWT de contexto `platform`.
18. Organización inexistente devuelve 404.
19. Contacto inexistente devuelve 404.
20. No se permite manipular un contacto de otra organización.
21. Los errores no exponen detalles internos de PostgreSQL.
22. Los tests unitarios pasan.
23. Los tests de aplicación pasan.
24. Los tests de integración contra PostgreSQL real pasan.
25. El build termina sin errores ni advertencias.
26. No se implementan usuarios tenant, roles, permisos ni funcionalidades fuera de este SPEC.