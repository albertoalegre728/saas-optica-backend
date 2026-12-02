# SPEC: Venta y DetalleVenta

> **Nota de implementación (2026-11-17).** Implementados el registro transaccional, snapshots, cálculos, correlativo atómico, sesión de caja, consultas, estado de orden y anulación con motivo. Sin pagos, inventario ni efectos financieros. La fecha/usuario de anulación y la concurrencia con el cierre de caja quedan pendientes. Migración `20261117024420_AddVenta`, aplicada únicamente en `optica_test`. Detalles en `docs/analisis/venta.md`.

## 1. Objetivo

Implementar el módulo de ventas de Optica, permitiendo registrar ventas asociadas a clientes, trabajadores, tiendas y sesiones de caja.

El módulo permitirá:

- Registrar una venta con uno o varios productos.
- Generar automáticamente la serie y el número de venta.
- Registrar los detalles de los productos vendidos.
- Mantener snapshots históricos de precios, costos y descripciones.
- Calcular automáticamente importes, utilidad y total.
- Consultar ventas y sus detalles.
- Actualizar el estado de preparación y entrega de una venta.
- Anular ventas utilizando el catálogo `MotivoAnulacionVenta`.

La implementación debe respetar Clean Architecture, las convenciones existentes del proyecto y el aislamiento de datos por organización.

## 2. Alcance

Incluye:

- Entidad `Venta`.
- Entidad `DetalleVenta`.
- Relaciones con Cliente, Trabajador, Tienda, SesionCaja, Producto y MotivoAnulacionVenta.
- Integración con `CorrelativoVenta`.
- Registro transaccional de ventas y detalles.
- Consulta de sesión de caja activa.
- Cálculo de importes, utilidad y total.
- Consulta de ventas y sus detalles.
- Actualización del estado de la orden.
- Anulación de ventas y registro de su motivo.

No incluye:

- Registro de pagos o cobros.
- Amortizaciones.
- Gestión de saldos de clientes.
- Devoluciones de dinero.
- Reversión de movimientos financieros.
- Gestión de inventario y movimientos de stock.
- Compras y proveedores.
- Facturación electrónica y comunicación con SUNAT.
- Comisiones de trabajadores.

Estas funcionalidades serán abordadas en módulos posteriores, especialmente `MovimientoFinanciero`, `Compra` e Inventario.

## 3. Entidades

### 3.1. Venta

Representa la operación comercial realizada a un cliente.

#### Estructura

| Campo | Tipo PostgreSQL | Nulable | Descripción |
|---|---|---|---|
| id | integer | No | Identificador autogenerado |
| fecha | timestamptz | No | Fecha y hora de registro |
| fecha_entrega | timestamptz | Sí | Fecha y hora coordinada para la entrega |
| cliente_id | integer | No | Cliente asociado |
| trabajador_id | integer | No | Trabajador responsable de la venta |
| tienda_id | integer | No | Tienda donde se registra la venta |
| sesion_caja_id | integer | No | Sesión de caja asociada |
| serie | varchar(20) | No | Serie interna asignada |
| numero | bigint | No | Número correlativo asignado |
| total | numeric(12,2) | No | Importe total de la venta |
| estado_orden | integer | No | Estado de preparación y entrega |
| activo | boolean | No | Indica si la venta está vigente |
| observacion | text | Sí | Observaciones de la venta |
| motivo_anulacion_venta_id | integer | Sí | Motivo de anulación del catálogo |
| motivo_anulacion_otro | text | Sí | Motivo personalizado cuando se selecciona Otro |

#### Consideraciones

- `id` será autogenerado por PostgreSQL.
- `fecha` será asignada por el backend.
- `fecha_entrega` será enviada por el frontend cuando exista una fecha coordinada.
- `tienda_id` se obtendrá del contexto autenticado, no del JSON.
- `sesion_caja_id` será obtenido por el backend consultando la sesión activa de la tienda.
- `serie` y `numero` serán obtenidos mediante `CorrelativoVenta`.
- `total` será calculado por el backend a partir de los detalles.
- `estado_orden` se inicializará en `Pendiente`.
- `activo` se inicializará en `true`.
- Los motivos de anulación no se enviarán al crear una venta.

### 3.2. DetalleVenta

Representa cada producto incluido en una venta.

#### Estructura

| Campo | Tipo PostgreSQL | Nulable | Descripción |
|---|---|---|---|
| id | integer | No | Identificador autogenerado |
| venta_id | integer | No | Venta a la que pertenece |
| producto_id | integer | No | Producto vendido |
| descripcion | text | No | Descripción histórica del producto |
| cantidad | integer | No | Cantidad vendida |
| precio_unitario | numeric(12,2) | No | Precio comercial aplicado por unidad |
| precio_costo_unitario | numeric(12,2) | No | Costo histórico por unidad |
| descuento | numeric(12,2) | No | Descuento total aplicado a la línea |
| importe | numeric(12,2) | No | Importe de la línea después del descuento |
| utilidad | numeric(12,2) | No | Utilidad bruta histórica de la línea |

#### Consideraciones

- `venta_id` será asignado por el backend.
- `producto_id` será enviado por el frontend.
- `descripcion` será enviada por el frontend y almacenada como snapshot.
- `cantidad` será un número entero.
- `precio_unitario` será enviado por el frontend, permitiendo fijar manualmente el precio desde la interfaz.
- `precio_costo_unitario` será obtenido por el backend desde `OrganizacionProducto.precio_compra`.
- `descuento` será enviado por el frontend.
- `importe` y `utilidad` serán calculados por el backend.

Los valores históricos no deberán modificarse cuando cambien posteriormente los datos del producto o de su configuración comercial.

## 4. Relaciones

### Venta

- Pertenece a un Cliente.
- Pertenece a un Trabajador.
- Pertenece a una Tienda.
- Pertenece obligatoriamente a una SesionCaja.
- Puede tener un MotivoAnulacionVenta cuando se encuentre anulada.
- Tiene uno o varios DetalleVenta.

### DetalleVenta

- Pertenece obligatoriamente a una Venta.
- Referencia un Producto.
- Obtiene el costo histórico desde `OrganizacionProducto`.

### CorrelativoVenta

La venta no tendrá una FK hacia `CorrelativoVenta`.

La relación es funcional: el backend consulta la configuración de la tienda para obtener la siguiente numeración y copia la serie y el número resultantes en la venta.

Esto permite conservar la numeración histórica aunque posteriormente se modifique la configuración del correlativo.

## 5. Estados de la orden

El campo `estado_orden` será un enum con los siguientes valores:

| Valor | Nombre | Descripción |
|---|---|---|
| 1 | Pendiente | Venta registrada, pendiente de preparación |
| 2 | Preparado | Productos preparados para su entrega |
| 3 | Entregado | Productos entregados al cliente |

La venta se registrará inicialmente con el estado `Pendiente`.

El estado de la orden es independiente del campo `activo`.

- `estado_orden` representa el avance de preparación y entrega.
- `activo` representa la vigencia de la venta.

Una venta puede encontrarse preparada o entregada y posteriormente ser anulada.

## 6. Reglas de negocio

### RN01. Tienda desde el contexto autenticado

El backend obtendrá `tienda_id` mediante `IUsuarioContext`.

No se aceptará `tienda_id` enviado por el frontend.

Se deberá validar que el usuario autenticado tenga acceso a la tienda de acuerdo con su `Scope` y asignación correspondiente.

Si el contexto de autenticación no permite determinar una tienda válida, se deberá rechazar la operación.

### RN02. Cliente

El cliente debe existir y pertenecer a la organización autenticada.

No se permitirá registrar ventas utilizando clientes de otra organización.

### RN03. Trabajador

El trabajador debe existir, encontrarse activo y pertenecer a la organización correspondiente.

El backend deberá aplicar las validaciones de pertenencia y asignación que correspondan según el modelo existente.

### RN04. Sesión de caja obligatoria

Toda venta debe pertenecer a una sesión de caja.

El frontend no enviará `sesion_caja_id`.

El backend deberá consultar la sesión de caja abierta de la tienda autenticada.

Si no existe una sesión activa, se rechazará el registro de la venta.

La sesión encontrada deberá pertenecer a la misma tienda de la venta.

La operación deberá protegerse frente a una posible concurrencia con el cierre de caja, evitando registrar una venta en una sesión que ya haya sido cerrada.

### RN05. Correlativo automático

La serie y el número serán asignados exclusivamente por el backend.

Se utilizará el método `ObtenerSiguienteNumeroAsync` implementado en `CorrelativoVenta`.

El backend deberá verificar que exista una configuración activa para la tienda.

Si no existe configuración, se rechazará el registro.

Si la configuración está desactivada, se rechazará el registro.

El frontend nunca podrá indicar o modificar manualmente la serie y el número.

### RN06. Productos

Cada producto enviado deberá existir y pertenecer a la organización autenticada.

El backend deberá consultar `OrganizacionProducto` para obtener su costo de adquisición.

No se permitirá registrar detalles utilizando productos de otra organización o sin su correspondiente registro en `OrganizacionProducto`.

### RN07. Descripción histórica

La descripción será enviada por el frontend.

El backend deberá validar que no esté vacía y almacenarla en `DetalleVenta`.

El valor almacenado será un snapshot de la descripción utilizada en la operación.

Los cambios posteriores en la descripción del producto no deberán modificar las ventas históricas.

### RN08. Precio unitario

El precio unitario será enviado por el frontend.

La interfaz permitirá al vendedor fijar manualmente el precio comercial de cada producto.

El backend validará que el precio sea mayor o igual a cero y almacenará el valor recibido como snapshot histórico.

No se obtendrá obligatoriamente el precio de venta desde el catálogo de productos.

La autorización para fijar precios y los posibles límites comerciales quedan sujetos a las reglas de permisos y precios que se definan posteriormente.

### RN09. Costo histórico

El costo unitario será obtenido exclusivamente por el backend desde:

`OrganizacionProducto.precio_compra`

El costo se copiará a `DetalleVenta.precio_costo_unitario`.

No se aceptará el costo enviado por el frontend.

Si el costo del producto cambia posteriormente, las ventas históricas conservarán el costo registrado originalmente.

### RN10. Cantidad

La cantidad será enviada por el frontend.

Debe ser un número entero mayor que cero.

No se permitirán cantidades decimales ni valores negativos.

### RN11. Descuento

El descuento será enviado por el frontend.

Representa el descuento total aplicado a la línea, no el descuento unitario.

Debe ser mayor o igual a cero.

No podrá superar el importe bruto de la línea.

### RN12. Cálculo del importe

El importe de cada detalle será calculado por el backend:

`importe = (cantidad * precio_unitario) - descuento`

No se aceptará el importe calculado por el frontend.

### RN13. Cálculo de utilidad

La utilidad bruta de cada detalle será calculada por el backend:

`utilidad = importe - (cantidad * precio_costo_unitario)`

La utilidad podrá ser negativa si el precio comercial aplicado resulta inferior al costo.

No se aceptará la utilidad enviada por el frontend.

### RN14. Total de venta

El total de la venta será calculado por el backend mediante la suma de los importes de sus detalles:

`total = SUM(detalle_venta.importe)`

No se aceptará el total enviado por el frontend.

El backend deberá garantizar que el total coincida con los detalles almacenados.

### RN15. Estado inicial

Toda venta nueva se registrará con:

- `estado_orden = Pendiente`
- `activo = true`

Estos valores no serán enviados por el frontend.

### RN16. Fecha de registro

La fecha de registro será asignada por el backend utilizando la fecha y hora correspondiente.

No se aceptará una fecha de registro arbitraria enviada por el frontend.

### RN17. Fecha de entrega

La fecha de entrega será opcional.

Cuando sea enviada, se almacenará como `timestamptz`.

Representa una fecha y hora coordinada con el cliente para la entrega del producto.

No debe confundirse con la fecha de registro de la venta ni con la fecha efectiva de entrega.

### RN18. Unicidad de numeración

La tabla `Venta` deberá tener una restricción UNIQUE compuesta sobre:

`(tienda_id, serie, numero)`

Dos tiendas diferentes podrán utilizar la misma serie y número.

Una misma tienda no podrá repetir una combinación de serie y número.

### RN19. Anulación

Una venta podrá anularse mediante un caso de uso específico.

Al anularla:

- Se cambiará `activo` a `false`.
- Se registrará el motivo de anulación.
- Se registrará la fecha y hora de anulación, si se incorpora el campo correspondiente.
- No se eliminará físicamente la venta ni sus detalles.

Se deberá utilizar el catálogo `MotivoAnulacionVenta`.

Cuando el usuario seleccione un motivo del catálogo:

- `motivo_anulacion_venta_id` tendrá el identificador seleccionado.
- `motivo_anulacion_otro` será nulo.

Cuando el usuario seleccione la opción `Otro`:

- `motivo_anulacion_venta_id` será nulo.
- `motivo_anulacion_otro` será obligatorio y deberá contener el motivo personalizado.

Los motivos de anulación deben ser mutuamente excluyentes.

El catálogo `MotivoAnulacionVenta` es global. Solo se podrán seleccionar motivos activos.

Una venta anulada no podrá volver a anularse.

La reversión de pagos, devoluciones y movimientos financieros no forma parte de este módulo. No se debe implementar una devolución automática ni inventar reglas financieras hasta contar con la especificación de `MovimientoFinanciero`.

### RN20. Aislamiento organizacional

Todas las operaciones deberán respetar el contexto de organización del usuario autenticado.

No se permitirá consultar, modificar o anular ventas pertenecientes a otra organización.

La validación deberá considerar las relaciones de la venta con tienda, cliente, trabajador y productos.

## 7. Contrato de creación de venta

### 7.1. Request del frontend

Endpoint:

`POST /api/ventas`

Ejemplo:

```json
{
  "cliente_id": 25,
  "trabajador_id": 3,
  "fecha_entrega": "2026-11-05T15:00:00-05:00",
  "observacion": "Entrega coordinada con el cliente",
  "detalles": [
    {
      "producto_id": 15,
      "descripcion": "Montura metálica modelo X",
      "cantidad": 2,
      "precio_unitario": 100.00,
      "descuento": 10.00
    },
    {
      "producto_id": 18,
      "descripcion": "Lente orgánico antirreflejo",
      "cantidad": 1,
      "precio_unitario": 50.00,
      "descuento": 0.00
    }
  ]
}
```

### 7.2. Campos que no debe enviar el frontend

El frontend no enviará:

- `id`
- `fecha`
- `tienda_id`
- `sesion_caja_id`
- `serie`
- `numero`
- `total`
- `estado_orden`
- `activo`
- `motivo_anulacion_venta_id`
- `motivo_anulacion_otro`
- `venta_id`
- `precio_costo_unitario`
- `importe`
- `utilidad`

Estos valores serán generados, consultados o calculados por el backend.

### 7.3. Respuesta

La respuesta deberá devolver la venta registrada con:

- Identificador.
- Fecha de registro.
- Fecha de entrega.
- Cliente.
- Trabajador.
- Tienda.
- Sesión de caja.
- Serie.
- Número.
- Total.
- Estado de la orden.
- Estado de vigencia.
- Observación.
- Detalles registrados.

El DTO de respuesta deberá seguir las convenciones existentes del proyecto.

## 8. Flujo de registro de venta

El registro de venta deberá ejecutarse en una única transacción.

Flujo esperado:

1. Recibir el request de creación.
2. Obtener el contexto autenticado.
3. Determinar la tienda correspondiente.
4. Validar el cliente.
5. Validar el trabajador.
6. Consultar la sesión de caja activa de la tienda.
7. Validar que la sesión continúe abierta durante el registro.
8. Consultar la configuración activa de `CorrelativoVenta`.
9. Obtener los productos enviados.
10. Validar que pertenezcan a la organización.
11. Consultar `OrganizacionProducto.precio_compra`.
12. Construir los detalles con los snapshots correspondientes.
13. Calcular importe y utilidad de cada detalle.
14. Calcular el total de la venta.
15. Obtener el siguiente número mediante `ObtenerSiguienteNumeroAsync`.
16. Construir la entidad `Venta`.
17. Asociar los detalles a la venta.
18. Guardar los cambios.
19. Confirmar la transacción.

Si ocurre un error en cualquier etapa posterior al incremento del correlativo, se deberá revertir toda la operación.

Esto incluye:

- Incremento de `CorrelativoVenta`.
- Inserción de `Venta`.
- Inserción de `DetalleVenta`.

No deberán quedar ventas incompletas ni números consumidos por operaciones que hayan fallado.

La implementación debe considerar la concurrencia con el cierre de caja y con los cambios administrativos del correlativo.

## 9. Operaciones y API

Las rutas propuestas deberán adaptarse a las convenciones existentes de `Optica.Api`.

### 9.1. Registrar venta

`POST /api/ventas`

Registra una venta y sus detalles.

### 9.2. Consultar ventas

`GET /api/ventas`

Permite consultar las ventas de acuerdo con los filtros y el alcance autorizado.

Los filtros deberán contemplar, como mínimo:

- Cliente.
- Trabajador.
- Fecha inicial.
- Fecha final.
- Estado de la orden.
- Estado de vigencia.

La consulta deberá respetar el aislamiento por organización y tienda.

### 9.3. Consultar venta por ID

`GET /api/ventas/{id}`

Devuelve la venta y sus detalles.

Debe validar que la venta pertenezca al alcance autorizado del usuario.

### 9.4. Actualizar estado de orden

`PATCH /api/ventas/{id}/estado-orden`

Permite actualizar el estado de preparación y entrega.

Los valores permitidos serán:

- Pendiente.
- Preparado.
- Entregado.

Se deberán validar las transiciones de estado según las reglas existentes del proyecto. No se deben inventar restricciones adicionales sin confirmación del negocio.

### 9.5. Anular venta

`PATCH /api/ventas/{id}/anular`

Request para motivo del catálogo:

```json
{
  "motivo_anulacion_venta_id": 2
}
```

Request para motivo personalizado:

```json
{
  "motivo_anulacion_otro": "Error en los datos del cliente"
}
```

La operación deberá validar que se proporcione exactamente una de las dos opciones.

No se permitirá anular una venta que ya se encuentre anulada.

## 10. Validaciones y errores

El backend deberá manejar, como mínimo, los siguientes escenarios:

| Situación | Respuesta esperada |
|---|---|
| Cliente inexistente | 404 |
| Trabajador inexistente | 404 |
| Producto inexistente | 404 |
| Sesión de caja no abierta | 409 |
| Correlativo no configurado | 404 |
| Correlativo desactivado | 409 |
| Producto de otra organización | 403 |
| Cliente de otra organización | 403 |
| Trabajador de otra organización | 403 |
| Cantidad inválida | 400 |
| Precio unitario negativo | 400 |
| Descuento negativo | 400 |
| Descuento superior al importe bruto | 400 |
| Detalles vacíos | 400 |
| Motivo de anulación inválido | 400 |
| Venta ya anulada | 409 |

Las respuestas deberán mantener el formato de errores utilizado por la aplicación.

## 11. Persistencia y restricciones

### 11.1. Venta

- PK sobre `id`.
- FK hacia Cliente.
- FK hacia Trabajador.
- FK hacia Tienda.
- FK hacia SesionCaja.
- FK nullable hacia MotivoAnulacionVenta.
- UNIQUE `(tienda_id, serie, numero)`.

La restricción de numeración no deberá ser global, ya que cada tienda mantiene su propia secuencia.

### 11.2. DetalleVenta

- PK sobre `id`.
- FK hacia Venta.
- FK hacia Producto.
- Índice sobre `venta_id`.
- Índice sobre `producto_id`.

No se debe permitir eliminar físicamente una venta si existen detalles asociados.

Se deberá revisar la estrategia de borrado utilizada en las entidades existentes y mantener la integridad referencial.

### 11.3. Integridad de datos

Se deberán agregar restricciones de base de datos cuando corresponda para garantizar:

- Cantidad mayor que cero.
- Precio unitario mayor o igual a cero.
- Costo unitario mayor o igual a cero.
- Descuento mayor o igual a cero.
- Importe mayor o igual a cero.
- Estados válidos.
- Reglas de integridad de los motivos de anulación.

La utilidad no debe tener una restricción que impida valores negativos.

## 12. Autorización

La implementación deberá utilizar:

- `IUsuarioContext`.
- `UsuarioId`.
- `OrganizacionId`.
- `Scope`.
- `TiendaId`.
- Políticas existentes `Organizacion` y `Platform`, cuando corresponda.

Se deberá revisar el patrón de autorización utilizado en los módulos existentes.

Las operaciones de venta deberán validar el acceso a la tienda y a los recursos relacionados.

No se deberá permitir que un usuario manipule identificadores para acceder a información de otra organización.

## 13. Arquitectura

La implementación deberá respetar las capas existentes:

### Domain

- Entidad `Venta`.
- Entidad `DetalleVenta`.
- Enum `EstadoOrden`.
- Reglas propias del dominio.

### Application

- Casos de uso de registro, consulta, actualización de estado y anulación.
- Interfaces de repositorios cuando sean necesarias.
- DTOs de entrada y salida.
- Validaciones de aplicación.

### Infrastructure

- Configuraciones EF Core.
- Repositorios.
- Consultas y persistencia.
- Integración transaccional con `CorrelativoVenta`.

### Api

- Controller `VentasController`.
- Endpoints.
- Autorización.
- Model binding y validación de requests.

Se deberán reutilizar las abstracciones y convenciones existentes. No introducir patrones o capas innecesarias.

## 14. Pruebas

### 14.1. Pruebas de dominio

- Crear una venta válida.
- Validar estado inicial.
- Validar detalles.
- Validar cálculos de importe y utilidad.
- Validar reglas de anulación.
- Validar motivos excluyentes.

### 14.2. Pruebas de aplicación

- Registrar venta válida.
- Rechazar cliente inexistente.
- Rechazar trabajador inexistente.
- Rechazar producto inexistente.
- Rechazar productos de otra organización.
- Rechazar cliente de otra organización.
- Rechazar trabajador de otra organización.
- Rechazar ausencia de sesión de caja.
- Rechazar sesión cerrada.
- Rechazar ausencia de correlativo.
- Rechazar correlativo desactivado.
- Verificar asignación automática de serie y número.
- Verificar cálculo de importes.
- Verificar cálculo de utilidad.
- Verificar cálculo del total.
- Verificar que el costo no provenga del frontend.
- Verificar que la descripción recibida se almacene como snapshot.
- Verificar que el estado inicial sea Pendiente.
- Verificar que la venta se cree activa.
- Verificar actualización de estado.
- Verificar anulación con motivo de catálogo.
- Verificar anulación con motivo personalizado.
- Rechazar anulación sin motivo.
- Rechazar anulación con ambos motivos.
- Rechazar segunda anulación.

### 14.3. Pruebas de integración

Las pruebas deberán utilizar PostgreSQL real.

Verificar:

- Persistencia de Venta.
- Persistencia de DetalleVenta.
- Relaciones y restricciones.
- Unicidad `(tienda_id, serie, numero)`.
- Integridad de los detalles.
- Persistencia de snapshots históricos.
- Cálculo correcto de importes y totales.
- Integración real con `CorrelativoVenta`.
- Incremento del correlativo dentro de la transacción.
- Rollback conjunto de correlativo, venta y detalles.
- Concurrencia en el registro de ventas.
- Protección frente al cierre concurrente de caja.
- Aislamiento por organización.
- Anulación y persistencia del motivo.

No utilizar EF Core InMemory para sustituir las pruebas de integración de PostgreSQL.

## 15. Migraciones y base de datos

La implementación deberá crear las migraciones correspondientes para:

- `venta`.
- `detalle_venta`.
- Índices.
- Restricciones.
- Relaciones.

La migración deberá aplicarse exclusivamente sobre `optica_test`.

**Está prohibido ejecutar migraciones o modificar la estructura de la base de datos `optica` durante esta implementación.**

Antes de crear las migraciones, revisar las tablas existentes y sus relaciones para evitar duplicar estructuras o introducir incompatibilidades.

## 16. Fuera de alcance y decisiones pendientes

### 16.1. Pagos y cobros

El registro de la venta no registrará pagos ni movimientos financieros.

El importe pagado, saldo pendiente y amortizaciones se calcularán posteriormente mediante `MovimientoFinanciero`.

No crear campos `acuenta` ni `saldo` en Venta.

### 16.2. Inventario

No implementar descuento de stock ni movimientos de inventario sin contar con el diseño correspondiente.

### 16.3. Anulación y efectos financieros

El módulo registrará la anulación y su motivo.

La devolución de dinero, reversión de cobros y demás efectos financieros deberán definirse en el SPEC de `MovimientoFinanciero`.

### 16.4. Fecha de anulación y auditoría

Se deberá revisar el mecanismo de auditoría existente.

Si el proyecto todavía no dispone de una solución para registrar fecha y usuario de anulación, se deberá proponer su incorporación antes de implementarla, sin asumir que ya existe.

### 16.5. Autorización de precios manuales

El precio será recibido desde el frontend.

Los permisos para modificar precios y los límites comerciales se definirán en una especificación posterior si el negocio requiere diferentes niveles de autorización.

## 17. Criterios de aceptación

- [ ] Se puede registrar una venta con uno o varios detalles.
- [ ] La tienda se obtiene del contexto autenticado.
- [ ] El cliente pertenece a la organización.
- [ ] El trabajador pertenece a la organización.
- [ ] Los productos pertenecen a la organización.
- [ ] La sesión de caja activa se obtiene desde el backend.
- [ ] No se puede registrar una venta sin sesión de caja abierta.
- [ ] La serie y el número se obtienen automáticamente desde `CorrelativoVenta`.
- [ ] El número se genera de manera atómica.
- [ ] La cantidad es entera.
- [ ] El precio unitario se recibe desde el frontend.
- [ ] La descripción se recibe desde el frontend y se conserva históricamente.
- [ ] El costo se obtiene desde `OrganizacionProducto.precio_compra`.
- [ ] El importe se calcula en el backend.
- [ ] La utilidad se calcula en el backend.
- [ ] El total se calcula en el backend.
- [ ] El estado inicial es Pendiente.
- [ ] La venta se crea activa.
- [ ] Se conserva la serie y numeración histórica.
- [ ] No se permiten duplicados dentro de una tienda.
- [ ] Se puede consultar una venta con sus detalles.
- [ ] Se puede actualizar el estado de la orden.
- [ ] Se puede anular una venta con un motivo válido.
- [ ] La operación de registro es completamente transaccional.
- [ ] El rollback incluye correlativo, venta y detalles.
- [ ] Se respeta el aislamiento organizacional.
- [ ] Las migraciones se aplican exclusivamente a `optica_test`.
- [ ] Todas las pruebas y el build finalizan correctamente.

## 18. Instrucciones para el agente de implementación

Antes de implementar:

1. Revisar `docs/specs/cliente.md` y las especificaciones existentes para mantener el formato del proyecto.
2. Revisar `docs/specs/correlativo-venta.md`.
3. Revisar `docs/specs/caja.md`.
4. Revisar `docs/specs/motivo-anulacion-venta.md`.
5. Inspeccionar las entidades actuales de Cliente, Trabajador, Tienda, SesionCaja, Producto y OrganizacionProducto.
6. Revisar `OrganizacionProducto.precio_compra` y su relación con Producto.
7. Revisar `IUsuarioContext` y las políticas de autorización.
8. Revisar `CorrelativoVentaService` y `ICorrelativoVentaRepository`, especialmente `ObtenerSiguienteNumeroAsync`.
9. Revisar la estrategia transaccional utilizada en los módulos existentes.
10. Revisar los patrones de controladores, DTOs, repositorios y pruebas.

Durante la implementación:

- No modificar el diseño de `CorrelativoVenta` sin justificar una necesidad arquitectónica.
- No duplicar la lógica de generación de correlativos.
- No aceptar del frontend valores que corresponden al backend.
- No confiar en costos, importes, utilidad ni total enviados por el frontend.
- No implementar pagos ni movimientos financieros.
- No implementar inventario fuera del alcance.
- No inventar reglas de negocio que no estén documentadas.
- Si se encuentra una ambigüedad que impida una implementación correcta, documentarla y solicitar confirmación antes de asumir una solución.

Al finalizar:

1. Crear las entidades y configuraciones.
2. Implementar los casos de uso.
3. Implementar los endpoints.
4. Crear las migraciones.
5. Aplicar las migraciones exclusivamente a `optica_test`.
6. Ejecutar las pruebas de dominio, aplicación e integración.
7. Ejecutar `dotnet build`.
8. Actualizar este SPEC con una nota de implementación.
9. Crear `docs/analisis/venta.md` con las decisiones técnicas relevantes.
10. Informar archivos creados y modificados, migraciones, pruebas ejecutadas y resultados.

La implementación debe mantener compatibilidad con los módulos existentes y respetar las decisiones arquitectónicas establecidas para Optica.