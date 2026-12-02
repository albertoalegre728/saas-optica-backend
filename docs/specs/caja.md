# SPEC — Caja

**Ruta:** `docs/specs/caja.md`  
**Estado:** Borrador funcional; decisiones pendientes explícitas.

> **Nota de implementación (2026-10-28).** Implementados el modelo, la apertura y la consulta/listado. El cierre con resumen **no se implementó** porque siguen bloqueados el origen de importes, el significado de `monto` y los permisos (§27). No se expone endpoint de cierre. Migración `20261028160215_AddSesionCaja`, aplicada únicamente en `optica_test`. Detalles en `docs/analisis/caja.md`.

## 1. Propósito

El módulo Caja administra sesiones de trabajo de caja por tienda, desde su apertura hasta su cierre, y conserva un resumen histórico de los importes por medio de pago al cierre.

Una `SesionCaja` representa un turno de caja. `CierreCajaDetalle` registra el resumen histórico por medio de pago de una sesión cerrada.

El módulo debe respetar el aislamiento multi-tenant, las relaciones con Tienda, Trabajador y Usuario, y las convenciones existentes de Optica.

No implementa ventas, compras ni el registro de movimientos financieros. La generación automática de importes de cierre dependerá de un origen financiero definido; no se inventará un origen de datos.

---

## 2. Entidades

```text
SesionCaja
├── id
├── tienda_id
├── fecha_apertura
├── fecha_cierre
├── efectivo_apertura
├── efectivo_contado
├── trabajador_id
├── usuario_apertura_id
├── usuario_cierre_id
└── observacion

CierreCajaDetalle
├── id
├── sesion_caja_id
├── medio_pago_id
└── monto
```

El estado de una sesión se deriva de `fecha_cierre`: abierta cuando es `null`, cerrada cuando tiene valor. **Pendiente:** confirmar si se requiere además un campo persistido `estado_caja`; no agregarlo sin aprobación.

---

## 3. Relaciones

```text
Tienda 1 ─── N SesionCaja
Trabajador 1 ─── N SesionCaja
Usuario 1 ─── N SesionCaja (usuario_apertura_id)
Usuario 1 ─── N SesionCaja (usuario_cierre_id, nullable)
SesionCaja 1 ─── N CierreCajaDetalle
MedioPago 1 ─── N CierreCajaDetalle
```

- `tienda_id` identifica la tienda a la que pertenece la sesión.
- `trabajador_id` identifica al trabajador responsable.
- `usuario_apertura_id` identifica al usuario que realizó la apertura.
- `usuario_cierre_id` identifica al usuario que realizó el cierre.
- `medio_pago_id` referencia el catálogo **global** `medio_pago` ya implementado; no se crean medios de pago en este módulo.
- Revisar las entidades y claves existentes antes de implementar relaciones; no asumir que trabajador y usuario son equivalentes.
- No se modifica la tienda de una sesión existente.

---

## 4. Id

Para ambas entidades:

- Generado por PostgreSQL siguiendo la convención del proyecto.
- No puede ser proporcionado por el cliente al crear.
- No puede modificarse.

---

## 5. TiendaId

- Obligatorio para `SesionCaja`.
- Debe referenciar una tienda existente.
- La tienda debe pertenecer a la organización autorizada del contexto autenticado.
- La asignación y el acceso a tiendas deben seguir los controles existentes (`IUsuarioContext`, `UsuarioTienda` y políticas aplicables).
- Inmutable después de abrir la sesión.
- No se permite abrir simultáneamente más de una sesión de caja en la misma tienda.

La regla de unicidad de sesión abierta debe protegerse en PostgreSQL, además de la validación de aplicación, para cubrir solicitudes concurrentes. Propuesta técnica: índice único parcial por `tienda_id` donde `fecha_cierre IS NULL`, **si se confirma que ese campo es la fuente de verdad del estado**.

---

## 6. FechaApertura

- Obligatoria.
- Representa la fecha y hora real de apertura.
- Se genera en el backend en UTC, conforme a las convenciones existentes.
- No se acepta una fecha arbitraria enviada por el cliente.
- No se modifica después de crear la sesión.

---

## 7. FechaCierre

- Nula mientras la sesión está abierta.
- Se establece una sola vez durante la operación de cierre.
- Se genera en el backend en UTC.
- No debe ser anterior a `fecha_apertura`.
- No puede editarse libremente mediante un CRUD genérico.
- Una sesión cerrada no puede cerrarse de nuevo.

**Pendiente:** definir si se permitirá reapertura o corrección excepcional; no implementar ninguna de las dos en esta iteración sin aprobación.

---

## 8. EfectivoApertura

- Obligatorio al abrir la sesión.
- Representa el efectivo físico inicial.
- Valor monetario decimal exacto, nunca `float` o `double`.
- No se modifica después de la apertura.

**Pendiente:** confirmar si se permite un importe cero, si se prohíben negativos y la precisión/escala monetaria; revisar las convenciones existentes antes de fijarlas.

---

## 9. EfectivoContado

- Representa el efectivo físico que el trabajador declara haber contado al cierre.
- Se almacena en `SesionCaja`, no en `CierreCajaDetalle`.
- Es nulo mientras no exista conteo de cierre.
- Es distinto del efectivo esperado calculado desde las operaciones.
- No se debe sustituir por el importe del detalle correspondiente al medio de pago EFECTIVO.

**Pendiente:** confirmar si el conteo será obligatorio para cerrar, si se permite cero y si se admiten importes negativos (recomendación: no, sujeta a aprobación).

---

## 10. TrabajadorId

- Identifica al trabajador responsable de la sesión.
- Debe referenciar un trabajador existente y válido en el ámbito de la tienda/organización, conforme al modelo actual.
- Su elegibilidad y las reglas de actividad deben verificarse contra el módulo Trabajador existente.

**Pendiente:** confirmar si solo el trabajador responsable puede cerrar o si puede hacerlo otro usuario autorizado.

---

## 11. UsuarioAperturaId y UsuarioCierreId

- Identifican a los usuarios del sistema que ejecutaron las acciones.
- Deben obtenerse del contexto autenticado; no confiar en identificadores suministrados libremente por el frontend.
- `usuario_apertura_id` es obligatorio al abrir.
- `usuario_cierre_id` es nulo hasta cerrar y se establece en el cierre.
- No deben modificarse después de registrarse.

**Pendiente:** concretar políticas/roles autorizados para apertura y cierre, reutilizando las políticas existentes; no inventar permisos.

---

## 12. Observacion

- Campo de texto para anotaciones de la sesión.
- Opcional; aplicar `Trim` y convertir vacío en `null`, si coincide con las convenciones existentes.

**Pendiente:** decidir si puede editarse durante la sesión y/o después del cierre. No permitir edición histórica indiscriminada.

---

## 13. CierreCajaDetalle

Cada registro representa el importe histórico de **un medio de pago** para una sesión al momento de su cierre.

- `sesion_caja_id`: obligatorio; FK a `SesionCaja`.
- `medio_pago_id`: obligatorio; FK al catálogo global `MedioPago`.
- `monto`: valor decimal exacto del resumen correspondiente al medio de pago.
- Los detalles se generan como parte del cierre, no como operaciones financieras independientes.
- No se eliminan ni modifican libremente después del cierre.
- No deben duplicarse detalles del mismo medio de pago en una sesión; propuesta: índice único (`sesion_caja_id`, `medio_pago_id`), sujeto a confirmación de que el resumen es agregado por medio.
- Los registros históricos deben permanecer asociados a los medios de pago aunque posteriormente se desactiven.

**Pendiente crítico:** definir si `monto` significa total neto, total de ingresos, total de cobros u otra magnitud; cómo se tratan devoluciones, egresos, anulaciones, pagos mixtos y pagos a crédito. No implementar cálculos sin estas reglas.

---

## 14. Apertura de sesión

La operación de apertura debe:

1. Autenticar y autorizar al usuario en el ámbito de la tienda.
2. Verificar que la tienda exista y sea accesible.
3. Validar al trabajador responsable conforme a las reglas existentes.
4. Verificar que no exista otra sesión abierta para la misma tienda.
5. Registrar fecha de apertura, efectivo inicial y usuario de apertura.
6. Persistir atómicamente y proteger la unicidad bajo concurrencia.

Si dos solicitudes concurrentes intentan abrir caja para una misma tienda, solo una puede completarse.

Una tienda puede conservar múltiples sesiones históricas cerradas.

---

## 15. Cierre de sesión

La operación de cierre debe:

1. Verificar que la sesión exista y pertenezca al ámbito autorizado.
2. Verificar que siga abierta.
3. Validar los datos de cierre acordados, incluido `efectivo_contado` si se establece como obligatorio.
4. Obtener los importes por medio de pago desde el origen financiero definido.
5. Registrar los `CierreCajaDetalle` y la fecha/usuario de cierre en una **misma transacción**.
6. Garantizar que no se incluyan movimientos posteriores al cierre ni se omitan movimientos confirmados antes de él, mediante una estrategia de concurrencia consistente con el módulo financiero.
7. Evitar cierres duplicados y detalles parciales.

**Bloqueo de implementación:** hasta definir el módulo/origen de movimientos financieros y las reglas de agregación, **no generar importes ficticios ni un resumen artificial**. Puede implementarse la apertura y el modelo persistente; la funcionalidad de cierre con resumen deberá esperar la definición de su fuente o una decisión explícita de alcance parcial.

---

## 16. Saldo esperado y diferencia de efectivo

Conceptualmente:

```text
Efectivo esperado = efectivo_apertura
                  + ingresos reales en efectivo
                  - egresos reales en efectivo

Diferencia = efectivo_contado - efectivo esperado
```

La fórmula es orientativa: los tipos de movimiento incluidos deben definirse en el SPEC financiero correspondiente.

- `efectivo_contado` es un dato físico declarado.
- El saldo esperado se deriva de los movimientos válidos asociados a la sesión.
- La diferencia no requiere una columna persistida en esta iteración.
- Los pagos por tarjeta, transferencia, Yape o Plin no se suman al efectivo físico.
- No se debe asumir que todo movimiento de venta representa dinero ingresado.

---

## 17. Operaciones

**Abrir:** crear una nueva sesión abierta para una tienda.

**Obtener por ID:** consultar una sesión accesible, con su detalle de cierre si existe.

**Listar:** consultar sesiones de tiendas autorizadas, con filtros de tienda y estado/fechas sujetos a las convenciones del proyecto.

**Cerrar:** cerrar una sesión abierta y congelar el resumen histórico por medio de pago, cuando esté definido el origen de datos.

**Editar:** no se habilita una edición genérica de campos críticos de apertura, cierre, responsable o detalle histórico. Cualquier edición administrativa deberá definirse explícitamente.

**Eliminar:** no se implementa eliminación física ni lógica de sesiones en esta iteración.

---

## 18. API

Rutas propuestas, sujetas a la convención actual de la API:

```http
POST /api/sesiones-caja
GET /api/sesiones-caja
GET /api/sesiones-caja/{id}
POST /api/sesiones-caja/{id}/cerrar
```

- `POST` crea/abre una sesión.
- `GET` lista únicamente sesiones de tiendas autorizadas.
- `GET /{id}` devuelve sesión y, si corresponde, detalles históricos.
- `POST /{id}/cerrar` ejecuta la transición de estado, no un `PUT` genérico.
- No exponer endpoints de creación, modificación o eliminación libre de `CierreCajaDetalle`.

**Pendiente:** filtros exactos, paginación, autorización por operación y contrato de cierre. No exponer un endpoint de cierre que aparenta funcionar si el cálculo financiero no está implementado.

---

## 19. Autenticación

Todos los endpoints requieren autenticación válida.

- Derivar organización y usuario del contexto autenticado.
- Validar el acceso a la tienda conforme a `IUsuarioContext`, `UsuarioTienda` y las políticas existentes.
- No confiar en `tienda_id` por sí solo como autorización.
- No permitir acceso a sesiones de otra organización ni de tiendas no autorizadas.
- Para consultas por ID fuera del ámbito permitido, utilizar la convención de ocultamiento de recursos del proyecto (habitualmente `404 Not Found`).

**Pendiente:** determinar permisos de apertura, cierre y lectura según roles y políticas reales.

---

## 20. Aislamiento por Organización y Tienda

Las sesiones deben estar limitadas al ámbito organizacional y a las tiendas autorizadas del usuario.

Conceptualmente:

```text
sesion.tienda.organizacion_id == contexto.organizacion_id
AND sesion.tienda_id pertenece a tiendas autorizadas
```

El modelo exacto de pertenencia y acceso debe verificarse contra las entidades existentes.

Los detalles de cierre solo se consultan a través de una sesión previamente autorizada.

No revelar la existencia de sesiones de otra organización.

---

## 21. Persistencia

Tablas propuestas:

```text
sesion_caja
cierre_caja_detalle
```

Columnas:

```text
sesion_caja:
  id
  tienda_id
  fecha_apertura
  fecha_cierre
  efectivo_apertura
  efectivo_contado
  trabajador_id
  usuario_apertura_id
  usuario_cierre_id
  observacion

cierre_caja_detalle:
  id
  sesion_caja_id
  medio_pago_id
  monto
```

Requisitos:

- FKs hacia entidades existentes, verificando sus nombres y tipos reales.
- Índices adecuados para tienda y fechas.
- Protección en base de datos de una sola sesión abierta por tienda.
- Restricción de unicidad del detalle por sesión y medio de pago, si se confirma el resumen agregado.
- Importes monetarios con precisión decimal apropiada, consistente con el proyecto.
- Evitar borrado en cascada que destruya históricos de cierre.
- Migrations EF Core solo en `optica_test` durante desarrollo y pruebas.
- **Nunca modificar `optica`** en esta tarea.

---

## 22. DTOs

### AbrirSesionCajaDto

Propuesta:

```text
tienda_id
trabajador_id
efectivo_apertura
observacion
```

No recibe `id`, fechas ni usuario de apertura.

### CerrarSesionCajaDto

Propuesta provisional:

```text
efectivo_contado
```

**Pendiente:** obligatoriedad del efectivo contado y origen automático del resumen; no aceptar importes de detalle manipulables por el cliente salvo decisión explícita.

### SesionCajaDto

```text
id
tienda_id
fecha_apertura
fecha_cierre
efectivo_apertura
efectivo_contado
trabajador_id
usuario_apertura_id
usuario_cierre_id
observacion
```

### CierreCajaDetalleDto

```text
id
sesion_caja_id
medio_pago_id
monto
```

La respuesta de detalle de sesión podrá incluir una colección de detalles de cierre cuando existan.

---

## 23. Errores

- Sesión inexistente o fuera del ámbito autorizado: `404 Not Found`.
- Tienda/trabajador inexistente: `404 Not Found`, conforme a las convenciones existentes.
- Datos inválidos: `400 Bad Request`.
- Ya existe una sesión abierta en la tienda: `409 Conflict`.
- Intento de cerrar una sesión ya cerrada: `409 Conflict`.
- Conflicto concurrente de apertura/cierre: `409 Conflict`, según el tipo de conflicto.
- Sin autenticación: `401 Unauthorized`.
- Sin permisos suficientes: `403 Forbidden` cuando corresponda.

Reutilizar middleware y códigos de error estables existentes. No exponer excepciones internas ni detalles SQL/PostgreSQL.

---

## 24. Arquitectura

**Domain**

```text
SesionCaja
CierreCajaDetalle
```

Reglas de estado, inmutabilidad y validaciones propias. Sin dependencias de HTTP, JWT, EF Core ni PostgreSQL.

**Application**

Contratos de repositorio, DTOs, servicios/casos de uso de apertura, consulta y cierre; interfaces necesarias para consultar el origen financiero cuando exista. No introducir cálculos financieros sin especificación.

**Infrastructure**

Configuraciones EF Core, relaciones, índices, repositorios, migraciones y control transaccional según los patrones existentes.

**API**

Controlador o endpoints siguiendo las convenciones actuales. Controladores delgados, autorización y middleware de errores existente.

---

## 25. Tests

### Domain

- Apertura válida.
- Fecha de cierre nula al abrir.
- Transición de abierta a cerrada.
- Rechazo de segundo cierre.
- Inmutabilidad de campos críticos.
- Validaciones de importes según las reglas aprobadas.

### Application

- Apertura en tienda autorizada.
- Rechazo de apertura en tienda no autorizada.
- Trabajador inválido o no elegible según reglas existentes.
- Rechazo de segunda sesión abierta.
- Consulta por ID y listado con filtros autorizados.
- Rechazo de cierre duplicado.
- Cierre y resumen solo cuando esté definido el origen financiero.

### Integration

Usar PostgreSQL real (`optica_test`), nunca EF Core InMemory como sustituto.

- Persistencia de apertura.
- FKs y restricciones.
- Dos aperturas concurrentes en la misma tienda: exactamente una tiene éxito.
- Aperturas simultáneas en tiendas distintas cuando estén autorizadas.
- Aislamiento organizacional y por tienda.
- Lectura de sesiones y detalles autorizados.
- Cierre transaccional y ausencia de detalles parciales cuando la funcionalidad esté definida.
- Unicidad de detalle por medio de pago si se confirma.
- Sin JWT → 401; JWT inválido → 401; permisos insuficientes → 403 según política.

Verificar build y suites existentes; reportar resultados reales, sin afirmar pruebas no ejecutadas.

---

## 26. Fuera de alcance

- CRUD de `MedioPago` (ya implementado en SPEC independiente).
- Registro de `MovimientoFinanciero`.
- Ventas, compras, cobros, devoluciones y pagos a crédito.
- Conciliación bancaria y liquidación de pasarelas.
- Denominaciones de billetes/monedas y arqueo detallado.
- Reapertura, corrección y eliminación de cierres históricos.
- Múltiples sesiones abiertas simultáneamente por tienda.
- Reportes PDF, exportaciones y dashboards.
- Modificaciones a `optica`.

---

## 27. Decisiones pendientes que bloquean parte de la implementación

1. **Origen de los importes:** ¿qué entidad/operaciones alimentarán `CierreCajaDetalle` y cómo se asociarán a la sesión?
2. **Significado de `monto`:** ¿importe neto o bruto por medio de pago? ¿Cómo afectan ingresos, egresos, devoluciones y pagos mixtos?
3. **Efectivo contado:** ¿obligatorio al cerrar? ¿Se admiten importes cero? ¿Cómo se tratan diferencias?
4. **Permisos:** ¿quién puede abrir y cerrar: trabajador responsable, administrador autorizado u otros roles?
5. **Estado:** ¿se deriva de `fecha_cierre` o se necesita `estado_caja` explícito?
6. **Validación de importes:** reglas de no negatividad, moneda y precisión/escala.
7. **Observación:** ¿puede editarse y en qué momentos?
8. **Cierre sin movimientos:** ¿se genera detalle EFECTIVO con cero, solo apertura, ningún detalle o alguna otra representación?
9. **Concurrencia de movimientos:** estrategia exacta de bloqueo/corte temporal con el futuro módulo financiero.
10. **Histórico:** reglas excepcionales de corrección o reapertura, fuera de alcance actual.

No resolver estos puntos por inferencia. Si impiden implementar una operación, detener esa parte e informar el bloqueo.

---

## 28. Criterios de aceptación

1. Existen `SesionCaja` y `CierreCajaDetalle` con los campos acordados.
2. Las tablas tienen FKs válidas y respetan las entidades existentes.
3. Una sesión pertenece a una tienda.
4. Solo existe una sesión abierta por tienda, incluso bajo concurrencia.
5. Se registran apertura, usuario y efectivo inicial.
6. Las sesiones abiertas tienen `fecha_cierre = null`.
7. Las consultas respetan aislamiento por organización y autorización por tienda.
8. `CierreCajaDetalle` referencia `MedioPago` global sin duplicarlo.
9. `efectivo_contado` pertenece a `SesionCaja`.
10. Los importes del cierre no se inventan ni se aceptan como históricos sin reglas de origen aprobadas.
11. Cuando el cierre esté habilitado, fecha, usuario y detalles se persisten atómicamente.
12. Una sesión cerrada no puede cerrarse de nuevo.
13. No existe CRUD libre que altere históricos de cierre.
14. Errores y autorización siguen convenciones existentes.
15. Las pruebas aplicables de Domain, Application e Integration pasan.
16. El build termina sin errores ni advertencias.
17. Las migraciones de desarrollo solo se aplican a `optica_test`.
18. `optica` permanece intacta.
19. Las decisiones pendientes se informan y no se implementan como reglas inventadas.

---

## 29. Instrucciones de implementación

1. Revisar las entidades y relaciones reales de Tienda, Trabajador, Usuario y MedioPago.
2. Revisar políticas, `IUsuarioContext`, `UsuarioTienda`, servicios, repositorios, DTOs y controladores existentes.
3. Confirmar las decisiones pendientes que bloquean el cierre antes de implementarlo.
4. Respetar Clean Architecture y las convenciones de errores, nombres, fechas y pruebas.
5. No introducir `MovimientoFinanciero` ni cálculos de cierre por cuenta propia.
6. Implementar únicamente operaciones cuya semántica esté definida; informar cualquier implementación parcial.
7. Crear migraciones EF Core y aplicarlas solo a `optica_test`.
8. Ejecutar build, tests de dominio, aplicación e integración y reportar resultados verificables.
9. No modificar la base `optica`.

**Fin del SPEC.**
