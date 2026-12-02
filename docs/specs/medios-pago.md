# SPEC — MedioPago

> **Nota de implementación (2026-10-28).** Módulo implementado. Decisiones resueltas y documentadas en `docs/analisis/medios-pago.md`: nombre `text` con `Trim` y capitalización preservada, unicidad global `lower(nombre)`, nuevos registros activos, listado con filtro `activo`, lectura `[Authorize]` y escritura `Platform`. Carga inicial idempotente de los 13 medios mediante `--seed-medios-pago`. Migración `20261028153319_AddMedioPago`, aplicada únicamente en `optica_test`.

## 1. Propósito

`MedioPago` representa un medio de pago disponible en la plataforma Optica.

Es un catálogo global que puede ser utilizado por los diferentes módulos del sistema, incluyendo Caja, Ventas, Compras y Movimientos Financieros.

El catálogo no pertenece a una organización ni a una tienda.

Todos los módulos que necesiten identificar un medio de pago deberán referenciar el registro correspondiente mediante su identificador.

El catálogo permite administrar los medios de pago disponibles sin duplicar su definición en cada módulo.

---

## 2. Entidad

```text
MedioPago
├── id
├── nombre
├── activo
└── fecha_creacion
```

## 3. Relación con otros módulos

`MedioPago` es un catálogo global.

No tiene una relación de pertenencia con `Organizacion` ni con `Tienda`.

Los módulos consumidores podrán establecer relaciones con esta entidad.

Ejemplos de relaciones futuras:

```text
MedioPago 1 ─── N MovimientoFinanciero

MedioPago 1 ─── N CierreCajaDetalle
```

Estas relaciones corresponden a los módulos consumidores y no forman parte de la implementación de este SPEC.

No se crearán copias del catálogo por organización o tienda.

---

## 4. Catálogo inicial

El catálogo deberá contemplar los siguientes medios de pago:

1. EFECTIVO
2. VISA DEBITO
3. VISA CREDITO
4. MASTER CARD DEBITO
5. MASTER CARD CREDITO
6. AMEX DEBITO
7. AMEX CREDITO
8. DINERS CREDITO
9. DINERS DEBITO
10. TRANSFERENCIA
11. YAPE
12. PLIN
13. IZIPAY

Los nombres deberán conservarse tal como se han definido en este SPEC.

No se incorporarán otros medios de pago sin una decisión de negocio que lo justifique.

No se agregará una clasificación por tipo, categoría o canal de pago en esta iteración.

---

## 5. Id

- Generado por PostgreSQL.
- No puede ser proporcionado por el cliente al crear el medio de pago.
- No puede modificarse después de crear el registro.

---

## 6. Nombre

`nombre` representa el nombre del medio de pago.

- Es obligatorio.
- No puede estar vacío después de aplicar `Trim`.
- Se almacena sin espacios externos.
- No se modifica automáticamente la capitalización del nombre.
- Debe respetar la regla de unicidad definida para el catálogo.

La validación deberá ejecutarse en el backend.

**Pendiente de confirmar:** la regla exacta de unicidad, incluyendo si se ignorarán diferencias entre mayúsculas y minúsculas y cómo se tratarán los espacios internos repetidos.

---

## 7. Activo

`activo` indica si el medio de pago está habilitado para utilizarse en nuevas operaciones.

- Un medio de pago activo está habilitado para su selección en nuevas operaciones.
- Un medio de pago inactivo no debe estar disponible para nuevas operaciones que requieran un medio de pago activo.
- La desactivación es lógica.
- No se elimina físicamente un medio de pago mediante las operaciones normales.
- Los registros inactivos deben continuar disponibles para consultas administrativas e históricas.

La reactivación cambia:

```text
activo = true
```

La desactivación cambia:

```text
activo = false
```

**Pendiente de confirmar:** si los medios de pago nuevos se crearán activos por defecto o si el estado deberá proporcionarse explícitamente al crearlos.

---

## 8. FechaCreacion

- Se genera automáticamente en el backend.
- Se almacena en UTC.
- No puede ser proporcionada por el cliente al crear el registro.
- No puede modificarse después de crear el registro.

La implementación deberá seguir las convenciones de fechas y horas utilizadas en el proyecto.

---

## 9. Normalización

Antes de validar y persistir:

```text
nombre → Trim
```

No se deberá modificar automáticamente la capitalización del nombre.

No se deberá transformar un nombre a mayúsculas de manera automática salvo que se acuerde expresamente como regla del catálogo.

---

## 10. Unicidad

El catálogo no debe contener medios de pago duplicados según la regla de unicidad que se defina.

La unicidad deberá protegerse:

1. En la lógica de aplicación.
2. En PostgreSQL mediante una restricción o índice único.

La desactivación de un medio de pago no implica que su nombre pueda reutilizarse automáticamente.

**Pendiente de confirmar:** si los nombres de los registros inactivos también deben reservarse y si la comparación será insensible a mayúsculas y minúsculas.

---

## 11. Operaciones

### Crear

Crear un medio de pago con un nombre válido.

El identificador y la fecha de creación serán generados por el sistema.

### Obtener por ID

Obtener un medio de pago específico mediante su identificador.

### Listar

Obtener los medios de pago del catálogo global.

La consulta deberá permitir distinguir los registros activos de los inactivos.

**Pendiente de confirmar:** definir si el listado incluirá todos los registros por defecto o si mostrará únicamente los activos y ofrecerá un filtro opcional.

### Editar

Permite modificar los campos editables del medio de pago.

No permite modificar:

```text
id
fecha_creacion
```

El nombre deberá validarse antes de persistirse.

**Pendiente de confirmar:** si se permitirá modificar el nombre de un medio de pago que ya esté referenciado por operaciones históricas.

### Desactivar

Cambia:

```text
activo = false
```

No elimina físicamente el registro.

### Reactivar

Cambia:

```text
activo = true
```

No crea un registro nuevo.

---

## 12. API

Ruta base:

```text
/api/medios-pago
```

### Crear

```http
POST /api/medios-pago
```

Crea un medio de pago.

### Listar

```http
GET /api/medios-pago
```

Lista los medios de pago del catálogo global.

Los filtros de estado y el comportamiento predeterminado del listado deberán ajustarse a la decisión de negocio pendiente.

### Obtener

```http
GET /api/medios-pago/{id}
```

Obtiene un medio de pago por su identificador.

### Editar

```http
PUT /api/medios-pago/{id}
```

Actualiza los campos editables.

### Desactivar

```http
PATCH /api/medios-pago/{id}/desactivar
```

Desactiva un medio de pago.

### Reactivar

```http
PATCH /api/medios-pago/{id}/reactivar
```

Reactiva un medio de pago.

Las rutas propuestas deberán respetar las convenciones existentes en la API de Optica.

---

## 13. Autenticación y autorización

Los endpoints deberán integrarse con el sistema de autenticación y autorización existente en Optica.

Al tratarse de un catálogo global:

- No se debe asignar el medio de pago a la organización del usuario autenticado.
- No se debe exigir `organizacion_id` para crear o consultar registros del catálogo.
- La administración del catálogo deberá respetar las políticas de autorización existentes.
- No se deberá asumir que la política `Organizacion` autoriza la administración de catálogos globales.
- Se deberá revisar la política `Platform` y las convenciones actuales antes de decidir qué operaciones puede ejecutar cada tipo de usuario.

**Pendiente de confirmar:** qué usuarios podrán consultar el catálogo y cuáles podrán crearlo, editarlo, desactivarlo o reactivarlo.

No se deberán inventar nuevas políticas de autorización sin revisar la arquitectura existente.

---

## 14. Persistencia

Tabla:

```text
medio_pago
```

Columnas:

```text
id
nombre
activo
fecha_creacion
```

La implementación deberá:

- Definir la clave primaria.
- Configurar los campos obligatorios.
- Establecer la estrategia de generación del identificador.
- Configurar la regla de unicidad acordada.
- Configurar los tipos de datos de acuerdo con las convenciones del proyecto.
- Evitar relaciones de pertenencia con organización o tienda.

No se deben agregar campos adicionales sin una necesidad funcional acordada.

### 14.1. Carga inicial

El sistema deberá contemplar la carga inicial de los 13 medios de pago definidos en la sección 4.

El mecanismo de carga deberá seguir las convenciones existentes del proyecto.

La carga deberá ser idempotente y no generar duplicados al ejecutarse más de una vez.

La estrategia concreta de inicialización deberá definirse revisando cómo se administran los catálogos existentes.

### 14.2. Migraciones

La creación de la tabla y sus restricciones deberá realizarse mediante las migraciones de EF Core.

Durante el desarrollo y las pruebas, las migraciones se aplicarán exclusivamente a la base de datos `optica_test`.

No se deberá modificar la base de datos `optica`.

---

## 15. DTOs

### CrearMedioPagoDto

Debe contener únicamente los datos que el cliente puede proporcionar.

Propuesta inicial:

```text
nombre
```

El cliente no debe proporcionar:

```text
id
fecha_creacion
```

La inclusión de `activo` en el DTO de creación queda pendiente de la decisión sobre el estado inicial.

### EditarMedioPagoDto

Debe contener los campos editables del medio de pago.

Propuesta inicial:

```text
nombre
```

No debe contener:

```text
id
fecha_creacion
```

La posibilidad de editar el nombre de registros utilizados históricamente deberá respetar la decisión de negocio correspondiente.

### MedioPagoDto

Debe devolver:

```text
id
nombre
activo
fecha_creacion
```

Los tipos y convenciones de nombres de los DTOs deberán seguir el estilo actual de la API.

---

## 16. Errores

### Medio de pago inexistente

```text
404 Not Found
```

### Nombre inválido

```text
400 Bad Request
```

### Nombre duplicado

```text
409 Conflict
```

### Sin autenticación

```text
401 Unauthorized
```

### Sin autorización suficiente

```text
403 Forbidden
```

Los códigos anteriores deberán integrarse con el middleware de errores existente.

Los errores no deben exponer excepciones internas, consultas SQL ni detalles de PostgreSQL.

Cuando la API ya disponga de códigos de error estables, deberán reutilizarse para que el frontend pueda identificar cada situación sin analizar mensajes de texto.

---

## 17. Arquitectura

La implementación deberá respetar la arquitectura de Clean Architecture existente.

### Domain

Contendrá:

```text
MedioPago
```

Y las reglas de dominio correspondientes.

No debe depender de:

- ASP.NET Core.
- EF Core.
- PostgreSQL.
- HTTP.
- JWT.

### Application

Contendrá, siguiendo los patrones existentes:

```text
IMedioPagoRepository
MedioPagoService
DTOs
validaciones
casos de uso
```

Los nombres concretos deberán adaptarse a las convenciones del proyecto.

### Infrastructure

Contendrá:

```text
MedioPagoConfiguration
MedioPagoRepository
configuración de persistencia
índices y restricciones
migración
```

### API

Contendrá:

```text
MediosPagoController
```

O el mecanismo equivalente utilizado por los módulos existentes.

El controlador deberá permanecer delgado y reutilizar la autenticación, autorización y gestión de errores existentes.

No se deberá introducir lógica de Caja, Ventas, Compras o Movimientos Financieros dentro de este módulo.

---

## 18. Tests

### Domain

Probar:

- Creación de un medio de pago válido.
- Nombre obligatorio.
- Rechazo de nombre vacío.
- Rechazo de nombre compuesto únicamente por espacios.
- Normalización de espacios externos.
- Estado inicial según la regla acordada.
- Fecha de creación.
- Desactivación.
- Reactivación.

### Application

Probar:

- Creación de un medio de pago.
- Nombre inválido.
- Nombre duplicado.
- Obtención por ID.
- Medio de pago inexistente.
- Listado de medios de pago.
- Comportamiento del filtro de estado.
- Edición.
- Desactivación.
- Reactivación.
- Manejo de conflictos de unicidad.
- Autorización conforme a las políticas definidas.

### Integration

Utilizar PostgreSQL real.

Probar:

- Creación persistida.
- Generación del identificador.
- Generación de la fecha de creación.
- Restricciones de persistencia.
- Unicidad de nombre conforme a la regla definida.
- Listado.
- Obtención por ID.
- Edición.
- Desactivación.
- Reactivación.
- Carga inicial del catálogo.
- Idempotencia de la carga inicial.
- Endpoints sin autenticación → 401.
- Endpoints sin autorización suficiente → 403, cuando corresponda.

No utilizar EF Core InMemory para sustituir las pruebas de integración con PostgreSQL.

Las pruebas deberán seguir los patrones actuales del proyecto y no duplicar innecesariamente la cobertura proporcionada por la infraestructura común.

---

## 19. Fuera de alcance

No implementar en esta iteración:

- Sesiones de caja.
- Apertura y cierre de caja.
- Arqueo de caja.
- Cálculo de saldos.
- Movimientos financieros.
- Registro de pagos.
- Registro de cobros.
- Ventas.
- Compras.
- Conciliación bancaria.
- Integración con IZIPAY.
- Integración con otras pasarelas de pago.
- Clasificación de medios de pago por categoría.
- Clasificación entre pagos físicos y digitales.
- Configuración de medios de pago por organización o tienda.
- Eliminación física de medios de pago.

---

## 20. Criterios de aceptación

1. Existe la entidad `MedioPago`.
2. Existe la tabla `medio_pago`.
3. La entidad contiene `id`, `nombre`, `activo` y `fecha_creacion`.
4. El catálogo es global.
5. La entidad no pertenece a una organización ni a una tienda.
6. Se puede crear un medio de pago.
7. Se puede obtener un medio de pago por ID.
8. Se puede listar el catálogo.
9. Se puede editar un medio de pago conforme a las reglas acordadas.
10. Se puede desactivar un medio de pago.
11. Se puede reactivar un medio de pago.
12. No se permite un nombre vacío.
13. Se aplica `Trim` al nombre antes de validar y persistir.
14. Se aplica la regla de unicidad acordada en la aplicación y en PostgreSQL.
15. El identificador se genera mediante PostgreSQL.
16. La fecha de creación se genera en el backend, se almacena en UTC y no puede modificarse.
17. Los medios de pago inactivos permanecen en el catálogo y no se eliminan físicamente.
18. Se cargan los 13 medios de pago iniciales.
19. La carga inicial es idempotente.
20. Los endpoints respetan las políticas de autenticación y autorización definidas.
21. Los errores siguen las convenciones existentes.
22. Las pruebas de dominio pasan.
23. Las pruebas de aplicación pasan.
24. Las pruebas de integración contra PostgreSQL real pasan.
25. El build termina sin errores ni advertencias.
26. Las pruebas existentes continúan pasando.
27. Las migraciones de desarrollo se aplican únicamente a `optica_test`.
28. La base de datos `optica` no se modifica.
29. No se implementan funcionalidades fuera de este SPEC.

---

## 21. Instrucciones de implementación

Antes de implementar:

1. Revisar los catálogos existentes, sus entidades, configuraciones EF Core, servicios, repositorios, controladores, DTOs y pruebas.
2. Revisar las políticas de autorización existentes, especialmente `Platform` y `Organizacion`.
3. Identificar las convenciones de nombres, tipos de datos, fechas, errores y rutas de la API.
4. Resolver o señalar las decisiones pendientes que afecten la implementación.
5. No inventar reglas de negocio que no estén definidas.
6. Implementar el módulo respetando la arquitectura existente.
7. Crear y aplicar las migraciones únicamente en `optica_test`.
8. Ejecutar las pruebas correspondientes y reportar los resultados reales.
9. Verificar que no se haya modificado la base de datos `optica`.
10. Informar los archivos creados o modificados y cualquier decisión que haya quedado pendiente.

**Fin del SPEC.**