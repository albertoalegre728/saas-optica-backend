# SPEC — Trabajador

## 1. Objetivo

Definir la entidad `Trabajador`, responsable de representar a una persona que
trabaja para una `Organizacion`.

`Trabajador` representa la información laboral y personal básica de una
persona dentro del tenant.

La asignación de trabajadores a tiendas se manejará mediante una entidad
independiente `TrabajadorTienda`.

La cuenta de acceso al sistema se representa mediante `Usuario` y su relación
con `Trabajador` es opcional.

---

## 2. Modelo

```text
Trabajador
├── id
├── organizacion_id
├── tipo_documento
├── numero_documento
├── nombres
├── apellido_paterno
├── apellido_materno
├── fecha_nacimiento
├── direccion
├── telefono
├── celular
├── email
├── cargo
├── sexo
├── fecha_ingreso
├── fecha_cese
├── usuario_id
├── activo
└── fecha_creacion

Relaciones:
Organizacion 1 ─── N Trabajador

Relación opcional con Usuario:
Trabajador 0..1 ─── 1 Usuario

La asignación a tiendas se realizará posteriormente mediante:
Trabajador N ─── N Tienda
          │
   TrabajadorTienda

3. Reglas de negocio
3.1 Organización
- organizacion_id es obligatorio.
- El trabajador pertenece exactamente a una organización.
- organizacion_id no puede modificarse después de crear el trabajador.
- Todas las operaciones sobre trabajadores deben respetar el aislamiento por
  organización.
- Un trabajador de una organización no puede ser consultado ni modificado
  desde otra organización.
4. Documento de identidad
4.1 Tipo de documento
Los tipos permitidos inicialmente son:
DNI
CARNET_EXTRANJERIA

No se incluyen otros tipos de documento en esta versión.
4.2 Número de documento
- numero_documento es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
- La combinación de organización, tipo de documento y número de documento
  debe ser única.
La unicidad será:
(organizacion_id, tipo_documento, numero_documento)

Un mismo número de documento puede existir en organizaciones diferentes.
4.3 DNI
Cuando:
tipo_documento = DNI

el número debe:
- contener exactamente 8 caracteres.
- estar compuesto únicamente por dígitos ASCII.
Ejemplo válido:
45568554

4.4 Carnet de Extranjería
Cuando:
tipo_documento = CARNET_EXTRANJERIA

no se establece inicialmente un formato rígido de longitud o estructura.
Debe cumplir como mínimo:
- obligatorio.
- no vacío.
- Trim.
- unicidad dentro de la organización junto con su tipo de documento.
5. Datos personales
5.1 Nombres
- nombres es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
5.2 Apellido paterno
- apellido_paterno es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
5.3 Apellido materno
- apellido_materno es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
Los apellidos se almacenan como campos independientes.
No se utilizará un campo genérico apellidos.
5.4 Fecha de nacimiento
fecha_nacimiento es opcional.
Cuando se proporcione, debe representar únicamente la fecha de nacimiento,
sin requerir información de hora.
5.5 Sexo
sexo es opcional.
Los valores permitidos deberán definirse mediante un catálogo/enumeración
del dominio.
No se aceptarán valores arbitrarios fuera de los valores definidos.
6. Datos de contacto
6.1 Dirección
direccion es opcional.
Si se proporciona:
- aplicar Trim.
- un valor vacío debe normalizarse a NULL.
6.2 Teléfono
telefono es opcional.
Si se proporciona:
- aplicar Trim.
- un valor vacío debe normalizarse a NULL.
No se establece inicialmente una validación rígida de formato.
6.3 Celular
celular es opcional.
Si se proporciona:
- aplicar Trim.
- un valor vacío debe normalizarse a NULL.
No se establece inicialmente una validación rígida de formato.
6.4 Email
email es opcional.
Si se proporciona:
- aplicar Trim.
- debe tener formato válido.
- un valor vacío debe normalizarse a NULL.
- se almacenará normalizado a minúsculas.
El email no es obligatorio para un trabajador.
La unicidad del email no se establece inicialmente como regla de negocio.
7. Cargo
cargo representa el puesto o cargo laboral del trabajador.
- Es obligatorio.
- Debe aplicarse Trim.
- No se permiten valores vacíos.
cargo es conceptualmente diferente de Rol.
Ejemplo:
Trabajador:
    cargo = "Vendedor"

Usuario:
    roles = VENDEDOR

El cargo representa la función laboral de la persona.
El rol representa las capacidades de acceso al sistema.
No se debe utilizar Rol como sustituto de cargo.
En esta primera versión cargo se almacenará como información referencial
del trabajador.
No se define todavía una entidad Cargo independiente.
8. Relación con Usuario
Un trabajador puede tener opcionalmente una cuenta Usuario.
Trabajador 0..1 ─── 1 Usuario

Por lo tanto:
usuario_id = NULL

es válido.
Esto permite que exista un trabajador sin acceso al sistema.
Ejemplo:
Trabajador
├── Juan Pérez
├── cargo = Vendedor
└── usuario_id = NULL

También puede existir un trabajador con una cuenta:
Trabajador
├── Juan Pérez
└── usuario_id = 15

La cuenta Usuario mantiene su propio ciclo de vida y sus propias reglas.
Trabajador no contiene roles ni permisos.
Los roles se administran mediante:
Usuario
   ↓
UsuarioRol
   ↓
Rol

9. Relación con Tienda
Trabajador no tendrá directamente un campo tienda_id.
La asignación de trabajadores a tiendas será responsabilidad de la entidad:
TrabajadorTienda

Esto permite que un trabajador pueda estar asignado a una o varias tiendas
sin duplicar su información personal.
Ejemplo:
Trabajador
└── Juan

TrabajadorTienda
├── Juan → Tienda Centro
└── Juan → Tienda Norte

Las reglas de esta relación se definirán en:
trabajador-tienda.md

10. Información laboral
10.1 Fecha de ingreso
fecha_ingreso es obligatoria.
Representa la fecha en que el trabajador inicia su relación laboral con la
organización.
Normalmente se establece al crear el trabajador.
No debe modificarse como parte de una edición general de datos personales,
salvo mediante una operación explícita que posteriormente se defina si el
negocio lo requiere.
10.2 Fecha de cese
fecha_cese es opcional.
Mientras el trabajador continúe laborando:
fecha_cese = NULL

Cuando finalice su relación laboral:
fecha_cese = fecha correspondiente
activo = false

La fecha de cese no elimina al trabajador.
El registro debe conservarse para mantener el historial.
10.3 Estado
activo representa si el trabajador se encuentra actualmente activo para la
organización.
Al crear un trabajador:
activo = true

Cuando deja de laborar:
activo = false

La desactivación es lógica.
No se permite la eliminación física como operación normal.
11. Fecha de creación
fecha_creacion:
- se genera automáticamente al crear el trabajador.
- debe almacenarse en UTC.
- es inmutable.
Representa el momento en que el registro fue creado en el sistema.
No debe confundirse con fecha_ingreso.
12. Ciclo de vida
Crear
Al crear un trabajador:
- debe existir la organización.
- el documento debe ser válido.
- el documento no debe estar registrado previamente dentro de la organización.
- nombres y apellidos deben ser válidos.
- cargo debe ser válido.
- fecha de ingreso debe estar definida.
- activo = true.
- fecha_cese = NULL salvo que exista posteriormente una regla explícita
  que permita registrar trabajadores ya cesados.
- fecha_creacion se genera automáticamente.
Editar
Los datos editables inicialmente son:
- tipo_documento
- numero_documento
- nombres
- apellido_paterno
- apellido_materno
- fecha_nacimiento
- direccion
- telefono
- celular
- email
- cargo
- sexo
- fecha_ingreso
No se pueden modificar:
- id
- organizacion_id
- fecha_creacion
La relación con Usuario se gestiona de manera independiente.
La relación con Tienda se gestiona mediante TrabajadorTienda.
Desactivar
Al desactivar un trabajador:
activo = false

Debe conservarse:
- el trabajador.
- su información personal.
- su historial.
- sus asignaciones existentes.
- su relación con Usuario, si existe.
fecha_cese debe registrarse como parte del proceso de cese.
La regla exacta sobre las asignaciones a tiendas se definirá en
trabajador-tienda.md.
Reactivar
Un trabajador puede ser reactivado:
activo = true

La reactivación no crea automáticamente nuevas asignaciones de tienda.
Las reglas sobre las asignaciones históricas serán definidas en
trabajador-tienda.md.
13. Persistencia
La tabla deberá contener:
trabajador
├── id
├── organizacion_id
├── tipo_documento
├── numero_documento
├── nombres
├── apellido_paterno
├── apellido_materno
├── fecha_nacimiento
├── direccion
├── telefono
├── celular
├── email
├── cargo
├── sexo
├── fecha_ingreso
├── fecha_cese
├── usuario_id
├── activo
└── fecha_creacion

Restricciones mínimas:
PK:
    id

FK:
    organizacion_id -> organizacion.id
    usuario_id -> usuario.id

UNIQUE:
    (organizacion_id, tipo_documento, numero_documento)

La relación con Usuario debe permitir NULL.
14. Relación con Usuario y aislamiento
Si se asigna un usuario_id, el usuario debe pertenecer a la misma
organización que el trabajador.
Debe cumplirse:
Trabajador.organizacion_id == Usuario.organizacion_id

La aplicación debe validar esta regla.
La persistencia debe garantizar la integridad de la relación y evitar que un
trabajador de una organización quede asociado a un usuario de otra
organización.
Un usuario no debe poder quedar asociado a más de un trabajador.
La relación entre Trabajador y Usuario es opcional, pero cuando existe es
uno a uno.
15. DTOs
Las respuestas de trabajador pueden incluir:
id
organizacion_id
tipo_documento
numero_documento
nombres
apellido_paterno
apellido_materno
fecha_nacimiento
direccion
telefono
celular
email
cargo
sexo
fecha_ingreso
fecha_cese
usuario_id
activo
fecha_creacion

No deben incluir:
Usuario.password_hash

ni ninguna información sensible de autenticación.
La información de roles del usuario no forma parte del DTO de Trabajador.
16. Aislamiento multi-tenant
Todas las operaciones deben respetar la organización del trabajador.
No se permite:
- consultar trabajadores de otra organización.
- modificar trabajadores de otra organización.
- desactivar trabajadores de otra organización.
- reactivar trabajadores de otra organización.
- asociar trabajadores con usuarios de otra organización.
La organización del trabajador no puede cambiarse mediante las operaciones
normales.
17. Fuera de alcance
No forma parte de este SPEC:
- asignación de trabajadores a tiendas.
- TrabajadorTienda.
- roles.
- permisos.
- autorización.
- autenticación.
- historial laboral avanzado.
- contratos.
- remuneraciones.
- horarios.
- asistencia.
- vacaciones.
- beneficios.
- documentos laborales.
- almacenamiento de fotografías.
- almacenamiento de archivos.
- catálogo de cargos.
- múltiples organizaciones por trabajador.
18. Criterios de aceptación
1. Un trabajador pertenece exactamente a una organización.
2. Un trabajador debe tener documento de identidad.
3. Se admiten DNI y Carnet de Extranjería.
4. Un DNI debe tener exactamente 8 dígitos ASCII.
5. La combinación organización + tipo de documento + número es única.
6. El mismo documento puede existir en organizaciones diferentes.
7. Nombres, apellido paterno y apellido materno son obligatorios.
8. fecha_nacimiento es opcional.
9. direccion, telefono, celular y email son opcionales.
10. El email, cuando existe, se valida y almacena en minúsculas.
11. cargo es independiente de Rol.
12. Un trabajador puede existir sin usuario.
13. Un trabajador puede tener como máximo un usuario asociado.
14. El usuario asociado debe pertenecer a la misma organización.
15. Un usuario no puede estar asociado a más de un trabajador.
16. Un trabajador no tiene directamente tienda_id.
17. La asignación a tiendas se realizará mediante TrabajadorTienda.
18. fecha_ingreso es obligatoria.
19. fecha_cese es opcional.
20. Un trabajador activo normalmente tiene fecha_cese = NULL.
21. El cese establece activo = false y registra fecha_cese.
22. La desactivación no elimina físicamente al trabajador.
23. La reactivación conserva el registro histórico.
24. fecha_creacion se genera en UTC y es inmutable.
25. id y organizacion_id son inmutables.
26. No se almacena fotografía en esta versión.
27. No se utiliza el campo codigo del sistema anterior.
28. registro del sistema anterior se reemplaza conceptualmente por
    fecha_creacion.
29. Todas las operaciones respetan el aislamiento por organización.