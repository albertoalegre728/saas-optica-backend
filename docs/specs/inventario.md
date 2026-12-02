# SPEC --- Inventario, Movimientos y Kardex

> **Nota de implementación (2026-10-24).** Módulo implementado para ingresos, salidas, transferencias y saldo por producto/ubicación. Decisiones y contrato real en `docs/analisis/inventario.md`. Migración `20261024163005_AddInventarioMovimientos`, aplicada únicamente en `optica_test`. La actualización de stock usa transacción y `UPDATE` condicional atómico; las salidas sin stock devuelven `409`.

## 1. Propósito

Definir el registro y control del stock por producto y ubicación física
para Optica. El módulo mantiene el saldo actual y un historial de
movimientos para consultar el Kardex y generar reportes.

La primera versión contempla únicamente tres operaciones: **ingresos,
salidas y transferencias**. No implementa Compras, Ventas, ajustes,
reservas, valoración contable ni anulación de movimientos como
operaciones independientes. Los futuros módulos comerciales deberán
invocar los casos de uso de Inventario; no deben modificar directamente
los saldos.

Esta SPEC define las reglas acordadas. Los tipos concretos de
identificadores, nombres exactos de columnas, convenciones de DTO,
formato de errores, rutas y patrones de repositorio deben contrastarse
con el código existente antes de implementar. No introducir patrones
arquitectónicos nuevos solo para este módulo.

## 2. Alcance

Incluye: - Registrar y confirmar ingresos. - Registrar y confirmar
salidas. - Registrar y confirmar transferencias inmediatas entre
ubicaciones, incluso entre tiendas de la misma organización. - Mantener
el saldo por producto y ubicación. - Consultar movimientos y líneas para
trazabilidad y Kardex. - Registrar causa, trabajador responsable y
usuario autenticado. - Conservar `precio_compra` y `precio_venta` como
datos históricos del detalle. - Generar los datos necesarios para
informes, incluyendo tienda y ubicación de origen/destino.

Fuera del alcance inicial: - Módulos de Compras y Ventas y sus reglas
comerciales. - Ajustes de inventario como operación separada. -
Anulación, reversión automática, edición o eliminación de movimientos
confirmados. - Borradores y confirmación posterior. - Reservas de
stock. - Valoración de inventario por costo promedio o PEPS. - Lotes,
series, vencimientos y tránsito de mercancía en dos pasos. - Cierres
contables, saldos periódicos, outbox y particionado.

## 3. Entidades

### 3.1 Movimiento (cabecera)

``` text
Movimiento
├── id
├── organizacion_id
├── fecha_hora
├── tipo_movimiento
├── causa_id
├── trabajador_id
├── usuario_id
├── documento_origen_tipo
├── documento_origen_id
└── observacion
```

  -----------------------------------------------------------------------
  Campo                               Regla
  ----------------------------------- -----------------------------------
  `id`                                Identificador de la operación. Tipo
                                      según las convenciones y relaciones
                                      reales del proyecto.

  `organizacion_id`                   Organización propietaria; se
                                      obtiene del contexto autenticado,
                                      no se confía en un valor arbitrario
                                      del cliente.

  `fecha_hora`                        Instante del registro en UTC,
                                      siguiendo la convención de fechas
                                      del proyecto.

  `tipo_movimiento`                   Solo `INGRESO`, `SALIDA` o
                                      `TRANSFERENCIA`. Puede
                                      representarse mediante enum en .NET
                                      y el mecanismo de persistencia
                                      existente.

  `causa_id`                          FK al catálogo global
                                      `CausaMovimiento` ya implementado.

  `trabajador_id`                     Obligatorio; trabajador responsable
                                      operacional del movimiento.

  `usuario_id`                        Usuario autenticado que ejecuta el
                                      registro; se obtiene del contexto
                                      autenticado.

  `documento_origen_tipo`             Referencia opcional al tipo de
                                      documento que origina la operación,
                                      por ejemplo `VENTA` o `COMPRA`. No
                                      es lo mismo que `tipo_movimiento`.

  `documento_origen_id`               Identificador opcional del
                                      documento de origen.

  `observacion`                       Observación opcional según las
                                      convenciones del proyecto.
  -----------------------------------------------------------------------

`documento_origen_tipo` y `documento_origen_id` se tratan como pareja:
ambos nulos para un movimiento sin documento de origen; si se
proporciona uno, deben proporcionarse ambos. La referencia genérica no
crea por sí sola una FK hacia tablas comerciales distintas. La
validación de existencia, organización e idempotencia se definirá con la
integración de cada módulo de origen.

No incluir `tienda_id`, `ubicacion_origen_id` ni `ubicacion_destino_id`
en la cabecera solo para presentación. Las ubicaciones se determinan a
partir de los detalles.

### 3.2 MovimientoDetalle (detalle unificado)

``` text
MovimientoDetalle
├── id
├── movimiento_id
├── producto_id
├── ubicacion_id
├── sentido
├── cantidad
├── precio_compra
└── precio_venta
```

  -----------------------------------------------------------------------
  Campo                               Regla
  ----------------------------------- -----------------------------------
  `id`                                Identificador de la línea, según
                                      las convenciones del proyecto.

  `movimiento_id`                     FK obligatoria a `Movimiento`.

  `producto_id`                       Producto afectado. Debe existir y
                                      pertenecer al ámbito de la
                                      organización conforme al modelo
                                      real de Producto.

  `ubicacion_id`                      FK a `UbicacionInventario`;
                                      representa la ubicación cuyo stock
                                      afecta esta línea.

  `sentido`                           Solo `ENTRADA` o `SALIDA`.

  `cantidad`                          Entero estrictamente mayor que
                                      cero. La cantidad se almacena
                                      positiva; el sentido determina si
                                      suma o resta stock.

  `precio_compra`                     Precio histórico del detalle; no
                                      actualiza el precio comercial del
                                      producto.

  `precio_venta`                      Precio histórico del detalle; no
                                      actualiza el precio comercial del
                                      producto.
  -----------------------------------------------------------------------

Los dos campos de precio forman parte del detalle para todos los tipos
de movimiento. Su tipo numérico, precisión, escala, nulabilidad y
valores por defecto deben seguir las convenciones reales del proyecto y
revisarse antes de migrar; no introducir `float`. No inferir una
política de valoración contable a partir de estos campos.

### 3.3 Inventario (saldo actual)

La entidad de saldo mantiene la cantidad actual de cada producto por
ubicación. La clave lógica única debe ser la combinación de
`ubicacion_id` y `producto_id` dentro de la organización
correspondiente. No duplicar `tienda_id` si la tienda se obtiene
mediante `UbicacionInventario`.

El nombre real de la tabla y los campos de saldo deben adaptarse a las
convenciones existentes. El módulo de Inventario es el único responsable
de modificar esos saldos mediante sus casos de uso.

## 4. Relaciones

-   `CausaMovimiento 1 ─── N Movimiento`.
-   `Movimiento 1 ─── N MovimientoDetalle`.
-   `Producto 1 ─── N MovimientoDetalle`.
-   `UbicacionInventario 1 ─── N MovimientoDetalle`.
-   `UbicacionInventario` pertenece a una tienda; la tienda pertenece a
    una organización según el modelo existente.
-   `MovimientoDetalle` no guarda `tienda_id`: la tienda se obtiene a
    través de `ubicacion_id`.

Las relaciones y restricciones FK deben utilizar los identificadores y
nombres reales de las entidades existentes.

## 5. Tipos de movimiento y estructura de líneas

### 5.1 Ingreso

-   Cada producto ingresado genera una línea con sentido `ENTRADA`.
-   Todos los detalles de un ingreso deben corresponder a la misma
    ubicación.
-   La ubicación determina la tienda donde se incrementa el stock.
-   El inventario inicial se registra como un ingreso cuya causa sea la
    correspondiente a inventario inicial. No se impondrá una restricción
    que impida repetir esa causa; su uso es responsabilidad del usuario
    y queda trazado.

### 5.2 Salida

-   Cada producto retirado genera una línea con sentido `SALIDA`.
-   Todos los detalles de una salida deben corresponder a la misma
    ubicación.
-   La ubicación determina la tienda desde la que se descuenta el stock.
-   No se permite que la salida produzca stock negativo.

### 5.3 Transferencia

-   Una transferencia se registra con una sola cabecera `Movimiento`.
-   Cada producto transferido genera dos detalles asociados a esa
    cabecera: una línea `SALIDA` en la ubicación de origen y una línea
    `ENTRADA` en la ubicación de destino.
-   Las cantidades de salida y entrada de cada producto deben coincidir.
-   La transferencia puede ser entre ubicaciones de la misma tienda o
    entre tiendas diferentes, siempre dentro de la misma organización.
-   La operación actualiza ambos saldos en una única transacción.
-   No se implementa tránsito ni recepción en dos pasos en esta versión.

La interfaz o reporte puede mostrar una sola línea por producto
transferido. La representación física de dos detalles corresponde a los
dos efectos sobre el stock.

## 6. Reglas de negocio

1.  Solo se admiten ingresos, salidas y transferencias.
2.  Toda operación se registra y confirma en una sola operación; no
    existen borradores en el alcance inicial.
3.  `trabajador_id` es obligatorio y representa un único responsable por
    movimiento.
4.  `usuario_id` identifica al usuario autenticado que registra la
    operación; no sustituye al trabajador responsable.
5.  `causa_id` debe referenciar una causa existente y activa para nuevos
    movimientos. La validación se realiza contra el catálogo
    `CausaMovimiento` existente.
6.  Las cantidades deben ser enteros positivos.
7.  No se permite stock negativo.
8.  Un movimiento no modifica el precio comercial actual del producto.
9.  Los movimientos confirmados no se editan ni eliminan mediante
    operaciones ordinarias.
10. No existe endpoint de anulación ni de reversión automática en la
    primera versión.
11. El ingreso inicial es un ingreso normal identificado por su causa;
    no se limita técnicamente a una sola vez.
12. La aplicación no acepta como confiables identificadores de
    organización o usuario autenticado enviados en el cuerpo.
13. No se añaden reglas adicionales a las causas más allá de las
    definidas por el catálogo y el tipo de operación.

## 7. Validaciones de organización, tienda y ubicación

Antes de confirmar un movimiento, el backend debe validar: - La
organización se obtiene del contexto autenticado. - El trabajador
responsable existe y puede asociarse a la organización conforme al
modelo real de trabajadores. - El producto existe y puede utilizarse en
esa organización conforme a las relaciones del catálogo de productos. -
La causa existe y está activa. - Cada ubicación existe, está activa y
pertenece a una tienda de la organización del movimiento. - El usuario
autenticado está autorizado para operar sobre las tiendas implicadas. -
En transferencias, tanto la ubicación de origen como la de destino
pertenecen a la misma organización y el usuario está autorizado para
ambas tiendas. - Los IDs de producto y ubicación no se aceptan solo
porque el cliente los envíe.

Las respuestas para recursos fuera del ámbito autorizado deben respetar
el patrón de aislamiento existente, sin revelar información de otra
organización.

## 8. Actualización atómica del saldo y concurrencia

La confirmación del movimiento y sus efectos sobre `Inventario` deben
ser transaccionales.

-   Una entrada incrementa el saldo de la ubicación.
-   Una salida descuenta el saldo solo si existe stock suficiente.
-   Una transferencia descuenta el origen e incrementa el destino dentro
    de la misma transacción.
-   Si falla una validación, una actualización de saldo o la
    persistencia de cualquier línea, no queda aplicada parcialmente la
    operación.
-   Las actualizaciones protegen contra condiciones de carrera: dos
    operaciones concurrentes no pueden consumir las mismas existencias.
-   No usar el patrón inseguro de leer el saldo, calcular en memoria y
    guardar sin control de concurrencia.
-   Para movimientos con varias líneas, aplicar un orden determinista de
    actualización de saldos para reducir interbloqueos.
-   Si aún no existe una fila de saldo para una combinación
    producto/ubicación, crearla de forma segura y evitar duplicados bajo
    concurrencia.

La estrategia concreta (SQL atómico, bloqueo de fila u otro mecanismo
compatible con PostgreSQL) debe seguir las convenciones del proyecto y
demostrar su corrección mediante pruebas de integración. No mantener una
transacción abierta mientras se realizan llamadas externas.

## 9. Inmutabilidad y correcciones

Los movimientos confirmados son registros históricos: - No implementar
operaciones ordinarias de edición o eliminación. - No implementar
anulaciones ni reversión automática en esta versión. - La desactivación
lógica de `CausaMovimiento` o `UbicacionInventario` no elimina
movimientos ni modifica sus efectos históricos. - No permitir desactivar
una entidad si contradice restricciones ya establecidas para ella;
cualquier regla adicional debe documentarse en su SPEC correspondiente.

La posibilidad futura de registrar movimientos compensatorios queda
fuera de alcance y requiere una decisión explícita posterior.

## 10. Reportes y cabecera del movimiento

La cabecera de un reporte se construye a partir de `Movimiento` y sus
detalles, consultando ubicaciones y tiendas relacionadas.

-   Ingreso: mostrar la tienda y ubicación de la línea de entrada.
-   Salida: mostrar la tienda y ubicación de la línea de salida.
-   Transferencia: mostrar la tienda y ubicación identificadas por las
    líneas de salida como origen y las líneas de entrada como destino.
-   En ingreso y salida, validar que todos los detalles correspondan a
    una misma ubicación.
-   En transferencia, validar que las líneas de salida y entrada formen
    pares coherentes por producto y cantidad.

No se necesita guardar `tienda_id`, `ubicacion_origen_id` ni
`ubicacion_destino_id` en la cabecera solo para imprimirlos.

La política para conservar nombres históricos de tienda, ubicación o
producto cuando cambien queda pendiente. No introducir snapshots de
nombres sin decisión de negocio.

## 11. Kardex

El Kardex se construirá a partir de los movimientos confirmados y sus
detalles. Como mínimo, las consultas deben permitir filtrar por
producto, ubicación y periodo según los patrones existentes. El reporte
debe presentar operación, fecha, causa, cantidad de entrada o salida y
saldo correspondiente, junto con la información de cabecera necesaria.

El saldo acumulado debe ser consistente con el saldo actual y los
movimientos persistidos. No se requiere guardar `saldo_cantidad` en cada
línea en esta versión; esa optimización se evaluará si existe una
necesidad medida.

La definición final de endpoints, paginación, orden estable, filtros y
formato de QuestPDF debe seguir las convenciones de la API y reportes
existentes.

## 12. Referencia al documento de origen

`documento_origen_tipo` y `documento_origen_id` permiten relacionar un
movimiento con el documento que lo originó, sin añadir una FK específica
para cada módulo comercial. Ejemplos futuros: `VENTA` y `COMPRA`. Ambos
campos son opcionales como pareja.

Esta referencia genérica no garantiza integridad referencial a nivel de
PostgreSQL. Antes de integrar Ventas o Compras se debe definir cómo
validar la existencia y organización del documento, evitar procesarlo
dos veces y coordinar los límites transaccionales. No inventar endpoints
ni contratos de módulos todavía no implementados.

## 13. CausaMovimiento

Se reutiliza la entidad global `CausaMovimiento` ya implementada. No
crear otro catálogo ni agregarle campos por requerimientos de Inventario
sin actualizar su SPEC por separado.

-   Una causa debe existir y estar activa al registrar un movimiento.
-   La causa indica el motivo, mientras `tipo_movimiento` indica la
    operación.
-   El sistema no deriva automáticamente `tipo_movimiento` de la
    descripción o ID de la causa.
-   No ampliar la política de causas permitidas por tipo de movimiento
    más allá de las reglas explícitamente acordadas.

## 14. API

Los endpoints definitivos deben seguir las convenciones actuales de
controladores, autorización, DTO y manejo de errores. Antes de
implementar, revisar las rutas existentes y evitar rutas duplicadas.

Operaciones funcionales requeridas: - Registrar y confirmar un
ingreso. - Registrar y confirmar una salida. - Registrar y confirmar una
transferencia. - Consultar un movimiento por ID. - Consultar/listar
movimientos con filtros para trazabilidad y Kardex.

No se incluyen endpoints de editar, eliminar, anular ni crear
borradores. Las rutas, métodos HTTP, nombres de DTO, parámetros de
filtro y códigos de respuesta quedan sujetos a la revisión de la API
real antes de implementarse.

## 15. DTOs y datos confiables

Los DTO deben seguir las convenciones existentes. El comando de registro
debe contener los datos de la operación y sus líneas: tipo, causa,
trabajador responsable, observación opcional, referencia de origen
opcional y detalles de producto, ubicación, sentido/cantidad y precios
históricos.

No confiar en el cuerpo de la solicitud para determinar
`organizacion_id` ni `usuario_id`; obtenerlos del contexto autenticado.
No aceptar un saldo calculado por el frontend. El backend calcula y
actualiza los saldos.

Los campos exactos, nombres PascalCase/JSON, validación y serialización
deben seguir los DTO y endpoints equivalentes del proyecto.

## 16. Errores

Los errores deben seguir el formato común de la API. Deben representarse
adecuadamente, conforme a las convenciones existentes: - Datos
obligatorios ausentes o inválidos. - Cantidad no entera o menor o igual
a cero. - Tipo de movimiento o sentido no admitido. - Causa inexistente
o inactiva. - Trabajador no válido o fuera del ámbito autorizado. -
Producto o ubicación inexistente, inactiva o fuera del ámbito
autorizado. - Usuario sin permiso para una tienda involucrada. - Stock
insuficiente. - Transferencia con cantidades o líneas inconsistentes. -
Conflicto de concurrencia o intento duplicado, cuando corresponda. -
Movimiento no encontrado.

Los códigos HTTP exactos deben coincidir con el manejo de errores
existente. No exponer excepciones internas, SQL ni detalles de
PostgreSQL.

## 17. Persistencia e integridad

La implementación debe contemplar: - FK de `Movimiento.causa_id` a
`CausaMovimiento`. - FK de `MovimientoDetalle.movimiento_id` a
`Movimiento`. - FK de `MovimientoDetalle.producto_id` a `Producto`. - FK
de `MovimientoDetalle.ubicacion_id` a `UbicacionInventario`. - FK y
restricciones necesarias para `Inventario`. - Restricción única para
evitar más de un saldo por combinación producto/ubicación dentro de la
organización. - Restricciones para valores admitidos de tipo y sentido,
según la estrategia usada para enums. - Cantidad mayor que cero. -
Integridad de organización entre cabecera, producto, ubicación y
trabajador, garantizada mediante mecanismo compatible con el esquema
real. - Índices para relaciones y consultas reales de movimientos y
Kardex, siguiendo convenciones del proyecto.

No introducir borrado en cascada que pueda eliminar el historial de
inventario. Las restricciones y acciones FK deben respetar el modelo
existente y preservar movimientos históricos.

La precisión de tipos, claves compuestas y restricciones definitivas
requiere inspeccionar las configuraciones EF Core y migraciones
actuales. No crear una migración hasta comprobar que no entra en
conflicto con el esquema existente.

## 18. Arquitectura

La implementación debe respetar la arquitectura actual de Optica.

### Domain

-   Entidades y reglas de dominio necesarias para Movimiento,
    MovimientoDetalle e Inventario.
-   Tipos de movimiento y sentido, siguiendo la convención de enums del
    proyecto.
-   No depender de ASP.NET Core, EF Core, PostgreSQL ni HTTP.

### Application

-   Casos de uso para registrar ingreso, salida y transferencia.
-   Validaciones de negocio y coordinación transaccional.
-   DTO y contratos de lectura/escritura según patrones existentes.
-   Interfaces necesarias para persistencia, contexto de usuario y
    trabajador.

### Infrastructure

-   Configuraciones EF Core y repositorios que correspondan a los
    patrones actuales.
-   Actualización atómica del saldo compatible con PostgreSQL.
-   Transacciones, restricciones e índices.
-   Migración correspondiente.

### API

-   Endpoints delgados, autenticación, autorización y errores conforme a
    las convenciones existentes.

No añadir CQRS, outbox, repositorios nuevos ni otros patrones solo por
este módulo si la solución no los utiliza para casos equivalentes.

## 19. Pruebas de dominio

Como mínimo: - Tipos de movimiento admitidos. - Sentidos admitidos. -
Cantidad estrictamente positiva y entera. - Responsable obligatorio. -
Reglas de coherencia entre tipo de movimiento y sentido de sus líneas. -
Ingreso y salida con líneas de una sola ubicación. - Transferencia con
líneas de entrada y salida coherentes. - Igualdad de cantidades por
producto en transferencia.

Ubicar cada regla en la capa que corresponde según los patrones
existentes, sin duplicar validaciones innecesariamente.

## 20. Pruebas de aplicación

Como mínimo: - Ingreso válido incrementa stock. - Salida válida
descuenta stock. - Salida rechazada si no hay stock suficiente. -
Transferencia válida descuenta origen e incrementa destino. -
Transferencia entre tiendas de la misma organización. - Rechazo de
transferencia entre organizaciones distintas. - Rechazo si el usuario no
está autorizado para cualquiera de las tiendas. - Rechazo de causa
inactiva. - Rechazo de trabajador inválido o no autorizado. -
Organización y usuario tomados del contexto autenticado. - Precios
históricos guardados sin modificar el producto. - Falla en una línea no
deja una operación parcialmente aplicada. - No existen operaciones de
edición, eliminación o anulación de movimientos confirmados.

## 21. Pruebas de integración

Usar PostgreSQL real conforme a las convenciones del proyecto; no usar
EF Core InMemory para afirmar que se probaron restricciones o
transacciones reales de PostgreSQL.

Como mínimo: - Persistencia de cabecera, detalles y saldo. -
Restricciones FK, unicidad y cantidad positiva. - Atomicidad de
ingresos, salidas y transferencias. - Rechazo de salidas concurrentes
que provocarían stock negativo. - Transferencias concurrentes sobre
ubicaciones compartidas. - Manejo seguro de creación simultánea del
saldo para una combinación nueva. - Aislamiento entre organizaciones y
tiendas. - Una falla revierte los cambios de todos los saldos y
detalles. - Consistencia entre saldos de `Inventario` y movimientos
confirmados de prueba.

## 22. Criterios de aceptación

1.  Registra ingresos, salidas y transferencias mediante cabecera y
    detalle unificado.
2.  El inventario se mantiene por producto y ubicación.
3.  Ninguna salida deja stock negativo.
4.  Una transferencia genera los dos efectos bajo una cabecera y una
    transacción.
5.  Los usuarios no pueden operar sobre organizaciones o tiendas fuera
    de su autorización.
6.  Todo movimiento tiene trabajador responsable y usuario autenticado.
7.  Los precios históricos se conservan sin actualizar automáticamente
    el producto.
8.  Los movimientos confirmados no se editan, eliminan ni anulan
    mediante operaciones ordinarias.
9.  Los reportes identifican tienda y ubicación afectadas a partir de
    los detalles.
10. Las pruebas de dominio, aplicación e integración pasan y el build
    respeta los estándares del proyecto.

## 23. Pendientes explícitos

Estos puntos no deben resolverse por inferencia durante la
implementación:

1.  **Tipos reales de IDs y relaciones:** verificar `Producto`,
    `Tienda`, `Organizacion`, `Trabajador`, `Usuario`,
    `UbicacionInventario`, `CausaMovimiento` e `IUsuarioContext`.
2.  **Trabajador:** confirmar la entidad y el mecanismo real para
    validar que existe y pertenece al ámbito autorizado; no asumir que
    usa el mismo ID o identidad que el usuario autenticado.
3.  **Precios históricos:** confirmar precisión, escala, nulabilidad y
    origen de `precio_compra` y `precio_venta` para cada operación.
    Ambos campos se mantienen en el modelo; no inventar valores por
    defecto.
4.  **Transferencias:** definir cómo se identifica y valida el par de
    líneas de origen y destino en persistencia sin permitir
    transferencias incompletas.
5.  **Referencia de origen:** al integrar Ventas/Compras, definir
    validación referencial, idempotencia y coordinación transaccional.
6.  **Historial de nombres:** decidir si un reporte antiguo muestra
    nombres actuales o los nombres existentes al registrar el
    movimiento.
7.  **API:** contrastar rutas, DTO, errores, autorización y filtros con
    los controladores reales.
8.  **Índices y restricciones:** validar el diseño final contra las
    configuraciones EF Core y migraciones existentes.
9.  **Política de valoración:** fuera del alcance inicial; definirla
    antes de implementar costo promedio, PEPS o Kardex valorizado.
10. **Correcciones futuras:** no implementar anulaciones o
    contrapartidas sin una SPEC y decisión explícita.

## 24. Instrucciones de implementación

Antes de escribir código:

1.  Inspeccionar entidades, configuraciones EF Core, repositorios,
    servicios, controladores, políticas de autorización, DTO, pruebas y
    migraciones relacionadas.
2.  Comparar el proyecto real con esta SPEC e identificar
    incompatibilidades, sin cambiar decisiones de negocio
    silenciosamente.
3.  Resolver solo los pendientes imprescindibles para el primer alcance;
    documentar el resto.
4.  Crear o actualizar pruebas conforme a las convenciones existentes.
5.  Generar y aplicar la migración únicamente a la base de datos de
    pruebas `optica_test`. **No aplicar migraciones ni ejecutar cambios
    de esquema sobre `optica`.**
6.  Ejecutar build y pruebas pertinentes y reportar los resultados
    reales, sin afirmar que una prueba pasó si no se ejecutó.

Si el código existente contradice esta SPEC, detenerse y reportar la
discrepancia antes de introducir cambios estructurales. Esta SPEC define
el comportamiento esperado, pero no sustituye la inspección del proyecto
real.
