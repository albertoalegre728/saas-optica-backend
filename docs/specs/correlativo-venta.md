# SPEC: Correlativo de Venta

> **Nota de implementación (2026-10-31).** Implementados el modelo, la configuración por tienda, la consulta, la edición de serie y el cambio de estado. Se añadió `ObtenerSiguienteNumeroAsync` con `UPDATE ... RETURNING` transaccional para la futura integración con `Venta`. La entidad `Venta` no existe aún, por lo que la unicidad `(tienda_id, serie, numero)` y el rollback conjunto con una venta quedan pendientes. Migración `20261031154349_AddCorrelativoVenta`, aplicada únicamente en `optica_test`. Detalles en `docs/analisis/correlativo-venta.md`.

## 1. Objetivo

Implementar la entidad `CorrelativoVenta`, responsable de administrar la numeración interna de las ventas de cada tienda.

Cada tienda tendrá su propia configuración de correlativo, independiente de las demás tiendas de la organización.

La numeración será administrada exclusivamente por el backend y se asignará automáticamente al registrar una venta.

Este documento define únicamente la configuración y administración del correlativo. La asignación automática del número durante el registro de una venta deberá integrarse posteriormente en el caso de uso de creación de `Venta`.

## 2. Alcance

Incluye:

- Crear la configuración del correlativo para una tienda.
- Consultar el correlativo configurado para una tienda.
- Modificar la serie.
- Activar o desactivar la configuración.
- Mantener el último número asignado.
- Garantizar que no existan duplicados dentro de una misma tienda.
- Preparar la generación atómica del número para su integración con `Venta`.

No incluye:

- Modificar el proceso de creación de `Tienda`.
- Administrar diferentes tipos de documentos.
- Gestionar series de facturas, boletas u otros comprobantes electrónicos.
- Implementar numeración offline.
- Generar números desde el frontend.

## 3. Entidad CorrelativoVenta

### 3.1. Estructura

| Campo | Tipo PostgreSQL | Obligatorio | Descripción |
|---|---|---|---|
| id | integer | Sí | Identificador |
| tienda_id | integer | Sí | Tienda a la que pertenece la configuración |
| serie | varchar(20) | Sí | Serie interna de ventas |
| ultimo_numero | bigint | Sí | Último número asignado |
| activo | boolean | Sí | Indica si la configuración está habilitada |
| fecha_creacion | timestamptz | Sí | Fecha de creación |

Consideraciones:

- `tienda_id` será una FK hacia `Tienda`.
- No se incluirá `organizacion_id`, ya que la organización se determina mediante la tienda.
- No se incluirá `tipo_documento`, porque inicialmente todas las ventas utilizarán una única serie interna.
- No se incluirá una FK desde `Venta` hacia `CorrelativoVenta`. La venta conservará una copia de la serie y número asignados.

### 3.2. Interpretación del correlativo inicial

El campo `ultimo_numero` representa el último número que ya fue utilizado.

Al crear la configuración, el usuario proporcionará el número inicial que desea emitir.

Ejemplo:

- Serie: `V001`
- Número inicial: `100`
- Valor almacenado en `ultimo_numero`: `99`
- Primera venta registrada: `V001-100`
- Segunda venta registrada: `V001-101`

Esta definición evita ambigüedades entre el número inicial que se desea emitir y el último número utilizado.

## 4. Relaciones

- Una tienda puede tener una única configuración de correlativo de venta.
- Una configuración pertenece exclusivamente a una tienda.
- Una venta pertenece a una tienda y almacena su propia serie y número.

No existe una relación directa entre `Venta` y `CorrelativoVenta`.

## 5. Restricciones e índices

### 5.1. Una configuración por tienda

Debe existir una restricción UNIQUE sobre:

`tienda_id`

Esto garantiza que una tienda no pueda tener varias configuraciones de correlativo, incluso si una configuración anterior fue desactivada.

No se permitirá eliminar físicamente una configuración para crear otra.

### 5.2. Unicidad de ventas

La entidad `Venta` deberá tener una restricción UNIQUE compuesta sobre:

`(tienda_id, serie, numero)`

Esto permite que dos tiendas diferentes utilicen la misma serie y numeración sin generar conflictos.

Ejemplo válido:

| Tienda | Serie | Número |
|---|---|---:|
| Tienda 1 | V001 | 100 |
| Tienda 2 | V001 | 100 |

Ejemplo no válido:

| Tienda | Serie | Número |
|---|---|---:|
| Tienda 1 | V001 | 100 |
| Tienda 1 | V001 | 100 |

La restricción debe implementarse también en la base de datos, no únicamente mediante validaciones de aplicación.

## 6. Reglas de negocio

### RN01. Independencia por tienda

Cada tienda administra su propio correlativo.

El número asignado en una tienda no afecta la numeración de las demás.

### RN02. Una sola configuración por tienda

Una tienda solo puede tener una configuración de correlativo.

La restricción se mantiene incluso cuando la configuración está desactivada.

### RN03. Configuración manual

La configuración inicial se realizará mediante una operación independiente, una vez que exista la tienda.

El usuario autorizado proporcionará:

- Tienda.
- Serie.
- Número inicial.

No se modificará el SPEC de creación de tiendas para incorporar esta funcionalidad.

### RN04. Generación automática

El frontend nunca enviará el número de venta que desea utilizar.

El backend será responsable de obtener el siguiente número disponible.

### RN05. Generación atómica

La obtención e incremento del correlativo deberá realizarse de manera atómica en PostgreSQL.

Se debe garantizar que dos solicitudes concurrentes no reciban el mismo número.

La operación de incremento y el registro de la venta deberán formar parte de una misma transacción.

Si el registro de la venta falla, el incremento del correlativo también deberá revertirse.

### RN06. Numeración ascendente

El correlativo nunca podrá disminuir.

No se permitirá reiniciar la numeración ni reutilizar números previamente asignados.

### RN07. Modificación de serie

Se permitirá modificar la serie de una configuración existente.

Sin embargo:

- No se podrá disminuir `ultimo_numero`.
- No se podrá reiniciar el correlativo.
- Las ventas registradas conservarán la serie y el número que recibieron originalmente.
- Antes de aceptar una nueva serie, el backend deberá verificar que el siguiente número no colisione con ventas históricas de esa misma tienda y serie.
- El valor de `ultimo_numero` no podrá quedar por debajo del mayor número ya utilizado para la nueva serie.

### RN08. Desactivación

Una configuración podrá desactivarse.

No se podrán registrar nuevas ventas utilizando una configuración desactivada.

La desactivación no eliminará los datos ni modificará las ventas históricas.

### RN09. Reactivación

Una configuración desactivada podrá reactivarse.

La reactivación conservará su serie y último número asignado.

### RN10. Aislamiento por organización

El backend deberá validar que la tienda indicada pertenezca a la organización del usuario autenticado.

No se permitirá administrar el correlativo de una tienda perteneciente a otra organización.

## 7. Operaciones y API

Las rutas deberán seguir las convenciones existentes de `Optica.Api`.

### 7.1. Crear configuración

`POST /api/correlativos-venta`

Request:

```json
{
  "tiendaId": 1,
  "serie": "V001",
  "numeroInicial": 100
}
```

Comportamiento:

1. Validar que la tienda exista.
2. Validar que la tienda pertenezca a la organización del usuario.
3. Verificar que no exista una configuración para esa tienda.
4. Validar la serie.
5. Validar que el número inicial sea mayor o igual a 1.
6. Crear la configuración con `ultimo_numero = numeroInicial - 1`.
7. Guardar la configuración.

### 7.2. Consultar configuración por tienda

`GET /api/correlativos-venta/tienda/{tiendaId}`

Devuelve la configuración asociada a la tienda.

Debe validar el acceso del usuario a dicha tienda.

### 7.3. Modificar configuración

`PUT /api/correlativos-venta/{id}`

Request:

```json
{
  "serie": "V002"
}
```

La operación permitirá modificar la serie, pero no permitirá modificar directamente `ultimo_numero`.

Se aplicarán las reglas de negocio correspondientes para evitar duplicados y retrocesos de numeración.

### 7.4. Desactivar configuración

`PATCH /api/correlativos-venta/{id}/desactivar`

Desactiva la configuración sin eliminarla físicamente.

### 7.5. Reactivar configuración

`PATCH /api/correlativos-venta/{id}/reactivar`

Reactiva la configuración conservando su último número.

## 8. Asignación del número en Venta

La asignación del correlativo se integrará en el caso de uso de registro de venta.

Flujo esperado:

1. Recibir la solicitud de creación de venta.
2. Obtener la tienda desde los datos de la solicitud y validar su pertenencia a la organización.
3. Buscar la configuración de correlativo de esa tienda.
4. Verificar que esté activa.
5. Incrementar atómicamente `ultimo_numero`.
6. Obtener el nuevo número asignado.
7. Registrar la venta utilizando la serie y el número obtenidos.
8. Confirmar la transacción.

La venta almacenará:

- `tienda_id`
- `serie`
- `numero`

Estos datos constituyen una copia histórica de la numeración asignada.

La implementación deberá utilizar mecanismos compatibles con PostgreSQL que garanticen la concurrencia, como una actualización atómica con `RETURNING` o un bloqueo de fila dentro de una transacción.

No se deberá implementar una secuencia de operaciones separadas de lectura e incremento sin protección frente a concurrencia.

## 9. Autorización

La implementación deberá respetar el contexto de autenticación existente:

- `IUsuarioContext`
- `OrganizacionId`
- `Scope`
- `TiendaId`

Las operaciones deberán aplicar las políticas de autorización existentes y validar el alcance organizacional.

La administración de configuraciones debe estar restringida a usuarios autorizados de la organización.

No se debe asumir que cualquier usuario autenticado puede crear o modificar correlativos.

## 10. Validaciones

- La tienda debe existir.
- La tienda debe pertenecer a la organización autenticada.
- La serie es obligatoria.
- La serie no puede estar vacía después de aplicar `Trim`.
- La serie debe respetar la longitud máxima definida.
- El número inicial debe ser mayor o igual a 1.
- No puede existir otra configuración para la misma tienda.
- No se puede incrementar una configuración desactivada.
- No se puede modificar directamente el último número mediante el endpoint de actualización.
- No se puede reducir el último número.
- No se pueden asignar números duplicados dentro de una misma tienda y serie.

## 11. Persistencia y migraciones

La implementación deberá:

- Crear la entidad en `Optica.Domain`.
- Incorporar las configuraciones de persistencia en `Optica.Infrastructure`.
- Registrar el `DbSet` correspondiente en `AppDbContext`.
- Implementar los casos de uso en `Optica.Application`.
- Exponer los endpoints en `Optica.Api`.
- Incorporar la migración correspondiente.

La migración deberá aplicarse exclusivamente sobre la base de datos `optica_test`.

**Está prohibido ejecutar migraciones o modificar la estructura de la base de datos `optica` durante esta implementación.**

## 12. Pruebas

### Pruebas de dominio

- Crear una configuración válida.
- Rechazar una serie vacía.
- Rechazar un número inicial inválido.
- Verificar las reglas de modificación de serie.
- Rechazar la reducción del último número.

### Pruebas de aplicación

- Crear configuración para una tienda.
- Rechazar una segunda configuración para la misma tienda.
- Rechazar una tienda inexistente.
- Rechazar una tienda de otra organización.
- Consultar configuración por tienda.
- Modificar serie.
- Desactivar y reactivar configuración.
- Rechazar la asignación de números cuando está desactivada.

### Pruebas de integración

- Verificar la persistencia de la configuración.
- Verificar la restricción UNIQUE de `tienda_id`.
- Verificar la asignación del siguiente número.
- Verificar que dos tiendas puedan utilizar la misma serie y número.
- Verificar que una misma tienda no pueda repetir serie y número en sus ventas.
- Verificar la concurrencia de solicitudes de asignación.
- Verificar que un fallo en el registro de venta revierta también el incremento del correlativo.

Las pruebas de integración deberán utilizar PostgreSQL real y ejecutarse exclusivamente contra `optica_test`. No utilizar EF Core InMemory para sustituir las pruebas de restricciones y concurrencia de PostgreSQL.

## 13. Fuera de alcance

- Correlativos para compras.
- Facturas y boletas electrónicas.
- Integración con SUNAT.
- Múltiples series por tienda.
- Numeración offline.
- Reutilización de números.
- Reinicio manual de correlativos.
- Configuración automática durante la creación de tiendas.

## 14. Criterios de aceptación

- [ ] Una tienda puede tener una única configuración de correlativo.
- [ ] Cada tienda mantiene su numeración independiente.
- [ ] Dos tiendas pueden utilizar la misma serie y número.
- [ ] Una tienda no puede repetir una combinación de serie y número.
- [ ] La configuración se puede crear de manera independiente a la creación de tiendas.
- [ ] La serie puede modificarse sin alterar ventas históricas.
- [ ] El último número no puede disminuir ni reiniciarse.
- [ ] Las configuraciones desactivadas no pueden generar nuevos números.
- [ ] La asignación del número es atómica y segura ante concurrencia.
- [ ] El incremento se revierte si falla la transacción de registro de venta.
- [ ] Se respeta el aislamiento por organización.
- [ ] La migración se aplica únicamente a `optica_test`.
- [ ] Todas las pruebas y el build finalizan correctamente.

## 15. Instrucciones para el agente de implementación

Antes de implementar:

1. Revisar la estructura actual de la solución.
2. Revisar `docs/specs/cliente.md` y otras especificaciones existentes para mantener el formato y convenciones.
3. Revisar las entidades y configuraciones de `Tienda`.
4. Revisar `IUsuarioContext` y las políticas de autorización.
5. Revisar los patrones existentes de entidades, repositorios, casos de uso, DTOs, endpoints y pruebas.
6. Revisar la estrategia actual de transacciones y acceso a PostgreSQL.

Durante la implementación:

- Mantener Clean Architecture.
- No introducir dependencias innecesarias.
- No duplicar validaciones que deban garantizarse mediante restricciones de base de datos.
- No implementar lógica de asignación de correlativo en el frontend.
- No modificar el SPEC de Tienda.
- No implementar funcionalidades fuera del alcance definido.

Al finalizar:

- Crear o actualizar la documentación correspondiente.
- Crear la migración.
- Aplicarla exclusivamente a `optica_test`.
- Ejecutar las pruebas de dominio, aplicación e integración.
- Ejecutar `dotnet build`.
- Informar los archivos modificados, migración creada, pruebas ejecutadas y resultados obtenidos.