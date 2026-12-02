# SPEC: Catálogo MotivoAnulacionVenta

> **Nota de implementación (2026-10-30).** Catálogo global implementado. Decisiones y contrato real en `docs/analisis/motivo-anulacion-venta.md`: `nombre` `text` con `Trim` y capitalización preservada, unicidad global `lower(nombre)`, nuevos motivos activos, listado con filtro `activo`, lectura `[Authorize]` y escritura `Platform`. Sin catálogo inicial ni FK a Venta. Migración `20261030020503_AddMotivoAnulacionVenta`, aplicada únicamente en `optica_test`.

## 1. Propósito

Implementar el catálogo global `MotivoAnulacionVenta` en Optica para
registrar las razones por las que se anula una venta. El catálogo
permitirá que las anulaciones tengan un motivo estructurado, consultable
en el historial comercial y útil para revisiones administrativas.

Esta SPEC cubre únicamente el catálogo. La entidad `Venta`, su FK al
motivo y el flujo de anulación quedan fuera de alcance y se
implementarán en la SPEC de Ventas.

## 2. Alcance

Incluye: - Entidad de dominio `MotivoAnulacionVenta`. - Persistencia
mediante EF Core y PostgreSQL. - Servicio de aplicación, repositorio y
DTOs siguiendo los patrones existentes. - Endpoints para listar,
consultar, crear, actualizar, desactivar y reactivar motivos. -
Validaciones, autorización, aislamiento, pruebas y migración.

No incluye: - Entidad `Venta` ni la FK desde `Venta`. - Implementación
del flujo de anulación. - Reversos o devoluciones de movimientos
financieros. - Sembrado de un catálogo definitivo de motivos sin
aprobación explícita de la lista inicial.

## 3. Entidad

Nombre: `MotivoAnulacionVenta`

Campos:

  -----------------------------------------------------------------------
  Campo                   Tipo lógico             Regla
  ----------------------- ----------------------- -----------------------
  `id`                    entero                  Clave primaria
                                                  autogenerada.

  `nombre`                texto                   Obligatorio, no vacío
                                                  después de normalizar
                                                  espacios.

  `activo`                booleano                Obligatorio; valor
                                                  inicial `true`.

  `fecha_creacion`        fecha y hora con zona   Obligatoria; generada
                                                  al crear el registro.
  -----------------------------------------------------------------------

La configuración concreta de longitudes, nombres físicos y precisión
temporal debe seguir las convenciones de las entidades y configuraciones
existentes en Optica.

## 4. Catálogo global

El catálogo es global: - No contiene `organizacion_id` ni `tienda_id`. -
No pertenece a una organización ni a una tienda. - Todas las tiendas
autorizadas utilizan el mismo catálogo. - No se debe filtrar por
organización o tienda.

## 5. Normalización del nombre

Al crear o actualizar: - Eliminar espacios en blanco al inicio y al
final. - Rechazar nombres vacíos después del recorte. - Conservar la
capitalización introducida por el usuario. - No aplicar automáticamente
reglas de título o mayúsculas. - La comparación de unicidad no distingue
mayúsculas de minúsculas.

No se deben introducir reglas adicionales de normalización sin respaldo
en los patrones existentes del proyecto.

## 6. Unicidad

`nombre` debe ser único globalmente sin distinguir mayúsculas de
minúsculas, siguiendo el patrón aplicado a `MedioPago`.

La unicidad incluye registros activos e inactivos. Desactivar un motivo
no libera su nombre para crear otro duplicado.

Implementar la garantía en PostgreSQL mediante un índice único sobre
`lower(nombre)`, usando la convención de nombres de índices del
proyecto. La validación de aplicación puede proporcionar un error más
claro, pero no reemplaza la restricción de base de datos.

## 7. Estado activo

-   Los registros nuevos se crean con `activo = true`.
-   Un motivo activo puede seleccionarse para nuevas anulaciones.
-   Un motivo inactivo no se ofrece para nuevas anulaciones.
-   Un motivo inactivo puede seguir apareciendo en consultas históricas
    para explicar una venta previamente anulada.
-   La desactivación no elimina ni modifica el historial.
-   No se permite eliminación física mediante la API.

## 8. Fecha de creación

`fecha_creacion` se asigna al crear el registro, siguiendo la convención
del proyecto para fechas de auditoría.

Las actualizaciones de nombre o estado no deben cambiar
`fecha_creacion`.

## 9. Operaciones de aplicación

Implementar operaciones equivalentes a los servicios de catálogo
existentes: - Listar motivos. - Obtener un motivo por ID. - Crear
motivo. - Actualizar nombre. - Desactivar motivo. - Reactivar motivo.

No implementar borrado físico.

La implementación debe reutilizar las convenciones de nombres,
respuestas, errores, validación, paginación si existe y estructura de
servicios/repositories del proyecto. No crear una arquitectura paralela
para este catálogo.

## 10. API propuesta

Seguir las convenciones de rutas y respuestas de `MediosPagoController`.
La propuesta de rutas es: - `GET /api/motivos-anulacion-venta` -
`GET /api/motivos-anulacion-venta/{id}` -
`POST /api/motivos-anulacion-venta` -
`PUT /api/motivos-anulacion-venta/{id}` -
`PATCH /api/motivos-anulacion-venta/{id}/desactivar` -
`PATCH /api/motivos-anulacion-venta/{id}/reactivar`

Si los catálogos existentes utilizan una convención distinta para
desactivar/reactivar o para los nombres de rutas, mantener la convención
existente en lugar de imponer esta propuesta.

El listado puede admitir `?activo=true|false`. Si se omite el filtro,
devolver todos los registros, activos e inactivos, salvo que el patrón
actual de catálogos establezca otra conducta. Las pantallas que
seleccionan un motivo para una nueva anulación deben solicitar
únicamente activos.

## 11. DTOs

Definir DTOs separados para lectura, creación y actualización siguiendo
el patrón de `MedioPago`.

Los DTOs de lectura deben exponer: - `id` - `nombre` - `activo` -
`fechaCreacion`

Los DTOs de creación/actualización no deben aceptar `id` ni permitir que
el cliente asigne `fechaCreacion`.

En creación, el backend asigna `activo = true`; no permitir crear
directamente un motivo inactivo salvo que los patrones de catálogo
existentes exijan explícitamente otra conducta.

## 12. Autenticación y autorización

Revisar el controlador y las políticas existentes de `MedioPago` y
aplicar el mismo patrón: - Lecturas para usuarios autenticados. -
Escrituras restringidas a la política `Platform`, si esa es la regla
vigente para los catálogos globales.

No inventar una política nueva ni relajar las autorizaciones existentes.

## 13. Errores y validaciones

Manejar de forma consistente con el proyecto: - ID inexistente:
respuesta de no encontrado. - Nombre vacío: error de validación. -
Nombre duplicado, incluyendo diferencias solo de mayúsculas/minúsculas:
conflicto de negocio. - Intento de borrar físicamente: operación no
expuesta. - Usuario no autenticado o sin autorización: respuestas
coherentes con las políticas existentes.

La aplicación debe manejar también la posible violación del índice único
por solicitudes concurrentes y convertirla al error de dominio/API
establecido en el proyecto.

## 14. Persistencia y migración

-   Agregar la entidad y su configuración EF Core.
-   Agregar `DbSet` al `AppDbContext`.
-   Registrar repositorio y servicio en DI.
-   Crear una migración para la tabla y el índice único.
-   Aplicar y validar la migración únicamente en `optica_test`.
-   No aplicar migraciones ni ejecutar operaciones destructivas contra
    la base de datos `optica`.

No modificar tablas de Ventas, porque todavía no forman parte de esta
implementación.

## 15. Sembrado inicial

No agregar una lista definitiva de motivos hasta que el usuario la
confirme.

Si el proyecto requiere datos de catálogo para pruebas, utilizar datos
explícitos en fixtures de integración sin asumir que son el catálogo
oficial de producción. Cualquier seeder de aplicación debe ser
idempotente y seguir el patrón existente de seeders de catálogos
globales.

## 16. Pruebas de dominio y aplicación

Cubrir, según las convenciones de pruebas existentes: - Creación con
nombre válido. - Rechazo de nombre vacío o compuesto solo por
espacios. - Recorte de espacios al inicio y al final. - Conservación de
la capitalización. - Actualización del nombre. - Desactivación y
reactivación. - Rechazo de duplicados sin distinguir
mayúsculas/minúsculas. - Un motivo inactivo conserva su identidad y
puede consultarse. - Los cambios no modifican `fecha_creacion`.

## 17. Pruebas de integración

Utilizar PostgreSQL real a través de la infraestructura de integración
existente; no usar EF Core InMemory como sustituto de pruebas de
integración.

Cubrir: - CRUD permitido según autorización. - Listado y filtro por
activo. - Consulta de registro inexistente. - Conflicto de nombre
duplicado, incluyendo diferencia de capitalización. - Restricción de
unicidad en la base de datos. - Persistencia de desactivación y
reactivación. - Migración y configuración correctas en `optica_test`.

## 18. Criterios de aceptación

-   El catálogo se implementa como entidad global.
-   Los nombres son obligatorios y únicos sin distinguir
    mayúsculas/minúsculas, incluso si el registro está inactivo.
-   Los motivos nuevos quedan activos.
-   No hay eliminación física.
-   La API y la autorización siguen las convenciones existentes de
    Optica.
-   La migración se prueba únicamente en `optica_test`.
-   Build y pruebas relevantes pasan sin errores.
-   No se implementa la FK desde `Venta` ni el flujo de anulación en
    esta fase.

## 19. Instrucciones para el agente de implementación

Antes de modificar código: 1. Inspeccionar `docs/specs/cliente.md`,
`docs/specs/medios-pago.md` y el código implementado de `MedioPago`. 2.
Revisar las convenciones actuales de servicios, repositorios, DTOs,
controllers, autorización, errores, migraciones y pruebas. 3. Reutilizar
los patrones existentes; no duplicar abstracciones ni inventar
convenciones nuevas. 4. Implementar solo el alcance de esta SPEC. 5.
Ejecutar build y pruebas pertinentes. 6. Confirmar que la migración se
aplicó únicamente a `optica_test` y que `optica` no fue modificada. 7.
Informar archivos modificados, migración creada, pruebas ejecutadas y
resultados.

## 20. Fuera de alcance

-   `Venta`, `DetalleVenta` y su FK al motivo.
-   Flujo de anulación de una venta.
-   Reembolsos, reversos o ajustes financieros.
-   Integración con `MovimientoFinanciero`.
-   Catálogo oficial de motivos iniciales, hasta que el usuario confirme
    la lista.
