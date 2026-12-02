# SPEC — Cliente

## 1. Propósito

`Cliente` representa a una persona natural o persona jurídica que pertenece a una
`Organizacion` dentro de la plataforma SaaS.

Cada organización administra su propia cartera de clientes.

Un cliente pertenece exclusivamente a una organización.

La información de clientes está aislada por organización: una organización no
puede consultar ni manipular clientes pertenecientes a otra organización.
Una misma persona natural o jurídica puede estar registrada independientemente como cliente en múltiples organizaciones. No existe identidad global de clientes entre organizaciones.

El modelo se basa en el modelo existente del sistema óptico legacy, pero se
moderniza para soportar explícitamente personas naturales y jurídicas,
tipos de documento y aislamiento multi-tenant.

---

## 2. Entidad

```text
Cliente
├── id
├── organizacion_id
├── tipo_cliente
├── tipo_documento
├── numero_documento
│
├── nombres
├── apellido_paterno
├── apellido_materno
├── fecha_nacimiento
├── ocupacion_id
├── sexo
│
├── razon_social
│
├── direccion
├── telefono
├── celular
├── email
├── activo
└── fecha_creacion

3. Relación con Organización
La relación es:
Organizacion 1 ─── N Cliente

organizacion_id es obligatorio.
Un cliente no puede existir sin una organización.
organizacion_id no puede modificarse después de crear el cliente.
El cliente solo puede ser consultado y manipulado dentro del contexto de su
organización.
4. Tipo de Cliente
Existen dos tipos:
PERSONA_NATURAL
PERSONA_JURIDICA

4.1 Persona natural
Representa a una persona física.
Puede utilizar:
DNI
CARNET_EXTRANJERIA

Los siguientes campos corresponden a la persona natural:
- nombres
- apellido_paterno
- apellido_materno
- fecha_nacimiento
- ocupacion_id
- sexo
4.2 Persona jurídica
Representa a una empresa u organización.
Utiliza:
RUC

El campo propio de la persona jurídica es:
- razon_social
5. Tipo de Documento
Los tipos de documento son:
DNI
CARNET_EXTRANJERIA
RUC

La combinación entre tipo_cliente y tipo_documento debe respetar:
Tipo de cliente	Tipo de documento
PERSONA_NATURAL	DNI
PERSONA_NATURAL	CARNET_EXTRANJERIA
PERSONA_JURIDICA	RUC


No se permite:
PERSONA_NATURAL + RUC
PERSONA_JURIDICA + DNI
PERSONA_JURIDICA + CARNET_EXTRANJERIA

Estas reglas deben validarse en backend aunque el frontend controle
dinámicamente los campos disponibles.
6. Id
- Generado por PostgreSQL.
- No puede ser proporcionado por el cliente al crear.
- No puede modificarse.
7. OrganizacionId
- Obligatorio.
- Debe corresponder a una organización existente.
- No puede modificarse después de crear el cliente.
- El cliente pertenece exclusivamente a una organización.
Si la organización no existe:
404 Not Found

8. NumeroDocumento
numero_documento es obligatorio.
Representa el documento indicado por tipo_documento.
DNI
- Obligatorio cuando tipo_documento = DNI.
- Debe contener exactamente 8 dígitos.
- Solo se aceptan caracteres ASCII del 0 al 9.
- Se aplica Trim antes de validar.
Ejemplo válido:
12345678

Carnet de Extranjería
- Obligatorio cuando tipo_documento = CARNET_EXTRANJERIA.
- Se aplica Trim.
- No se establece una validación específica de formato en esta iteración.
El sistema no debe asumir una máscara o longitud fija.
RUC
- Obligatorio cuando tipo_documento = RUC.
- Debe contener exactamente 11 dígitos.
- Solo se aceptan caracteres ASCII del 0 al 9.
- Se aplica Trim antes de validar.
No se realiza validación externa contra SUNAT en esta iteración.
9. Nombres
Aplica a persona natural.
- Obligatorio para PERSONA_NATURAL.
- No puede estar vacío después de Trim.
- Se almacena sin espacios externos.
- No se modifica la capitalización.
No aplica a persona jurídica.
10. ApellidoPaterno
Aplica a persona natural.
- Obligatorio para PERSONA_NATURAL.
- No puede estar vacío después de Trim.
- Se almacena sin espacios externos.
- No se modifica la capitalización.
No aplica a persona jurídica.
11. ApellidoMaterno
Aplica a persona natural.
- Obligatorio para PERSONA_NATURAL.
- No puede estar vacío después de Trim.
- Se almacena sin espacios externos.
- No se modifica la capitalización.
No aplica a persona jurídica.
12. RazonSocial
Aplica a persona jurídica.
- Obligatorio para PERSONA_JURIDICA.
- No puede estar vacío después de Trim.
- Se almacena sin espacios externos.
- No se modifica la capitalización.
No aplica a persona natural.
13. FechaNacimiento
Aplica a persona natural.
- Opcional.
- Si se proporciona, debe representar una fecha válida.
- No se establece una validación adicional de edad en esta iteración.
No aplica a persona jurídica.
14. OcupacionId
Aplica a persona natural.
- Opcional.
- Debe corresponder a una ocupación existente.
- La ocupación pertenece al catálogo global Ocupacion.
- No se crea una copia de la ocupación por organización.
La relación es:
Ocupacion 1 ─── N Cliente

Una ocupación inactiva no debe estar disponible para asignación a nuevos
clientes.
No se modifica ni elimina la ocupación desde el módulo de clientes.
15. Sexo
Aplica a persona natural.
El valor será opcional.
Los valores permitidos y su representación concreta deberán definirse en la
implementación del dominio antes de crear la persistencia.
No aplica a persona jurídica.
16. Direccion
- Opcional.
- Se aplica Trim.
- Los valores vacíos se almacenan como null.
- No se establece una validación específica de formato.
17. Telefono
- Opcional.
- Se aplica Trim.
- Los valores vacíos se almacenan como null.
- No se establece una validación específica de formato en esta iteración.
18. Celular
- Opcional.
- Se aplica Trim.
- Los valores vacíos se almacenan como null.
- No se establece una validación específica de formato en esta iteración.
19. Email
- Opcional.
- Se aplica Trim.
- Los valores vacíos se almacenan como null.
- Si se proporciona, debe tener un formato de email válido.
- No se establece unicidad global en esta iteración.
- No se modifica la capitalización.
20. Activo
- Se crea como true.
- La desactivación es lógica.
- Un cliente inactivo no debe considerarse disponible para nuevas operaciones
  que requieran un cliente activo.
- No se elimina físicamente mediante las operaciones normales.
La reactivación cambia:
activo = true

21. FechaCreacion
- Se genera automáticamente.
- Se almacena en UTC.
- No puede ser proporcionada por el cliente.
- No puede modificarse.
22. Normalización
Antes de validar y persistir:
numero_documento → Trim
nombres → Trim
apellido_paterno → Trim
apellido_materno → Trim
razon_social → Trim
direccion → Trim
telefono → Trim
celular → Trim
email → Trim

Los campos opcionales vacíos deben almacenarse como null.
No se debe modificar la capitalización de:
- nombres
- apellido_paterno
- apellido_materno
- razon_social
- email
23. Unicidad
El documento debe ser único dentro del contexto de una organización.
La unicidad se define mediante:
organizacion_id
tipo_documento
numero_documento

Ejemplo:
Organización A + DNI + 12345678

no puede repetirse dentro de Organización A.
Pero puede existir:
Organización B + DNI + 12345678

porque cada organización posee su propia cartera de clientes.
La unicidad debe estar protegida:
1. En la lógica de aplicación.
2. En PostgreSQL mediante una restricción o índice único.
24. Operaciones
Crear
Crear un cliente asociado a una organización existente.
Obtener por ID
Obtener un cliente específico dentro de una organización.
Listar
Obtener los clientes pertenecientes a una organización.
Debe permitir filtrar por:
activo=true
activo=false

y permitir obtener todos cuando no se indique el filtro.
Editar
Permite modificar los datos propios del cliente.
No permite modificar:
id
organizacion_id
fecha_creacion

El tipo de cliente y el tipo de documento deben seguir siendo compatibles
después de una edición.
Desactivar
Cambia:
activo = false

Reactivar
Cambia:
activo = true

25. API
El CRUD pertenece al contexto de plataforma/tenant autenticado.
Ruta base:
/api/organizaciones/{organizacionId}/clientes

Crear
POST /api/organizaciones/{organizacionId}/clientes

Listar
GET /api/organizaciones/{organizacionId}/clientes

Parámetro opcional:
activo=true|false

Obtener
GET /api/organizaciones/{organizacionId}/clientes/{id}

Editar
PUT /api/organizaciones/{organizacionId}/clientes/{id}

Desactivar
PATCH /api/organizaciones/{organizacionId}/clientes/{id}/desactivar

Reactivar
PATCH /api/organizaciones/{organizacionId}/clientes/{id}/reactivar

26. Autenticación
Todos los endpoints requieren autenticación válida.
El acceso debe ejecutarse dentro del contexto de la organización del usuario
autenticado.
El backend no debe confiar únicamente en un organizacionId enviado por el
frontend.
La organización efectiva debe derivarse del contexto autenticado y utilizarse
para validar el acceso al cliente.
No se debe permitir que un usuario de una organización consulte o modifique
clientes de otra organización.
27. Aislamiento por Organización
Todas las consultas de clientes deben estar limitadas por organización.
Conceptualmente:
cliente.organizacion_id == organizacion del contexto autenticado

Para operaciones por ID:
WHERE organizacion_id = @organizacionId
  AND id = @id

Si el cliente no pertenece a la organización solicitada:
404 Not Found

No se debe revelar que el cliente existe en otra organización.
28. Persistencia
Tabla:
cliente

Columnas:
id
organizacion_id
tipo_cliente
tipo_documento
numero_documento
nombres
apellido_paterno
apellido_materno
fecha_nacimiento
ocupacion_id
sexo
razon_social
direccion
telefono
celular
email
activo
fecha_creacion

Relaciones:
cliente.organizacion_id → organizacion.id
cliente.ocupacion_id → ocupacion.id

Debe existir índice sobre:
organizacion_id

Debe existir una restricción de integridad referencial con organizacion.
Debe existir una restricción de integridad referencial con ocupacion cuando
ocupacion_id no sea null.
La eliminación física de una organización no debe eliminar automáticamente
sus clientes en esta iteración.
29. DTOs
CrearClienteDto
Debe contener únicamente los datos que el cliente puede proporcionar:
tipo_cliente
tipo_documento
numero_documento
nombres
apellido_paterno
apellido_materno
fecha_nacimiento
ocupacion_id
sexo
razon_social
direccion
telefono
celular
email

organizacionId proviene del contexto/ruta y no debe ser confiado al body.
EditarClienteDto
Mismos campos editables del cliente.
No debe contener:
id
organizacion_id
activo
fecha_creacion

ClienteDto
Debe devolver:
id
organizacion_id
tipo_cliente
tipo_documento
numero_documento
nombres
apellido_paterno
apellido_materno
fecha_nacimiento
ocupacion_id
sexo
razon_social
direccion
telefono
celular
email
activo
fecha_creacion

30. Errores
Organización inexistente
404 Not Found

Cliente inexistente
404 Not Found

Cliente perteneciente a otra organización
404 Not Found

No se debe revelar que el cliente existe en otra organización.
Datos inválidos
400 Bad Request

Documento duplicado dentro de la organización
409 Conflict

Sin autenticación
401 Unauthorized

Los errores no deben exponer excepciones internas ni detalles de PostgreSQL.
31. Arquitectura
Domain
Contendrá:
Cliente
TipoCliente
TipoDocumento

y las reglas de dominio correspondientes.
No debe depender de:
- ASP.NET Core
- EF Core
- PostgreSQL
- HTTP
- JWT
Application
Contendrá:
IClienteRepository
ClienteService
DTOs
validaciones
casos de uso

Infrastructure
Contendrá:
ClienteConfiguration
ClienteRepository
relaciones EF Core
índices
migración

API
Contendrá:
ClientesController

El controller debe permanecer delgado y reutilizar el middleware de errores y
la autenticación existente.
32. Tests
Domain
Probar:
- creación válida de persona natural.
- creación válida de persona jurídica.
- tipo de cliente obligatorio.
- tipo de documento obligatorio.
- combinación natural + DNI.
- combinación natural + Carnet de Extranjería.
- combinación jurídica + RUC.
- rechazo natural + RUC.
- rechazo jurídica + DNI.
- rechazo jurídica + Carnet de Extranjería.
- DNI válido.
- DNI inválido.
- RUC válido.
- RUC inválido.
- Carnet de Extranjería sin validación rígida.
- nombres obligatorios para persona natural.
- apellido_paterno obligatorio para persona natural.
- apellido_materno obligatorio para persona natural.
- razon_social obligatoria para persona jurídica.
- campos específicos según tipo de cliente.
- normalización.
- campos opcionales.
- cliente activo por defecto.
- fecha de creación.
- desactivación.
- reactivación.
Application
Probar:
- creación de persona natural.
- creación de persona jurídica.
- organización inexistente.
- ocupación inexistente.
- obtención.
- cliente inexistente.
- aislamiento por organización.
- listado.
- filtro activo/inactivo.
- edición.
- cambio inválido de tipo de documento.
- desactivación.
- reactivación.
- documento duplicado dentro de organización.
- mismo documento permitido en organizaciones diferentes.
Integration
Utilizar PostgreSQL real.
Probar:
- creación persistida.
- persona natural.
- persona jurídica.
- FK de organización.
- FK de ocupación.
- listado.
- filtro.
- edición.
- desactivación.
- reactivación.
- unicidad por organización.
- mismo documento en organizaciones diferentes.
- organización inexistente.
- cliente inexistente.
- cliente de otra organización.
- DNI inválido.
- RUC inválido.
- combinación de tipo inválida.
- sin JWT → 401.
- JWT inválido/expirado → 401.
No utilizar EF Core InMemory para integración.
33. Fuera de alcance
No implementar en esta iteración:
- Usuarios tenant.
- Roles.
- Permisos.
- CRM.
- Historial de comunicaciones.
- WhatsApp.
- envío de emails.
- validación externa contra SUNAT.
- facturación electrónica.
- comprobantes.
- historial de compras.
- órdenes.
- recetas ópticas.
- historia clínica.
- mediciones optométricas.
- seguros.
- auditoría avanzada.
- RLS.
- suscripciones SaaS.
- eliminación física.
- n_orden del sistema legacy.
34. Criterios de aceptación
1. Existe la entidad Cliente.
2. Existe la tabla cliente.
3. Un cliente pertenece obligatoriamente a una organización.
4. Una organización puede tener múltiples clientes.
5. Existe PERSONA_NATURAL.
6. Existe PERSONA_JURIDICA.
7. Persona natural permite DNI o Carnet de Extranjería.
8. Persona jurídica utiliza RUC.
9. DNI requiere exactamente 8 dígitos ASCII.
10. RUC requiere exactamente 11 dígitos ASCII.
11. Carnet de Extranjería no tiene validación rígida de formato.
12. Nombres, apellido_paterno y apellido_materno son obligatorios para persona natural.
13. Razon_social es obligatoria para persona jurídica.
14. Los campos específicos de cada tipo se validan en backend.
15. Ocupacion es un catálogo global.
16. ocupacion_id es opcional.
17. Existe unicidad de documento por organización.
18. El mismo documento puede existir en organizaciones diferentes.
19. Los campos de texto se normalizan con Trim.
20. Los opcionales vacíos se almacenan como null.
21. El cliente se crea activo.
22. fecha_creacion es automática e inmutable.
23. organizacion_id es inmutable.
24. La desactivación es lógica.
25. La reactivación funciona.
26. Las operaciones están aisladas por organización.
27. Un cliente de otra organización no puede ser manipulado.
28. Organización inexistente devuelve 404.
29. Cliente inexistente devuelve 404.
30. Documento duplicado dentro de una organización devuelve 409.
31. Datos inválidos devuelven 400.
32. Los endpoints requieren autenticación.
33. Los errores no exponen detalles internos de PostgreSQL.
34. Los tests de dominio pasan.
35. Los tests de aplicación pasan.
36. Los tests de integración contra PostgreSQL real pasan.
37. El build termina sin errores ni advertencias.
38. No se implementan funcionalidades fuera de este SPEC.