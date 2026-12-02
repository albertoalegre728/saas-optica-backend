# SPEC — Organización

## 1. Propósito

`Organizacion` representa a un cliente empresarial de la plataforma SaaS Optica.

Una organización constituye un tenant de la plataforma y representa la entidad empresarial a la que se presta el servicio.

La organización es la frontera principal de aislamiento lógico de los datos pertenecientes a cada cliente del SaaS.

Una organización puede tener posteriormente usuarios, tiendas, clientes, productos, ventas y demás información operativa asociada.

---

## 2. Entidad

La entidad `Organizacion` contiene:

- id
- ruc
- razon_social
- direccion
- telefono
- celular
- activo
- fecha_creacion

Modelo conceptual:

Organizacion
├── id
├── ruc
├── razon_social
├── direccion
├── telefono
├── celular
├── activo
└── fecha_creacion

---

## 3. Reglas de dominio

### 3.1 Id

- Es obligatorio.
- Es generado por la base de datos.
- El cliente no proporciona el valor al crear una organización.
- No puede modificarse.

### 3.2 RUC

- Es obligatorio.
- Debe contener exactamente 11 dígitos numéricos.
- No debe contener espacios, guiones ni otros caracteres.
- Se debe normalizar eliminando espacios externos antes de validar.
- Debe ser único globalmente.
- No se debe permitir que dos organizaciones tengan el mismo RUC.
- En esta iteración no se realizará consulta a SUNAT.
- En esta iteración no se implementará validación externa del RUC ni consulta de estado del contribuyente.

### 3.3 Razón social

- Es obligatoria.
- No puede estar vacía después de aplicar `Trim`.
- Se almacenará sin espacios externos.
- No se establece unicidad global para la razón social.
- Dos organizaciones pueden tener razones sociales iguales si poseen RUC diferentes.

### 3.4 Dirección

- Es obligatoria.
- No puede estar vacía después de aplicar `Trim`.
- Se almacenará sin espacios externos.

### 3.5 Teléfono

- Es opcional.
- Si se proporciona, no debe contener espacios externos.
- En esta iteración no se establece una validación específica del formato telefónico internacional.

### 3.6 Celular

- Es opcional.
- Si se proporciona, no debe contener espacios externos.
- En esta iteración no se establece una validación específica del formato telefónico internacional.

### 3.7 Activo

- Es obligatorio.
- Una organización se crea activa.
- Una organización inactiva no debe considerarse disponible para operaciones normales del sistema.
- La desactivación es lógica.
- No se elimina físicamente una organización mediante las operaciones normales del sistema.
- Una organización existente puede ser reactivada.

### 3.8 Fecha de creación

- Se genera automáticamente al crear la organización.
- Debe almacenarse en UTC.
- No puede ser proporcionada ni modificada por el cliente.
- Es inmutable.

---

## 4. Normalización

Antes de validar y persistir:

- `ruc`: aplicar `Trim`.
- `razon_social`: aplicar `Trim`.
- `direccion`: aplicar `Trim`.
- `telefono`: aplicar `Trim` si se proporciona.
- `celular`: aplicar `Trim` si se proporciona.

No se debe alterar la capitalización de la razón social.

Ejemplo:

`"  ÓPTICA CENTRAL S.A.C.  "`

se almacena como:

`"ÓPTICA CENTRAL S.A.C."`

---

## 5. Unicidad

La unicidad del RUC debe estar protegida en dos niveles:

1. Regla de dominio/aplicación.
2. Restricción única en PostgreSQL.

La restricción de base de datos es necesaria para evitar condiciones de carrera entre solicitudes concurrentes.

Si dos solicitudes intentan registrar simultáneamente el mismo RUC, solamente una debe poder persistirse.

El conflicto de unicidad debe convertirse en un error de aplicación apropiado y no exponer detalles internos de PostgreSQL.

---

## 6. Operaciones

La aplicación debe soportar:

### Crear

Crear una organización con:

- ruc
- razon_social
- direccion
- telefono opcional
- celular opcional

Al crear:

- `activo = true`
- `fecha_creacion` se genera automáticamente.

### Obtener por id

Permite obtener una organización existente por su identificador.

### Listar

Permite listar organizaciones.

Debe poder filtrarse por estado:

- activas
- inactivas
- todas

### Editar

Permite modificar:

- ruc
- razon_social
- direccion
- telefono
- celular

No permite modificar:

- id
- activo
- fecha_creacion

El cambio de RUC debe volver a validar la unicidad.

### Desactivar

Cambia:

`activo = false`

No elimina físicamente el registro.

### Reactivar

Cambia:

`activo = true`

---

## 7. API

El CRUD de organizaciones pertenece al contexto de plataforma.

Ruta base:

`/api/platform/organizaciones`

Endpoints previstos:

### Crear

`POST /api/platform/organizaciones`

### Listar

`GET /api/platform/organizaciones`

Parámetro opcional:

`activo=true|false`

### Obtener

`GET /api/platform/organizaciones/{id}`

### Editar

`PUT /api/platform/organizaciones/{id}`

### Desactivar

`PATCH /api/platform/organizaciones/{id}/desactivar`

### Reactivar

`PATCH /api/platform/organizaciones/{id}/reactivar`

---

## 8. Autenticación

Los endpoints de organización pertenecen al contexto `platform`.

Por tanto:

- Requieren un JWT válido.
- El JWT debe corresponder al contexto `platform`.
- Una solicitud sin token debe recibir `401 Unauthorized`.
- Un token inválido o expirado debe recibir `401 Unauthorized`.

La implementación debe reutilizar el mecanismo de autenticación definido en:

`docs/specs/platform-authentication.md`

---

## 9. Autorización

Este SPEC no define todavía roles ni permisos de plataforma.

Por lo tanto:

- No implementar `SuperAdmin`.
- No implementar roles.
- No implementar permisos.
- No implementar políticas de autorización granulares.
- No crear un sistema de autorización nuevo dentro de este SPEC.

La autorización granular de los `PlatformUser` será definida en un SPEC independiente de autorización de plataforma.

Mientras tanto, el requisito mínimo del CRUD es pertenecer al contexto autenticado `platform`.

---

## 10. Separación Platform / Tenant

`Organizacion` pertenece al control plane de la plataforma.

Conceptualmente:

OPTICA PLATFORM
│
├── PlatformUser
│
└── Organizacion
    │
    ├── Tiendas
    ├── Usuarios
    ├── Clientes
    ├── Productos
    └── demás datos del tenant

`PlatformUser` y `Usuario` no son la misma entidad.

`PlatformUser` representa una identidad del proveedor de la plataforma.

`Usuario` representará posteriormente una identidad perteneciente a una organización.

---

## 11. Multi-tenancy

`Organizacion` representa el tenant.

Los datos operativos que pertenezcan a una organización deberán asociarse posteriormente mediante `organizacion_id`.

Ejemplo conceptual:

organizacion
    │
    ├── tienda.organizacion_id
    ├── usuario.organizacion_id
    ├── cliente.organizacion_id
    ├── producto.organizacion_id
    └── venta.organizacion_id

La aplicación deberá garantizar el aislamiento entre organizaciones.

No se debe confiar en un `organizacion_id` enviado por el frontend como mecanismo de autorización.

Las reglas concretas de contexto tenant y autorización de usuarios pertenecen a futuros SPEC.

---

## 12. Persistencia

La tabla PostgreSQL correspondiente será:

`organizacion`

Convención:

- nombres en `snake_case`
- columnas en `snake_case`

Columnas:

- `id`
- `ruc`
- `razon_social`
- `direccion`
- `telefono`
- `celular`
- `activo`
- `fecha_creacion`

El RUC debe tener una restricción `UNIQUE`.

EF Core será responsable de mapear la entidad y generar la migración.

---

## 13. Arquitectura

### Domain

Debe contener:

- entidad `Organizacion`
- reglas de dominio propias de la organización
- excepciones de dominio necesarias

No debe depender de:

- ASP.NET Core
- EF Core
- PostgreSQL
- Dapper
- HTTP
- JWT

### Application

Debe contener:

- casos de uso/servicio de organización
- DTOs
- interfaz del repositorio
- validaciones de aplicación
- manejo de conflictos y no encontrados

### Infrastructure

Debe contener:

- configuración EF Core
- repositorio
- migración PostgreSQL
- restricciones de persistencia

### API

Debe contener:

- controller de organizaciones
- rutas `/api/platform/organizaciones`
- autenticación mediante JWT existente
- manejo de errores mediante el middleware existente

El controller debe mantenerse delgado.

---

## 14. DTOs

Los DTOs de entrada y salida no deben exponer detalles de persistencia innecesarios.

### CrearOrganizacionDto

Debe contener:

- ruc
- razon_social
- direccion
- telefono
- celular

### EditarOrganizacionDto

Debe contener:

- ruc
- razon_social
- direccion
- telefono
- celular

### OrganizacionDto

Debe contener:

- id
- ruc
- razon_social
- direccion
- telefono
- celular
- activo
- fecha_creacion

`id`, `activo` y `fecha_creacion` no deben ser modificables mediante DTOs de entrada.

---

## 15. Errores

### Organización no encontrada

Debe producir:

`404 Not Found`

### RUC duplicado

Debe producir:

`409 Conflict`

### Datos inválidos

Debe producir:

`400 Bad Request`

### Sin autenticación

Debe producir:

`401 Unauthorized`

Los errores no deben exponer excepciones internas ni detalles de PostgreSQL.

---

## 16. Seguridad

- Nunca almacenar secretos relacionados con autenticación dentro de `Organizacion`.
- No almacenar passwords.
- No almacenar JWT.
- No confiar en identificadores enviados por el cliente para establecer el contexto de plataforma.
- Las credenciales de PostgreSQL permanecen fuera del código fuente.
- No registrar información sensible innecesaria.

---

## 17. Tests

### Domain

Debe probarse como mínimo:

- RUC válido.
- RUC vacío.
- RUC con longitud incorrecta.
- RUC con caracteres no numéricos.
- razón social vacía.
- dirección vacía.
- creación activa.
- fecha de creación.
- normalización mediante `Trim`.

### Application

Debe probarse como mínimo:

- creación correcta.
- RUC duplicado.
- obtener por id.
- organización inexistente.
- listado.
- filtrado por activo.
- edición.
- desactivación.
- reactivación.
- conflicto de concurrencia/unicidad manejado como conflicto.

### Integration

Debe probarse con PostgreSQL real:

- migración y creación de tabla.
- restricción única del RUC.
- POST de organización autenticado.
- GET de organización autenticado.
- PUT autenticado.
- desactivación/reactivación.
- acceso sin JWT → 401.
- token inválido → 401.
- persistencia real en PostgreSQL.

No utilizar EF Core InMemory para las pruebas de integración.

---

## 18. Fuera de alcance

Este SPEC no implementa:

- creación de usuarios tenant.
- login de usuarios tenant.
- roles.
- permisos.
- autorización granular.
- tiendas.
- empresa fiscal separada.
- clientes de la óptica.
- productos.
- inventario.
- ventas.
- caja.
- facturación electrónica.
- suscripciones SaaS.
- planes.
- pagos de suscripción.
- onboarding público.
- consulta a SUNAT.
- validación externa del RUC.
- auditoría avanzada.
- eliminación física.
- PostgreSQL RLS.

---

## 19. Criterios de aceptación

1. Existe la entidad `Organizacion`.
2. PostgreSQL contiene la tabla `organizacion`.
3. El RUC es obligatorio.
4. El RUC acepta únicamente 11 dígitos numéricos.
5. El RUC es único en PostgreSQL.
6. Razón social y dirección son obligatorias.
7. Teléfono y celular son opcionales.
8. Una organización se crea activa.
9. `fecha_creacion` se genera automáticamente en UTC.
10. `id` es generado por PostgreSQL.
11. No se permite modificar `id`.
12. No se permite modificar `fecha_creacion`.
13. La desactivación es lógica.
14. La reactivación funciona.
15. El CRUD pertenece al contexto `/api/platform`.
16. El CRUD requiere JWT válido.
17. Una solicitud sin JWT devuelve 401.
18. Un JWT inválido o expirado devuelve 401.
19. Un RUC duplicado devuelve 409.
20. La API no expone detalles internos de PostgreSQL.
21. Los DTOs no permiten modificar campos controlados por el servidor.
22. Los tests unitarios pasan.
23. Los tests de integración contra PostgreSQL real pasan.
24. El build termina sin errores ni advertencias.
25. No se implementan roles/permisos ni funcionalidades fuera de este SPEC.