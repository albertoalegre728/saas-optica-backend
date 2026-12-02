# SPEC — ProfesionalSalud

## 1. Objetivo

`ProfesionalSalud` identifica a los trabajadores de una organización que pueden
participar como profesionales del consultorio y ser seleccionados en los
registros de atención o examen visual.

La entidad no almacena el tipo de profesional, especialidad, colegiatura ni
otros datos profesionales. Esa información queda fuera del alcance actual.

Un `ProfesionalSalud` siempre corresponde a un `Trabajador` existente de la
misma organización.

---

## 2. Modelo

```text
ProfesionalSalud
├── id
├── organizacion_id
├── trabajador_id
├── activo
└── fecha_creacion

Relaciones
Organizacion 1 ─── N ProfesionalSalud

Trabajador 1 ─── 0..1 ProfesionalSalud

Un trabajador puede ser registrado como profesional de salud como máximo una
vez dentro de su organización.
Una organización puede tener múltiples profesionales de salud.
3. Reglas de negocio
3.1 Organización
- organizacion_id es obligatorio.
- La organización debe existir.
- La organización asociada al profesional no puede modificarse.
- El profesional pertenece exclusivamente a una organización.
3.2 Trabajador
- trabajador_id es obligatorio.
- El trabajador debe existir.
- El trabajador debe pertenecer a la misma organización indicada en
  organizacion_id.
- Un trabajador no puede estar registrado más de una vez como
  ProfesionalSalud dentro de la misma organización.
3.3 Estado
- activo indica si el profesional puede ser seleccionado para nuevas
  atenciones del consultorio.
- Al crear un profesional de salud, activo = true.
- Un profesional inactivo no debe aparecer en la lista de profesionales
  disponibles para nuevas atenciones.
- La desactivación es lógica; no se elimina el registro.
- Un profesional inactivo puede ser reactivado.
- Reactivar un profesional vuelve a permitir su selección para nuevas
  atenciones.
3.4 Fecha de creación
- fecha_creacion se registra automáticamente al crear el registro.
- Se almacena en UTC.
- Es inmutable.
4. Unicidad
Debe existir una restricción de base de datos que impida registrar dos veces
al mismo trabajador como profesional de salud dentro de la misma organización.
Restricción:
UNIQUE (organizacion_id, trabajador_id)

No se requiere una unicidad global de trabajador_id, aunque actualmente un
trabajador pertenece a una sola organización.
5. Integridad multi-tenant
La relación entre ProfesionalSalud, Trabajador y Organizacion debe estar
protegida también a nivel de base de datos.
No debe ser posible crear:
ProfesionalSalud
organizacion_id = A
trabajador_id = trabajador perteneciente a B

La aplicación debe validar esta regla y la base de datos debe reforzarla.
6. Operaciones
Se requieren las siguientes operaciones:
Crear
Registrar un trabajador como profesional de salud.
Condiciones:
- organización existente;
- trabajador existente;
- trabajador perteneciente a la organización;
- trabajador no registrado previamente como profesional de salud.
El nuevo registro inicia activo.
Obtener por ID
Obtener un profesional de salud por su identificador.
Listar
Listar los profesionales de salud de una organización.
Por defecto:
activo = true

Debe existir una opción para incluir también los profesionales inactivos.
Desactivar
Desactivar un profesional de salud sin eliminarlo.
Reactivar
Reactivar un profesional de salud previamente desactivado.
7. API
Las operaciones serán expuestas bajo la organización:
/api/organizaciones/{organizacionId}/profesionales-salud

Endpoints previstos:
POST   /api/organizaciones/{organizacionId}/profesionales-salud

GET    /api/organizaciones/{organizacionId}/profesionales-salud

GET    /api/organizaciones/{organizacionId}/profesionales-salud/{id}

PATCH  /api/organizaciones/{organizacionId}/profesionales-salud/{id}/desactivar

PATCH  /api/organizaciones/{organizacionId}/profesionales-salud/{id}/reactivar

La implementación concreta de filtros o parámetros de consulta debe respetar
las reglas definidas en esta SPEC y no introducir comportamiento adicional sin
justificación.
8. Seguridad y aislamiento
Los endpoints requieren autenticación.
Mientras no exista la autenticación propia del tenant, se utilizará la
autenticación de plataforma existente para las pruebas y operaciones
administrativas.
El organizacionId de la ruta determina el contexto de organización.
La implementación no debe permitir acceder ni modificar registros de otra
organización.
9. Relación con TrabajadorTienda
ProfesionalSalud y TrabajadorTienda representan conceptos diferentes.
TrabajadorTienda indica en qué tiendas está asignado un trabajador.
Trabajador
    │
    └── TrabajadorTienda
             └── Tienda

ProfesionalSalud indica si ese trabajador participa como profesional del
consultorio de la organización.
Trabajador
    │
    └── ProfesionalSalud
             └── Organizacion

Un trabajador puede ser:
- profesional de salud y estar asignado a una o varias tiendas;
- profesional de salud y no estar actualmente asignado a una tienda;
- trabajador de una tienda sin ser profesional de salud.
No se establece una relación directa entre ProfesionalSalud y Tienda.
10. Uso en Historia Clínica
Cuando se implemente el módulo de Historia Clínica o Atención de Consultorio,
el profesional que realiza una atención deberá poder referenciarse mediante
profesional_salud_id.
La selección de profesionales para nuevas atenciones deberá considerar
únicamente profesionales activos de la organización correspondiente.
No se utilizará el campo textual cargo de Trabajador para determinar si
una persona puede ser seleccionada como profesional de salud.
Esto evita depender de valores textuales como:
"Optometra"
"Optómetra"
"OPTOMETRA"
"Optometrista"

La condición de profesional de salud se determina por la existencia de su
registro en ProfesionalSalud y su estado activo.
11. Fuera de alcance
No se implementará en esta entidad:
- tipo de profesional;
- especialidad;
- número de colegiatura;
- registro profesional;
- institución profesional;
- horarios;
- turnos;
- consultorio específico;
- sede específica;
- permisos;
- remuneración;
- comisión;
- historial de especialidades;
- datos clínicos;
- información adicional del profesional.
Estos conceptos podrán evaluarse posteriormente si aparecen como necesidades
reales del dominio.
12. Criterios de aceptación
Creación
- [ ] Se puede registrar un trabajador existente como profesional de salud.
- [ ] El registro se crea activo.
- [ ] No se puede registrar un trabajador inexistente.
- [ ] No se puede registrar un trabajador perteneciente a otra organización.
- [ ] No se puede registrar dos veces al mismo trabajador dentro de la misma
  organización.
Consulta
- [ ] Se pueden listar los profesionales activos de una organización.
- [ ] Por defecto los inactivos no aparecen.
- [ ] Se pueden incluir profesionales inactivos mediante una opción explícita.
- [ ] Se puede consultar un profesional por ID.
- [ ] No se puede consultar un profesional perteneciente a otra organización.
Estado
- [ ] Se puede desactivar un profesional.
- [ ] Al desactivarlo deja de aparecer entre los profesionales disponibles.
- [ ] Se puede reactivar.
- [ ] Al reactivarlo vuelve a estar disponible para nuevas atenciones.
- [ ] La desactivación no elimina el registro.
Integridad
- [ ] La organización del profesional coincide con la organización del
  trabajador.
- [ ] La base de datos protege la relación entre organización y trabajador.
- [ ] La base de datos impide duplicar el mismo trabajador como profesional
  dentro de una organización.
- [ ] fecha_creacion se almacena en UTC y no cambia posteriormente.