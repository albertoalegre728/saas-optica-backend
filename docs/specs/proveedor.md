SPEC — Proveedor
1. Propósito
`Proveedor` representa una empresa que suministra bienes o servicios a las ópticas, por ejemplo, laboratorios de lunas, distribuidores de monturas y proveedores de accesorios.
La entidad `Proveedor` es global e independiente de las organizaciones.
Una misma empresa proveedora debe registrarse una sola vez en la plataforma, aunque trabaje con múltiples organizaciones.
La relación entre proveedores y organizaciones se representa mediante `OrganizacionProveedor`. Esta relación determina qué proveedores puede utilizar cada organización.
A diferencia de `Cliente`, la identidad de un proveedor sí es compartida globalmente: no se crearán copias independientes del mismo proveedor para cada organización.
---
2. Entidades
```text
Proveedor
├── id
├── razon_social
├── ruc
├── nombre_comercial
├── direccion
├── telefono
├── celular
├── email
├── activo
└── fecha_creacion

OrganizacionProveedor
├── organizacion_id
├── proveedor_id
├── activo
└── fecha_asociacion
```
Los atributos opcionales y los campos de auditoría deberán seguir las convenciones existentes del proyecto.
---
3. Relación con Organización
La relación es muchos a muchos:
```text
Organizacion N ─── N Proveedor
```
La relación se implementa mediante `organizacion_proveedor`.
Un proveedor puede estar asociado a múltiples organizaciones.
Una organización puede utilizar múltiples proveedores.
`Proveedor` no debe contener `organizacion_id` ni `es_global`, porque su identidad no pertenece a una organización particular.
`OrganizacionProveedor` debe tener una restricción única o clave primaria compuesta por:
`organizacion_id`
`proveedor_id`
Una organización solo puede tener una asociación con un mismo proveedor.
---
4. RUC
El RUC identifica fiscalmente al proveedor dentro del modelo inicial.
Es obligatorio para esta primera versión, orientada a proveedores identificados con RUC peruano.
Debe contener exactamente 11 dígitos ASCII (`0`–`9`).
Se aplica `Trim` antes de validar.
No se realiza una consulta externa a SUNAT en esta iteración.
El RUC debe ser único globalmente en `proveedor`.
La unicidad debe protegerse tanto en la aplicación como en PostgreSQL mediante una restricción o índice único.
No se permite registrar dos proveedores con el mismo RUC.
---
5. Razón Social
`razon_social` es obligatoria.
No puede estar vacía después de aplicar `Trim`.
Se almacena sin espacios externos.
No se modifica la capitalización automáticamente.
La razón social pertenece a la identidad global del proveedor y no debe duplicarse en `organizacion_proveedor`.
---
6. Nombre Comercial
`nombre_comercial` es opcional.
Se aplica `Trim`.
Si se proporciona como cadena vacía, se almacena como `null`.
No se modifica la capitalización.
Permite registrar el nombre comercial cuando sea distinto de la razón social.
---
7. Dirección
`direccion` es opcional.
Se aplica `Trim`.
Los valores vacíos se almacenan como `null`.
No se establece una validación específica de formato en esta iteración.
---
8. Teléfono
`telefono` es opcional.
Se aplica `Trim`.
Los valores vacíos se almacenan como `null`.
No se establece una validación específica de formato en esta iteración.
---
9. Celular
`celular` es opcional.
Se aplica `Trim`.
Los valores vacíos se almacenan como `null`.
No se establece una validación específica de formato en esta iteración.
---
10. Email
`email` es opcional.
Se aplica `Trim`.
Los valores vacíos se almacenan como `null`.
Si se proporciona, debe tener un formato de email válido.
No se establece unicidad para este campo.
No se modifica la capitalización.
---
11. Activo
`activo` indica si el proveedor está habilitado globalmente en el catálogo maestro.
Se crea como `true`.
La desactivación es lógica.
Un proveedor inactivo no debe estar disponible para nuevas asociaciones ni para nuevas operaciones que requieran un proveedor activo.
No se elimina físicamente mediante las operaciones normales.
La reactivación cambia:
```text
activo = true
```
El estado global del proveedor es distinto del estado de su relación con una organización. Un proveedor puede estar activo globalmente y desactivado para una organización específica.
---
12. Fecha de Creación
`fecha_creacion`:
Se genera automáticamente.
Se almacena en UTC.
No puede ser proporcionada por el cliente.
No puede modificarse.
Si el proyecto utiliza campos de auditoría comunes, deben respetarse sus nombres y convenciones.
---
13. Normalización
Antes de validar y persistir, aplicar `Trim` a:
`ruc`
`razon_social`
`nombre_comercial`
`direccion`
`telefono`
`celular`
`email`
Los campos opcionales vacíos deben almacenarse como `null`.
No se debe modificar automáticamente la capitalización de `razon_social`, `nombre_comercial` ni `email`.
El RUC se almacena en una representación normalizada de 11 dígitos.
---
14. Unicidad del Proveedor
La unicidad se define globalmente mediante `ruc`.
Ejemplo:
```text
RUC 20123456789 → Proveedor A
```
No puede existir otro registro de `Proveedor` con el mismo RUC, independientemente de la organización que intente registrarlo.
La unicidad debe estar protegida:
En la lógica de aplicación.
En PostgreSQL mediante una restricción o índice único.
La validación previa en la aplicación no reemplaza la restricción de base de datos, ya que pueden ocurrir solicitudes concurrentes.
---
15. Asociación de Proveedor con Organización
`OrganizacionProveedor` representa la asociación entre una organización y un proveedor existente.
Campos:
`organizacion_id`: obligatorio; FK a `organizacion.id`.
`proveedor_id`: obligatorio; FK a `proveedor.id`.
`activo`: indica si la organización tiene habilitado al proveedor.
`fecha_asociacion`: se genera automáticamente al crear la relación.
La clave primaria o restricción única será:
```text
(organizacion_id, proveedor_id)
```
La asociación no duplica la razón social, el RUC ni los datos generales del proveedor.
Los atributos propios de la relación deben almacenarse aquí, no en `Proveedor`. No añadir condiciones de pago, crédito u otros campos comerciales hasta que exista un requerimiento concreto.
---
16. Flujo de Registro o Asociación
Cuando una organización registra un proveedor, el sistema debe:
Validar y normalizar los datos recibidos.
Validar el formato del RUC.
Buscar un proveedor por el RUC normalizado.
Si no existe, crear el registro global de `Proveedor`.
Si ya existe, reutilizar el proveedor encontrado sin duplicarlo.
Comprobar si existe la asociación entre la organización actual y el proveedor.
Si la asociación no existe, crear `OrganizacionProveedor`.
Si la asociación ya existe, no crear otra.
Ejecutar la creación del proveedor y de la asociación en una única transacción cuando ambas operaciones formen parte del mismo registro inicial.
Si falla la asociación durante el registro de un proveedor nuevo, la transacción debe revertir también la creación del proveedor.
Si dos solicitudes concurrentes intentan registrar el mismo RUC, PostgreSQL debe impedir la duplicación. La aplicación debe manejar el conflicto y recuperar el proveedor existente para completar la asociación cuando corresponda.
---
17. OrganizaciónId
`organizacion_id` en `OrganizacionProveedor`:
Es obligatorio.
Debe corresponder a una organización existente.
No se obtiene de forma confiable únicamente desde el body enviado por el frontend.
Debe validarse contra el contexto de organización autenticado.
No se modifica después de crear la asociación.
Si la organización no existe o el usuario no tiene acceso a ella, la operación debe rechazarse de acuerdo con las convenciones de autorización y errores del proyecto.
---
18. ProveedorId
`proveedor_id` en `OrganizacionProveedor`:
Es obligatorio.
Debe corresponder a un proveedor existente.
No puede referenciar un proveedor inexistente.
No debe duplicarse dentro de la misma organización.
La relación debe estar protegida por una restricción de integridad referencial.
---
19. Aislamiento por Organización
Las operaciones de listado y consulta utilizadas por una organización deben limitarse a los proveedores asociados a ella.
Conceptualmente:
```text
organizacion_proveedor.organizacion_id
    == organización del contexto autenticado
```
Una organización no puede consultar ni modificar la asociación perteneciente a otra organización.
La existencia global de un proveedor no autoriza por sí sola a una organización a utilizarlo; debe existir la asociación correspondiente.
No se debe revelar información sobre las asociaciones de otras organizaciones.
---
20. Edición de Datos Globales
Los datos de `Proveedor` son compartidos por todas las organizaciones asociadas.
Por tanto:
Una organización no debe modificar unilateralmente la razón social, el RUC ni otros datos maestros compartidos sin autorización global.
Las operaciones de administración global pueden actualizar la identidad del proveedor.
La edición de datos propios de `OrganizacionProveedor` debe afectar únicamente a esa relación.
La implementación debe reutilizar el mecanismo de autorización existente. Si aún no existe un permiso global apropiado, debe señalarse antes de habilitar endpoints de edición global; no debe suponerse que cualquier usuario autenticado tiene ese permiso.
---
21. Operaciones
Crear o asociar
Registra un proveedor nuevo si el RUC no existe y lo asocia a la organización actual. Si el RUC ya existe, reutiliza el proveedor y crea solamente la asociación que falte.
Obtener por ID
Permite consultar el proveedor si está asociado a la organización actual y el usuario tiene autorización.
Listar
Obtiene los proveedores asociados a la organización actual.
Debe permitir filtrar por:
`activo=true`
`activo=false`
Cuando no se indique el filtro, el comportamiento debe seguir las convenciones del proyecto y definirse de forma consistente.
Editar datos maestros
Solo mediante autorización global. No debe permitir que una organización ordinaria modifique datos compartidos.
Desactivar asociación
Cambia:
```text
organizacion_proveedor.activo = false
```
No desactiva globalmente al proveedor ni afecta a las asociaciones de otras organizaciones.
Reactivar asociación
Cambia:
```text
organizacion_proveedor.activo = true
```
Solo se permite si el proveedor está activo globalmente y el usuario tiene autorización.
Desactivar proveedor global
Desactiva el proveedor para el catálogo completo. Esta operación requiere autorización global y no debe eliminar asociaciones ni registros históricos.
Eliminar
La eliminación física no forma parte de las operaciones normales del módulo.
---
22. API
Las rutas concretas deben ajustarse al patrón de endpoints que ya utiliza el proyecto. Como propuesta inicial:
Base:
```text
/api/organizaciones/{organizacionId}/proveedores
```
Crear o asociar:
```text
POST /api/organizaciones/{organizacionId}/proveedores
```
Listar:
```text
GET /api/organizaciones/{organizacionId}/proveedores
```
Parámetro opcional:
```text
activo=true|false
```
Obtener:
```text
GET /api/organizaciones/{organizacionId}/proveedores/{id}
```
Desactivar asociación:
```text
PATCH /api/organizaciones/{organizacionId}/proveedores/{id}/desactivar
```
Reactivar asociación:
```text
PATCH /api/organizaciones/{organizacionId}/proveedores/{id}/reactivar
```
La edición global del proveedor debe exponerse por una ruta y autorización de administración global, siguiendo las convenciones existentes. No debe mezclarse con la edición de la asociación de una organización.
---
23. Autenticación
Todos los endpoints del módulo requieren autenticación válida, siguiendo el mecanismo ya existente en el proyecto.
El backend debe validar el acceso a la organización solicitada.
No debe confiar únicamente en un `organizacionId` enviado por el frontend.
Las operaciones de administración de los datos maestros globales requieren autorización específica. Si el proyecto no dispone aún de ese mecanismo, debe documentarse la limitación y evitar habilitar la edición global a usuarios sin autorización.
---
24. Persistencia
Tablas:
```text
proveedor
organizacion_proveedor
```
Relaciones:
```text
organizacion_proveedor.organizacion_id → organizacion.id
organizacion_proveedor.proveedor_id → proveedor.id
```
Restricciones:
Unicidad global de `proveedor.ruc`.
Unicidad de `(organizacion_id, proveedor_id)`.
Integridad referencial hacia `organizacion`.
Integridad referencial hacia `proveedor`.
Debe existir un índice que permita buscar proveedores por RUC.
La tabla de asociación debe tener índices adecuados para listar los proveedores de una organización. Evitar índices redundantes si la clave primaria compuesta ya cubre las consultas previstas.
La eliminación física de una organización o proveedor no debe borrar automáticamente información que pueda estar referenciada por operaciones comerciales.
La migración debe respetar las convenciones existentes del proyecto.
---
25. DTOs
CrearProveedorDto
Debe contener únicamente los datos maestros que se reciben para registrar o identificar al proveedor:
`ruc`
`razon_social`
`nombre_comercial`
`direccion`
`telefono`
`celular`
`email`
No debe contener:
`id`
`activo`
`fecha_creacion`
asociaciones de otras organizaciones
La organización efectiva debe derivarse del contexto autorizado de la solicitud.
ProveedorDto
Debe devolver los datos de proveedor que el usuario está autorizado a consultar, junto con el estado de su asociación para la organización actual si la operación lo requiere.
ActualizarProveedorDto
Debe utilizarse exclusivamente en operaciones autorizadas de administración global.
No debe permitir modificar `id`, `ruc` sin aplicar las reglas de unicidad, `activo` mediante una edición general ni `fecha_creacion`.
OrganizacionProveedorDto
Debe representar los datos propios de la asociación, como:
`organizacion_id`
`proveedor_id`
`activo`
`fecha_asociacion`
No debe incluir datos de asociaciones pertenecientes a otras organizaciones.
Los nombres y convenciones definitivos de los DTOs deben seguir los patrones existentes del proyecto.
---
26. Errores
Datos inválidos:
```text
400 Bad Request
```
RUC duplicado al intentar crear un proveedor independiente de la operación de asociación:
```text
409 Conflict
```
Si el flujo corresponde a crear o asociar y el proveedor ya existe, no debe tratarse como error por duplicidad: se reutiliza el proveedor y se intenta crear la asociación.
Asociación duplicada:
No se crea otra fila.
La respuesta debe ser coherente con las convenciones existentes de la API.
Organización inexistente o no accesible:
```text
404 Not Found
```
Proveedor inexistente:
```text
404 Not Found
```
Proveedor no asociado a la organización solicitante:
```text
404 Not Found
```
Sin autenticación:
```text
401 Unauthorized
```
Sin autorización:
```text
403 Forbidden
```
Los errores no deben exponer excepciones internas ni detalles de PostgreSQL.
---
27. Arquitectura
La implementación debe respetar la arquitectura existente del proyecto.
Domain
Contendrá:
`Proveedor`
`OrganizacionProveedor`
reglas de dominio relacionadas con la identidad del proveedor y su asociación, según las convenciones existentes.
Domain no debe depender de ASP.NET Core, EF Core, PostgreSQL, HTTP ni JWT.
Application
Contendrá, según los patrones existentes:
DTOs.
Interfaces de repositorio.
Servicios o casos de uso para registrar/asociar, listar, consultar y cambiar el estado de la asociación.
Validaciones y coordinación transaccional.
Infrastructure
Contendrá:
Configuraciones de EF Core.
Repositorios.
Relaciones, índices y restricciones.
Migración correspondiente.
API
Contendrá los endpoints/controladores del módulo.
Los controladores deben permanecer delgados y reutilizar los mecanismos de autenticación, autorización y manejo de errores existentes.
No introducir nuevas tecnologías ni cambiar la arquitectura general para implementar este módulo.
---
28. Tests
Domain
Probar:
Creación válida de un proveedor.
RUC obligatorio.
RUC de exactamente 11 dígitos.
Rechazo de RUC con letras o símbolos.
Razón social obligatoria.
Normalización con `Trim`.
Manejo de campos opcionales vacíos.
Estado inicial activo.
Asociación válida entre organización y proveedor.
Rechazo de asociación con identificadores inválidos, según el patrón del dominio.
Application
Probar:
Registro de un RUC inexistente: crea proveedor y asociación.
Registro de un RUC existente: reutiliza el proveedor y crea solo la asociación faltante.
Asociación ya existente: no duplica la relación.
Fallo al crear la asociación: revierte la creación inicial del proveedor.
Rechazo de organización no autorizada.
Listado limitado a la organización actual.
Consulta de proveedor no asociado: no revela información de otra organización.
Usuario sin permiso global no puede modificar datos maestros compartidos.
Desactivación de una asociación no afecta a otras organizaciones.
Proveedor global inactivo no puede asociarse para nuevas operaciones.
Persistencia / integración
Verificar:
Unicidad del RUC en PostgreSQL.
Unicidad de `(organizacion_id, proveedor_id)`.
Integridad referencial.
Manejo de conflictos de unicidad concurrentes.
Transacción de registro y asociación.
Reutilizar los proyectos y convenciones de pruebas existentes.
---
29. Fuera de Alcance
Esta especificación no incluye:
Entidad `Laboratorio`.
Catálogo de lunas, monturas ni accesorios.
Precios de compra o venta.
Relación `organizacion_producto_luna`.
Órdenes de compra, pagos o cuentas por pagar.
Importación masiva de proveedores.
Integración externa con SUNAT.
Flujo de aprobación para proveedores globales.
Historial completo de cambios.
Gestión avanzada de contactos múltiples por proveedor.
Estos temas podrán especificarse por separado cuando se aborden los módulos correspondientes.
---
30. Instrucciones de Implementación
Antes de implementar:
Revisar `stack.md`, `vision.md`, `AGENTS.md`, `domain.md` y `architecture.md`.
Revisar las entidades, migraciones, DTOs, servicios, repositorios y pruebas existentes.
Confirmar los nombres y tipos reales de las claves de `organizacion` y las convenciones de auditoría.
Informar cualquier contradicción entre esta especificación y la arquitectura existente antes de realizar cambios.
Durante la implementación:
Implementar únicamente el módulo de proveedores descrito en este documento.
No implementar `Laboratorio` ni productos.
No modificar entidades existentes fuera del alcance.
Respetar la separación Domain / Application / Infrastructure / API.
Garantizar las restricciones de unicidad en PostgreSQL.
Resolver de forma segura los casos concurrentes de creación por RUC.
Crear el proveedor y la asociación en una transacción cuando corresponda.
Mantener el aislamiento por organización.
Añadir pruebas automatizadas para las reglas y criterios definidos.
No modificar la base de datos de producción.
Ejecutar build y pruebas y reportar los resultados reales, incluidos los fallos pendientes.