# SPEC — TipoOperacion

## 1. Propósito

`TipoOperacion` representa un concepto utilizado para clasificar movimientos de ingreso o egreso de dinero en la plataforma Optica.

Es un catálogo global e independiente, reutilizable por los módulos que necesiten clasificar operaciones financieras.

El catálogo permitirá que el usuario seleccione primero el sentido de la operación —`INGRESO` o `EGRESO`— y después el tipo de operación correspondiente.

El catálogo no pertenece a una organización ni a una tienda.

---

## 2. Entidad

```text
TipoOperacion
├── id
├── nombre
├── sentido
├── activo
└── fecha_creacion
```

## 3. Relación con otros módulos

`TipoOperacion` es un catálogo global.

No tiene una relación de pertenencia con `Organizacion` ni con `Tienda`.

Los módulos consumidores podrán referenciar un tipo de operación mediante su identificador.

Relación futura propuesta:

```text
TipoOperacion 1 ─── N MovimientoFinanciero
```

La implementación de `MovimientoFinanciero` no forma parte de este SPEC.

No se crearán copias del catálogo por organización o tienda.

---

## 4. Sentido

El campo `sentido` indica si el tipo de operación corresponde a una entrada o salida de dinero.

Valores permitidos:

```text
INGRESO
EGRESO
```

Reglas:

- Todo tipo de operación debe tener un sentido válido.
- El sentido determina si el tipo puede utilizarse para clasificar un ingreso o un egreso.
- El backend debe validar el sentido; no debe confiar únicamente en el filtro enviado por el frontend.
- El sentido no representa el medio de pago ni reemplaza al catálogo `MedioPago`.

La representación técnica del campo deberá seguir las convenciones del proyecto. No se deberá introducir un catálogo adicional para el sentido sin una necesidad acordada.

---

## 5. Catálogo inicial

Se consideran los siguientes ejemplos de tipos de operación:

| Nombre | Sentido |
|---|---|
| COBRO DE DOCUMENTOS | INGRESO |
| OTROS INGRESOS | INGRESO |
| PAGO A PROVEEDOR | EGRESO |
| ALQUILER | EGRESO |
| ACCESORIOS OFICINA | EGRESO |
| SERVICIOS BÁSICOS | EGRESO |

Esta lista es una propuesta inicial basada en ejemplos conversados; no constituye todavía un catálogo definitivo aprobado.

No se deberán cargar automáticamente estos registros como catálogo inicial hasta que se confirme la lista final y sus sentidos.

---

## 6. Id

- Generado por PostgreSQL.
- No puede ser proporcionado por el cliente al crear el tipo de operación.
- No puede modificarse después de crear el registro.

---

## 7. Nombre

`nombre` representa el nombre del tipo de operación.

- Es obligatorio.
- No puede estar vacío después de aplicar `Trim`.
- Se almacena sin espacios externos.
- No se modifica automáticamente la capitalización del nombre.
- Debe respetar la regla de unicidad definida para el catálogo.

La validación deberá ejecutarse en el backend.

La regla exacta de unicidad deberá seguir las convenciones del catálogo `MedioPago` ya implementado, salvo que exista una razón explícita para diferenciarla.

---

## 8. Activo

`activo` indica si el tipo de operación está habilitado para nuevas operaciones.

- Un tipo activo puede seleccionarse para nuevas operaciones compatibles con su sentido.
- Un tipo inactivo no debe estar disponible para nuevas operaciones.
- La desactivación es lógica.
- No se elimina físicamente un tipo de operación mediante las operaciones normales.
- Los registros inactivos deben continuar disponibles para consultas administrativas e históricas.

La desactivación cambia:

```text
activo = false
```

La reactivación cambia:

```text
activo = true
```

Los tipos nuevos se crearán activos por defecto, siguiendo el comportamiento implementado en `MedioPago`, salvo decisión contraria.

---

## 9. FechaCreacion

- Se genera automáticamente en el backend.
- Se almacena en UTC.
- No puede ser proporcionada por el cliente al crear el registro.
- No puede modificarse después de crear el registro.

La implementación deberá seguir las convenciones de fechas y horas utilizadas en el proyecto.

---

## 10. Normalización

Antes de validar y persistir:

```text
nombre → Trim
```

No se deberá modificar automáticamente la capitalización del nombre.

No se deberá transformar el nombre a mayúsculas de manera automática salvo que se acuerde expresamente como regla del catálogo.

---

## 11. Unicidad

El catálogo no debe contener tipos de operación duplicados según la regla de unicidad definida.

La unicidad deberá protegerse:

1. En la lógica de aplicación.
2. En PostgreSQL mediante una restricción o índice único.

Se recomienda seguir el mismo criterio de `MedioPago`: unicidad global sin distinguir mayúsculas y minúsculas, incluyendo registros inactivos.

La implementación deberá revisar y reutilizar el patrón real existente en `MedioPago`.

---

## 12. Operaciones

### Crear

Crear un tipo de operación con nombre y sentido válidos.

El identificador y la fecha de creación serán generados por el sistema. El estado inicial será activo.

### Obtener por ID

Obtener un tipo de operación específico mediante su identificador.

### Listar

Obtener los tipos de operación del catálogo global.

El listado deberá permitir distinguir los registros activos de los inactivos.

Se propone admitir un filtro opcional `activo=true|false`; si no se proporciona, se devolverán todos los registros.

### Editar

Permite modificar los campos editables del tipo de operación.

No permite modificar:

```text
id
fecha_creacion
```

El nombre y el sentido deberán validarse antes de persistirse.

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

## 13. API

Ruta base:

```text
/api/tipos-operacion
```

### Crear

```http
POST /api/tipos-operacion
```

Crea un tipo de operación.

### Listar

```http
GET /api/tipos-operacion
```

Lista los tipos de operación del catálogo global.

Filtro opcional:

```http
GET /api/tipos-operacion?activo=true
GET /api/tipos-operacion?activo=false
```

Sin filtro, devuelve todos los registros.

### Obtener

```http
GET /api/tipos-operacion/{id}
```

Obtiene un tipo de operación por su identificador.

### Editar

```http
PUT /api/tipos-operacion/{id}
```

Actualiza los campos editables.

### Desactivar

```http
PATCH /api/tipos-operacion/{id}/desactivar
```

Desactiva un tipo de operación.

### Reactivar

```http
PATCH /api/tipos-operacion/{id}/reactivar
```

Reactiva un tipo de operación.

Las rutas propuestas deberán respetar las convenciones existentes en la API de Optica.

---

## 14. Autenticación y autorización

Los endpoints deberán integrarse con el sistema de autenticación y autorización existente en Optica.

Al tratarse de un catálogo global:

- No se debe asignar el tipo de operación a la organización del usuario.
- No se debe exigir `organizacion_id` para crear o consultar registros del catálogo.
- La administración del catálogo deberá respetar las políticas de autorización existentes.
- Se deberá revisar el patrón ya implementado en `MedioPago`: lectura autenticada y escritura mediante la política `Platform`, y reutilizarlo si continúa siendo la convención acordada.

No se deberán inventar nuevas políticas de autorización sin revisar la arquitectura existente.

---

## 15. Persistencia

Tabla:

```text
tipo_operacion
```

Columnas:

```text
id
nombre
sentido
activo
fecha_creacion
```

La implementación deberá:

- Definir la clave primaria.
- Configurar los campos obligatorios.
- Establecer la estrategia de generación del identificador.
- Validar los valores permitidos de `sentido`.
- Aplicar la regla de unicidad acordada.
- Evitar relaciones de pertenencia con organización o tienda.

Los tipos concretos de las columnas y la representación de `sentido` deberán seguir las convenciones del proyecto.

---

## 16. DTOs

### CrearTipoOperacionDto

Debe contener únicamente los datos que el cliente puede proporcionar:

```text
nombre
sentido
```

El cliente no debe proporcionar:

```text
id
activo
fecha_creacion
```

El estado inicial será asignado por el sistema.

### EditarTipoOperacionDto

Debe contener los campos editables:

```text
nombre
sentido
```

No debe contener:

```text
id
activo
fecha_creacion
```

### TipoOperacionDto

Debe devolver:

```text
id
nombre
sentido
activo
fecha_creacion
```

Los tipos y convenciones de nombres de los DTOs deberán seguir el estilo actual de la API.

---

## 17. Errores

### Tipo de operación inexistente

```text
404 Not Found
```

### Nombre inválido o sentido no permitido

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

Los errores deberán integrarse con el middleware existente.

No deben exponerse excepciones internas, consultas SQL ni detalles de PostgreSQL.

Cuando la API disponga de códigos de error estables, deberán reutilizarse para que el frontend pueda identificar las situaciones sin analizar mensajes de texto.

---

## 18. Arquitectura

La implementación deberá respetar la arquitectura de Clean Architecture existente.

Antes de implementar, revisar el módulo `MedioPago` y reutilizar sus convenciones siempre que corresponda.

### Domain

Contendrá:

```text
TipoOperacion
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
ITipoOperacionRepository
TipoOperacionService
DTOs
validaciones
casos de uso
```

Los nombres concretos deberán adaptarse a las convenciones del proyecto.

### Infrastructure

Contendrá:

```text
TipoOperacionConfiguration
TipoOperacionRepository
configuración de persistencia
índices y restricciones
migración
```

### API

Contendrá:

```text
TiposOperacionController
```

O el mecanismo equivalente utilizado por los módulos existentes.

El controlador deberá permanecer delgado y reutilizar la autenticación, autorización y gestión de errores existentes.

No se deberá introducir lógica de Caja o MovimientoFinanciero dentro de este módulo.

---

## 19. Tests

### Domain

Probar:

- Creación de un tipo de operación válido.
- Nombre obligatorio.
- Rechazo de nombre vacío.
- Rechazo de nombre compuesto únicamente por espacios.
- Normalización de espacios externos.
- Sentido obligatorio y válido.
- Rechazo de sentidos no permitidos.
- Estado inicial activo.
- Fecha de creación.
- Desactivación.
- Reactivación.

### Application

Probar:

- Creación de un tipo de operación.
- Nombre inválido.
- Sentido inválido.
- Nombre duplicado.
- Obtención por ID.
- Tipo de operación inexistente.
- Listado de tipos de operación.
- Filtro de estado.
- Edición.
- Cambio de sentido.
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
- Validación del sentido.
- Unicidad global conforme a la regla definida.
- Listado.
- Obtención por ID.
- Edición.
- Desactivación.
- Reactivación.
- Endpoints sin autenticación → 401.
- Endpoints sin autorización suficiente → 403, cuando corresponda.

No utilizar EF Core InMemory para sustituir las pruebas de integración con PostgreSQL.

Las pruebas deberán seguir los patrones actuales del proyecto y no duplicar innecesariamente la cobertura proporcionada por la infraestructura común.

---

## 20. Fuera de alcance

No implementar en esta iteración:

- Sesiones de caja.
- Apertura y cierre de caja.
- Movimientos financieros.
- Registro de ingresos o egresos.
- Ventas.
- Compras.
- Cuentas por cobrar.
- Cuentas por pagar.
- Integraciones con pasarelas de pago.
- Clasificación contable.
- Configuración de tipos de operación por organización o tienda.
- Eliminación física de tipos de operación.
- Automatización de movimientos derivados de operaciones comerciales.

---

## 21. Criterios de aceptación

1. Existe la entidad `TipoOperacion`.
2. Existe la tabla `tipo_operacion`.
3. La entidad contiene `id`, `nombre`, `sentido`, `activo` y `fecha_creacion`.
4. El catálogo es global.
5. La entidad no pertenece a una organización ni a una tienda.
6. Se puede crear un tipo de operación.
7. Se puede obtener un tipo de operación por ID.
8. Se puede listar el catálogo.
9. Se puede filtrar por estado activo o inactivo.
10. Se puede editar un tipo de operación conforme a las reglas acordadas.
11. Se puede desactivar un tipo de operación.
12. Se puede reactivar un tipo de operación.
13. No se permite un nombre vacío.
14. Se aplica `Trim` al nombre antes de validar y persistir.
15. El sentido solo admite `INGRESO` o `EGRESO`.
16. La unicidad se protege en la aplicación y en PostgreSQL.
17. El identificador se genera mediante PostgreSQL.
18. La fecha de creación se genera automáticamente, se almacena en UTC y no puede modificarse.
19. Los tipos inactivos permanecen en el catálogo y no se eliminan físicamente.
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

## 22. Instrucciones de implementación

Antes de implementar:

1. Revisar `docs/specs/tipo-operacion.md` y confirmar las decisiones pendientes sobre el catálogo inicial.
2. Revisar el módulo `MedioPago` y reutilizar sus convenciones de entidad, servicio, repositorio, DTOs, API, autorización, errores, seeder y pruebas.
3. Revisar las políticas de autorización existentes, especialmente `Platform` y `Organizacion`.
4. Identificar las convenciones de nombres, tipos de datos, fechas, rutas y errores del proyecto.
5. No inventar reglas de negocio que no estén definidas.
6. No cargar los ejemplos de la sección 5 como catálogo inicial hasta que se confirme la lista final y sus sentidos.
7. Implementar el módulo respetando la arquitectura existente.
8. Crear y aplicar las migraciones únicamente en `optica_test`.
9. Ejecutar las pruebas correspondientes y reportar los resultados reales.
10. Verificar que no se haya modificado la base de datos `optica`.
11. Informar los archivos creados o modificados y cualquier decisión que haya quedado pendiente.

**Fin del SPEC.**
