## 1. Objetivo

Definir la asignación de trabajadores a tiendas dentro de una organización.

`TrabajadorTienda` representa la relación laboral/operativa entre un
`Trabajador` y una `Tienda`.

La relación permite:

- asignar un trabajador a una tienda.
- permitir que un trabajador esté asignado a varias tiendas.
- permitir que una tienda tenga varios trabajadores.
- identificar la asignación vigente.
- conservar el historial de asignaciones anteriores.

La relación entre `Trabajador` y `Tienda` es de muchos a muchos:

```text
Trabajador N ─── N Tienda
        │
 TrabajadorTienda

2. Modelo
TrabajadorTienda
├── id
├── trabajador_id
├── tienda_id
├── fecha_inicio
├── fecha_fin
├── activo
└── fecha_creacion

Relaciones:
Organizacion
├── Trabajador
│
└── Tienda

Trabajador
    │
    └── TrabajadorTienda
                │
                └── Tienda

TrabajadorTienda no contiene organizacion_id.
La organización se determina a través de:
Trabajador.organizacion_id
Tienda.organizacion_id

Ambos deben pertenecer a la misma organización.
3. Reglas de negocio
3.1 Trabajador obligatorio
Toda asignación debe estar asociada a un trabajador existente.
No se permite crear una asignación con un trabajador_id inexistente.
3.2 Tienda obligatoria
Toda asignación debe estar asociada a una tienda existente.
No se permite crear una asignación con un tienda_id inexistente.
3.3 Misma organización
El trabajador y la tienda deben pertenecer a la misma organización.
Debe cumplirse:
Trabajador.organizacion_id == Tienda.organizacion_id

No se permite:
Organización A
├── Trabajador Juan
│
└── Tienda Centro

Organización B
└── Tienda Norte

Juan → Tienda Norte ❌

La aplicación debe validar esta regla.
La persistencia también debe garantizarla.
4. Estado del trabajador
Solo se puede crear una nueva asignación para un trabajador activo.
Debe cumplirse:
Trabajador.activo == true

No se permite asignar una tienda a un trabajador que ya se encuentre
inactivo.
Las asignaciones existentes de un trabajador no se eliminan automáticamente
cuando el trabajador es desactivado.
5. Estado de la tienda
Solo se puede crear una nueva asignación a una tienda activa.
Debe cumplirse:
Tienda.activo == true

No se permite asignar trabajadores nuevos a una tienda inactiva.
Las asignaciones existentes no se eliminan automáticamente cuando una tienda
es desactivada.
6. Asignación única vigente
Un trabajador no puede tener más de una asignación activa hacia la misma
tienda.
Debe existir como máximo una relación:
Trabajador → Tienda
activo = true

Ejemplo:
Juan → Tienda Centro
activo = true

No se permite crear nuevamente:
Juan → Tienda Centro
activo = true

Debe producirse un conflicto de negocio.
7. Múltiples tiendas
Un trabajador puede estar asignado simultáneamente a varias tiendas.
Ejemplo:
Juan
├── Tienda Centro
└── Tienda Norte

Esto permite que un trabajador pueda operar en diferentes establecimientos
de la misma organización.
8. Múltiples trabajadores
Una tienda puede tener múltiples trabajadores.
Ejemplo:
Tienda Centro
├── Juan
├── María
└── Pedro

No existe un límite máximo de trabajadores por tienda en esta versión.
9. Fecha de inicio
fecha_inicio es obligatoria.
Representa la fecha a partir de la cual el trabajador queda asignado a la
tienda.
Debe almacenarse como fecha, sin requerir información de hora.
Al crear una asignación:
fecha_inicio = fecha proporcionada

Si el negocio no proporciona una fecha explícita, se utilizará la fecha
actual según la regla definida por la aplicación.
10. Fecha de fin
fecha_fin es opcional.
Mientras la asignación permanezca vigente:
fecha_fin = NULL
activo = true

Cuando finalice la asignación:
fecha_fin = fecha correspondiente
activo = false

La asignación no debe eliminarse físicamente al finalizar.
Esto permite conservar el historial.
11. Estado de la asignación
activo representa si la asignación se encuentra vigente.
true  → asignación vigente
false → asignación finalizada

Una asignación inactiva puede conservarse como historial.
12. Desactivar asignación
Para finalizar una asignación:
activo = false
fecha_fin = fecha correspondiente

No se elimina físicamente el registro.
La operación debe ser específica para finalizar la asignación.
13. Reactivar asignación
Una asignación finalizada puede reactivarse.
Al reactivar:
activo = true
fecha_fin = NULL

La reactivación debe validar que:
- el trabajador continúa activo.
- la tienda continúa activa.
- no existe otra asignación activa del mismo trabajador hacia la misma tienda.
Si existe otra asignación activa equivalente, la reactivación debe rechazarse.
14. Historial
Las asignaciones finalizadas permanecen almacenadas.
Ejemplo:
Juan
│
├── Tienda Centro
│   fecha_inicio = 2025-01-01
│   fecha_fin    = 2026-06-30
│   activo       = false
│
└── Tienda Norte
    fecha_inicio = 2026-07-01
    fecha_fin    = NULL
    activo       = true

El sistema puede conservar múltiples asignaciones históricas del mismo
trabajador hacia una misma tienda, siempre que no existan simultáneamente
dos asignaciones activas para la misma pareja.
15. Fecha de creación
fecha_creacion:
- se genera automáticamente.
- se almacena en UTC.
- es inmutable.
Representa el momento en que se creó la asignación.
No debe confundirse con fecha_inicio.
16. Persistencia
La tabla deberá contener:
trabajador_tienda
├── id
├── trabajador_id
├── tienda_id
├── fecha_inicio
├── fecha_fin
├── activo
└── fecha_creacion

Restricciones mínimas:
PK:
    id

FK:
    trabajador_id -> trabajador.id
    tienda_id    -> tienda.id

Debe existir una restricción que garantice que trabajador y tienda pertenecen
a la misma organización.
Debe existir además una restricción de unicidad para impedir dos
asignaciones activas de la misma pareja:
(trabajador_id, tienda_id)
WHERE activo = true

La implementación puede utilizar un índice único parcial de PostgreSQL.
17. Integridad multi-tenant
La persistencia debe impedir:
Trabajador.organizacion_id != Tienda.organizacion_id

La aplicación debe validar la pertenencia a la misma organización.
La base de datos también debe garantizar esta regla.
No se debe confiar únicamente en validaciones de Application.
La implementación deberá utilizar las claves necesarias para que PostgreSQL
pueda garantizar esta integridad sin recurrir a triggers, siempre que sea
posible dentro del modelo relacional utilizado por la aplicación.
18. Operaciones
18.1 Asignar trabajador a tienda
Debe permitir crear una asignación.
Validaciones:
1. Trabajador existente.
2. Tienda existente.
3. Trabajador y tienda pertenecen a la misma organización.
4. Trabajador activo.
5. Tienda activa.
6. No existe otra asignación activa del trabajador hacia la tienda.
7. fecha_inicio válida.
18.2 Listar tiendas de un trabajador
Debe permitir obtener las tiendas asignadas a un trabajador.
Por defecto debe devolver solamente asignaciones vigentes:
activo = true

Debe existir una opción administrativa para incluir asignaciones históricas.
18.3 Listar trabajadores de una tienda
Debe permitir obtener los trabajadores asignados a una tienda.
Por defecto debe devolver solamente:
activo = true

Esto es especialmente importante para el sistema de ventas.
Cuando el POS necesite cargar la lista de vendedores de una tienda:
Tienda actual
     ↓
TrabajadorTienda
     ↓
Trabajadores activos
     ↓
lista de vendedores

No debe devolver trabajadores que ya no estén asignados a esa tienda.
18.4 Finalizar asignación
Debe finalizar una asignación existente:
activo = false
fecha_fin = fecha

No elimina el registro.
18.5 Reactivar asignación
Debe reactivar una asignación existente:
activo = true
fecha_fin = NULL

Validando trabajador, tienda y ausencia de otra asignación activa equivalente.
19. Aislamiento por organización
Todas las operaciones deben respetar la organización del contexto.
No se permite:
- consultar asignaciones de otra organización.
- asignar trabajadores de otra organización.
- asignar tiendas de otra organización.
- finalizar asignaciones de otra organización.
- reactivar asignaciones de otra organización.
La organización no debe determinarse únicamente mediante un valor enviado
por el cliente.
Debe validarse contra el trabajador y la tienda involucrados.
20. Relación con ventas
TrabajadorTienda será utilizada posteriormente para determinar los
trabajadores disponibles para operar en una tienda.
Cuando se registre una venta, la lista de trabajadores disponibles deberá
obtenerse a partir de las asignaciones vigentes:
Tienda
  ↓
TrabajadorTienda
  ↓
activo = true
  ↓
Trabajador.activo = true
  ↓
Vendedores disponibles

La lógica específica de selección del vendedor dentro de Venta se definirá
en el SPEC correspondiente a ventas.
Este SPEC no define todavía la entidad Venta.
21. DTOs
La relación puede representarse mediante:
TrabajadorTiendaDto
├── id
├── trabajador_id
├── tienda_id
├── fecha_inicio
├── fecha_fin
├── activo
└── fecha_creacion

Los DTOs enriquecidos podrán incluir información descriptiva del trabajador
o de la tienda cuando sea necesario.
No deben exponer información sensible.
22. Fuera de alcance
No forma parte de este SPEC:
- ventas.
- vendedores como entidad independiente.
- comisiones.
- horarios.
- turnos.
- asistencia.
- remuneraciones.
- contratos.
- permisos.
- roles.
- autorización.
- múltiples organizaciones por trabajador.
- múltiples organizaciones por tienda.
- auditoría avanzada.
- aprobación de asignaciones.
23. Criterios de aceptación
1. Un trabajador puede estar asignado a varias tiendas.
2. Una tienda puede tener varios trabajadores.
3. Un trabajador no puede tener dos asignaciones activas hacia la misma tienda.
4. Se conserva el historial de asignaciones finalizadas.
5. Una asignación pertenece a un trabajador existente.
6. Una asignación pertenece a una tienda existente.
7. El trabajador y la tienda deben pertenecer a la misma organización.
8. La aplicación valida la pertenencia a la misma organización.
9. La base de datos protege la pertenencia a la misma organización.
10. Solo trabajadores activos pueden recibir nuevas asignaciones.
11. Solo tiendas activas pueden recibir nuevas asignaciones.
12. fecha_inicio es obligatoria.
13. Una asignación vigente tiene activo = true y fecha_fin = NULL.
14. Una asignación finalizada tiene activo = false y fecha_fin registrada.
15. Finalizar una asignación no elimina el registro.
16. Reactivar una asignación limpia fecha_fin.
17. Reactivar una asignación no puede crear una segunda asignación activa
    equivalente.
18. fecha_creacion es UTC e inmutable.
19. Las consultas normales devuelven asignaciones vigentes.
20. Las consultas administrativas pueden incluir historial.
21. El POS podrá obtener los trabajadores vigentes de una tienda mediante
    TrabajadorTienda.
22. Todas las operaciones respetan el aislamiento por organización.