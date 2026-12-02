SPEC — Tienda
1. Propósito
Tienda representa un establecimiento o local comercial perteneciente a una Organizacion.
Una organización puede administrar múltiples tiendas.
Organizacion 1 ─── N Tienda

Una tienda pertenece exclusivamente a una organización.
La tienda constituye una unidad operativa dentro de la organización y posteriormente podrá ser utilizada como contexto para operaciones como inventario, ventas, caja, usuarios y comprobantes.
2. Entidad
Tienda
├── id
├── organizacion_id
├── nombre
├── direccion
├── telefono
├── celular
├── activo
└── fecha_creacion

3. Relación con Organización
Organizacion
    │
    ├── Tienda
    ├── Tienda
    └── Tienda

organizacion_id:
- Es obligatorio.
- Debe corresponder a una organización existente.
- No puede modificarse después de crear la tienda.
- Una tienda pertenece a una única organización.
La misma organización puede tener múltiples tiendas.
Una tienda de una organización no puede ser consultada ni manipulada desde el contexto de otra organización.
4. Id
- Generado por PostgreSQL.
- No puede ser proporcionado por el cliente.
- No puede modificarse.
5. Nombre
- Obligatorio.
- No puede estar vacío después de Trim.
- Se almacena sin espacios externos.
- Se conserva la capitalización proporcionada por el usuario.
El nombre identifica comercialmente la tienda dentro de la organización.
Unicidad
El nombre debe ser único dentro de la organización.
Ejemplo:
Organización A
├── Piura Centro
└── Piura Open Plaza

No debe existir otra tienda:
Organización A
└── Piura Centro

Pero otra organización sí puede tener:
Organización B
└── Piura Centro

Por tanto, la unicidad será:
organizacion_id + nombre

La comparación debe ser case-insensitive después de Trim.
Por ejemplo:
"Piura Centro"
" piura centro "
"PIURA CENTRO"

deben considerarse el mismo nombre dentro de una organización.
Esta regla debe estar protegida tanto en Application como en PostgreSQL.
6. Dirección
- Obligatoria.
- No puede estar vacía después de Trim.
- Se almacena sin espacios externos.
- No se establece una validación específica de formato.
La dirección corresponde a la ubicación física de la tienda.
7. Teléfono
- Opcional.
- Se aplica Trim.
- Los valores vacíos se almacenan como null.
- No se establece una validación específica de formato en esta iteración.
8. Celular
- Opcional.
- Se aplica Trim.
- Los valores vacíos se almacenan como null.
- No se establece una validación específica de formato en esta iteración.
9. Activo
- Se crea como true.
- La desactivación es lógica.
- Una tienda inactiva no debe considerarse disponible para nuevas operaciones.
- No se elimina físicamente mediante las operaciones normales.
La reactivación cambia:
activo = true

10. FechaCreacion
- Se genera automáticamente.
- Se almacena en UTC.
- No puede ser proporcionada por el cliente.
- No puede modificarse.
11. Normalización
Antes de validar y persistir:
nombre     → Trim
direccion  → Trim
telefono   → Trim
celular    → Trim

Los campos opcionales vacíos deben almacenarse como null.
No se debe modificar la capitalización de nombre ni direccion.
12. Unicidad
La tienda debe ser única dentro de su organización por nombre.
La unicidad se define mediante:
organizacion_id
nombre

La comparación del nombre debe ser case-insensitive.
Ejemplo:
Organización A + "Tienda Piura"

impide registrar:
Organización A + "tienda piura"

pero sí permite:
Organización B + "Tienda Piura"

No debe existir una restricción global sobre nombre.
13. Operaciones
Crear
Crear una tienda asociada a una organización existente.
Obtener por ID
Obtener una tienda específica dentro del contexto de su organización.
Listar
Obtener las tiendas pertenecientes a una organización.
Debe permitir filtrar por:
activo=true
activo=false

Si no se especifica filtro, se pueden obtener todas.
Editar
Permite modificar:
nombre
direccion
telefono
celular

No permite modificar:
id
organizacion_id
activo
fecha_creacion

Desactivar
Cambia:
activo = false

Reactivar
Cambia:
activo = true

14. API
La tienda pertenece al contexto de una organización.
Ruta base:
/api/organizaciones/{organizacionId}/tiendas

Crear
POST /api/organizaciones/{organizacionId}/tiendas

Listar
GET /api/organizaciones/{organizacionId}/tiendas

Parámetro opcional:
activo=true|false

Obtener
GET /api/organizaciones/{organizacionId}/tiendas/{id}

Editar
PUT /api/organizaciones/{organizacionId}/tiendas/{id}

Desactivar
PATCH /api/organizaciones/{organizacionId}/tiendas/{id}/desactivar

Reactivar
PATCH /api/organizaciones/{organizacionId}/tiendas/{id}/reactivar

15. Autenticación
Todos los endpoints requieren autenticación válida.
En la implementación actual se reutiliza el JWT de plataforma existente, debido a que la autenticación de usuarios tenant todavía está fuera de alcance.
Cuando se implemente la autenticación tenant, el contexto de organización deberá derivarse del usuario autenticado.
No se debe confiar permanentemente en un organizacionId proporcionado por el frontend.
16. Aislamiento por Organización
Todas las operaciones deben limitarse al contexto de la organización.
Para obtener una tienda por ID, conceptualmente:
WHERE organizacion_id = @organizacionId
  AND id = @id

Si la tienda existe pero pertenece a otra organización:
404 Not Found

No se debe revelar que la tienda existe en otra organización.
17. Persistencia
Tabla:
tienda

Columnas:
id
organizacion_id
nombre
direccion
telefono
celular
activo
fecha_creacion

Relación:
tienda.organizacion_id → organizacion.id

Debe existir:
- FK hacia organizacion.
- Índice sobre organizacion_id.
- Restricción de unicidad por organizacion_id + nombre.
La eliminación física de una organización no debe eliminar automáticamente sus tiendas en esta iteración.
18. DTOs
CrearTiendaDto
nombre
direccion
telefono
celular

organizacionId proviene de la ruta/contexto y no debe confiarse al body.
EditarTiendaDto
nombre
direccion
telefono
celular

No debe contener:
id
organizacion_id
activo
fecha_creacion

TiendaDto
id
organizacion_id
nombre
direccion
telefono
celular
activo
fecha_creacion

19. Errores
Organización inexistente
404 Not Found

Tienda inexistente
404 Not Found

Tienda perteneciente a otra organización
404 Not Found

No se debe revelar que existe en otra organización.
Nombre duplicado dentro de la organización
409 Conflict

Datos inválidos
400 Bad Request

Sin autenticación
401 Unauthorized

Los errores no deben exponer excepciones internas ni detalles de PostgreSQL.
20. Arquitectura
Domain
Tienda

Debe contener las reglas de dominio.
No debe depender de:
- ASP.NET Core
- EF Core
- PostgreSQL
- HTTP
- JWT
Application
ITiendaRepository
TiendaService
DTOs
validaciones
casos de uso

Infrastructure
TiendaConfiguration
TiendaRepository
relación con Organizacion
índices
migración

API
TiendasController

El controller debe permanecer delgado y reutilizar:
- autenticación existente
- middleware de errores existente
21. Tests
Domain
Probar:
- creación válida.
- nombre obligatorio.
- dirección obligatoria.
- normalización.
- campos opcionales.
- activo por defecto.
- fecha de creación.
- edición.
- desactivación.
- reactivación.
- id inmutable.
- organizacion_id inmutable.
- fecha_creacion inmutable.
Application
Probar:
- creación.
- organización inexistente.
- obtener.
- tienda inexistente.
- listado.
- filtro activo/inactivo.
- edición.
- desactivación.
- reactivación.
- aislamiento por organización.
- nombre duplicado dentro de organización.
- mismo nombre permitido en otra organización.
Integration
Utilizar PostgreSQL real.
Probar:
- creación persistida.
- FK de organización.
- listado.
- filtro.
- edición.
- desactivación.
- reactivación.
- unicidad por organización.
- mismo nombre en organizaciones diferentes.
- organización inexistente.
- tienda inexistente.
- tienda de otra organización.
- sin JWT → 401.
- JWT inválido/expirado → 401.
No utilizar EF Core InMemory para integración.
22. Fuera de alcance
No implementar en esta iteración:
- Usuarios tenant.
- Roles.
- Permisos.
- Asignación de usuarios a tiendas.
- Inventario.
- Productos.
- Ventas.
- Caja.
- Comprobantes.
- Series.
- Correlativos.
- Configuración SUNAT.
- EmpresaFiscal.
- Horarios de atención.
- Geolocalización.
- Coordenadas GPS.
- Sucursales jerárquicas.
- CRM.
- RLS.
- Auditoría avanzada.
- Eliminación física.
23. Criterios de aceptación
1. Existe la entidad Tienda.
2. Existe la tabla tienda.
3. Una tienda pertenece obligatoriamente a una organización.
4. Una organización puede tener múltiples tiendas.
5. Nombre y dirección son obligatorios.
6. Teléfono y celular son opcionales.
7. Los campos de texto se normalizan con Trim.
8. Los opcionales vacíos se almacenan como null.
9. Una tienda se crea activa.
10. fecha_creacion es automática e inmutable.
11. organizacion_id es inmutable.
12. El nombre es único dentro de una organización.
13. La unicidad del nombre es case-insensitive.
14. El mismo nombre puede existir en organizaciones diferentes.
15. La unicidad está protegida en Application y PostgreSQL.
16. La desactivación es lógica.
17. La reactivación funciona.
18. Las operaciones están aisladas por organización.
19. Una tienda de otra organización no puede ser manipulada.
20. Organización inexistente devuelve 404.
21. Tienda inexistente devuelve 404.
22. Nombre duplicado devuelve 409.
23. Datos inválidos devuelven 400.
24. Sin autenticación devuelve 401.
25. Los errores no exponen detalles internos de PostgreSQL.
26. Los tests de dominio pasan.
27. Los tests de aplicación pasan.
28. Los tests de integración contra PostgreSQL real pasan.
29. El build termina sin errores ni advertencias.
30. No se implementan funcionalidades fuera de este SPEC.