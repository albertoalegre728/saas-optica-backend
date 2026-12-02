# SPEC --- Laboratorio

## 1. Propósito

`Laboratorio` representa la clasificación de un `Proveedor` que
suministra lunas oftálmicas a las ópticas.

La entidad `Proveedor` conserva los datos generales y la identidad
fiscal de la empresa. `Laboratorio` identifica cuáles de esos
proveedores participan en el catálogo de laboratorios de lunas de la
plataforma.

No se deben duplicar en `Laboratorio` los datos generales que ya
pertenecen a `Proveedor`, como RUC, razón social, nombre comercial,
dirección o datos de contacto.

Este módulo prepara el modelo para asociar posteriormente productos
comerciales de lunas con un laboratorio. La gestión del catálogo de
productos queda fuera del alcance de esta especificación.

## 2. Entidades

``` text
Proveedor
├── id
├── razon_social
├── ruc
├── nombre_comercial
├── ...
└── activo

Laboratorio
├── id
├── proveedor_id
├── activo
└── fecha_creacion
```

Los nombres definitivos de tablas, propiedades y columnas deben respetar
las convenciones ya existentes en el proyecto.

## 3. Relación con Proveedor

Cada registro de `Laboratorio` debe estar asociado a un único
`Proveedor`.

En el modelo inicial, un proveedor puede tener como máximo un registro
en `Laboratorio`, y un registro de `Laboratorio` no puede existir sin un
proveedor.

La relación se implementa mediante `laboratorio.proveedor_id`, que
referencia `proveedor.id`.

`proveedor_id` debe ser obligatorio y único. Esta restricción evita que
el mismo proveedor sea registrado varias veces como laboratorio.

No se debe crear una tabla de proveedores exclusiva para laboratorios ni
duplicar el proveedor para clasificarlo como laboratorio.

## 4. ProveedorId

`proveedor_id`:

-   Es obligatorio.
-   Debe corresponder a un proveedor existente.
-   No puede modificarse para transferir un perfil de laboratorio a otra
    empresa.
-   Debe tener una restricción de clave foránea hacia `proveedor.id`.
-   Debe tener una restricción única en `laboratorio`.

La aplicación debe validar la existencia del proveedor antes de crear el
registro. La restricción de base de datos sigue siendo obligatoria para
proteger la integridad ante solicitudes concurrentes.

## 5. Proveedor válido

Solo se puede crear un registro de `Laboratorio` para un proveedor que
exista y esté activo globalmente.

La creación de `Laboratorio` no crea ni modifica un `Proveedor`.

Si el proveedor no existe, la operación debe rechazarse con un error de
validación o de recurso no encontrado, siguiendo las convenciones del
proyecto.

Si el proveedor está inactivo, no se permite registrarlo como
laboratorio ni habilitarlo para nuevas operaciones.

## 6. Activo

`activo` indica si el proveedor está habilitado específicamente como
laboratorio en el catálogo de la plataforma.

-   Se crea como `true`.
-   La desactivación es lógica.
-   No se elimina físicamente mediante las operaciones normales.
-   Un laboratorio inactivo no debe estar disponible para nuevas
    asociaciones con productos ni para nuevas operaciones que requieran
    un laboratorio activo.
-   La reactivación solo se permite si el proveedor asociado está activo
    globalmente.

El estado de `Laboratorio` es distinto del estado de `Proveedor`:

-   `Proveedor.activo` determina si la empresa está activa globalmente.
-   `Laboratorio.activo` determina si esa empresa está habilitada en el
    módulo de laboratorios.

Si el proveedor se desactiva globalmente, no debe poder utilizarse
aunque `Laboratorio.activo` continúe en `true`. No es necesario
modificar automáticamente el estado del laboratorio para hacer cumplir
esta regla.

## 7. Fecha de creación

`fecha_creacion`:

-   Se genera automáticamente en el backend.
-   Se almacena en UTC.
-   No puede ser proporcionada por el cliente.
-   No puede modificarse después de crear el registro.

Si el proyecto cuenta con campos de auditoría comunes, deben
reutilizarse sus convenciones.

## 8. Nombre y datos generales

`Laboratorio` no debe almacenar una copia de la razón social ni del
nombre comercial del proveedor.

Al consultar un laboratorio, la API puede devolver los datos del
proveedor asociados, mediante una proyección o DTO, sin duplicarlos en
la base de datos.

Si en el futuro se requiere un nombre de marca o una denominación
específica del laboratorio que sea distinta de los datos del proveedor,
ese requerimiento debe definirse explícitamente antes de añadir campos.

## 9. Unicidad

Debe existir una restricción única sobre `laboratorio.proveedor_id`.

Ejemplo:

``` text
Proveedor id=12 → Laboratorio id=4
```

No se permite crear un segundo registro de `Laboratorio` para el
proveedor `id=12`.

La comprobación en la aplicación mejora el mensaje de error, pero no
reemplaza la restricción única en PostgreSQL.

## 10. Operaciones

### Crear laboratorio

Registra la clasificación de un proveedor existente como laboratorio.

La operación debe:

1.  Validar la solicitud.
2.  Comprobar que el proveedor existe.
3.  Comprobar que el proveedor está activo globalmente.
4.  Comprobar que no existe ya un registro de laboratorio para ese
    proveedor.
5.  Crear el registro de `Laboratorio` con `activo = true` y
    `fecha_creacion` generada por el backend.
6.  Guardar los cambios y devolver el laboratorio creado.

La operación no debe crear, editar ni asociar automáticamente
proveedores con organizaciones.

### Listar laboratorios

Devuelve los laboratorios y los datos del proveedor que el usuario esté
autorizado a consultar.

Debe permitir filtrar por `activo=true` o `activo=false`. El
comportamiento cuando no se indique el filtro debe seguir una convención
consistente con los demás endpoints del proyecto.

### Obtener laboratorio por ID

Devuelve un laboratorio existente y los datos del proveedor asociados
que sean necesarios para la pantalla o proceso solicitados.

### Desactivar laboratorio

Cambia `laboratorio.activo` a `false`.

No debe desactivar ni modificar el proveedor asociado.

### Reactivar laboratorio

Cambia `laboratorio.activo` a `true`, siempre que el proveedor asociado
esté activo globalmente.

### Eliminar

La eliminación física no forma parte de las operaciones normales del
módulo.

## 11. API

Las rutas concretas deben ajustarse al patrón de endpoints existente en
el proyecto. Como propuesta inicial:

Base:

``` text
/api/laboratorios
```

Crear:

``` text
POST /api/laboratorios
```

Listar:

``` text
GET /api/laboratorios
```

Filtro opcional:

``` text
GET /api/laboratorios?activo=true
```

Obtener:

``` text
GET /api/laboratorios/{id}
```

Desactivar:

``` text
PATCH /api/laboratorios/{id}/desactivar
```

Reactivar:

``` text
PATCH /api/laboratorios/{id}/reactivar
```

La API no debe exponer una operación para crear un laboratorio junto con
un proveedor nuevo. El proveedor debe registrarse previamente en el
módulo de proveedores.

## 12. Solicitud para crear

Ejemplo de cuerpo para `POST /api/laboratorios`:

``` json
{
  "proveedorId": 12
}
```

El identificador es ilustrativo. El cliente no debe enviar `id`,
`activo` ni `fechaCreacion`; estos valores los gestiona el backend.

## 13. Respuesta

La respuesta puede incluir el laboratorio creado y una proyección de los
datos de su proveedor, siguiendo las convenciones de DTOs del proyecto.
Por ejemplo:

``` json
{
  "id": 4,
  "proveedorId": 12,
  "razonSocial": "Proveedor de ejemplo S.A.C.",
  "ruc": "20123456789",
  "nombreComercial": "Proveedor de ejemplo",
  "activo": true,
  "fechaCreacion": "2026-10-10T12:00:00Z"
}
```

Los datos y valores son ilustrativos; la respuesta definitiva debe
respetar los nombres, formatos y convenciones que ya utilice la API.

## 14. Autenticación y autorización

Todos los endpoints requieren autenticación válida, conforme al
mecanismo existente en el proyecto.

La creación, desactivación y reactivación deben requerir el permiso
correspondiente para administrar el catálogo de laboratorios.

No se debe asumir que cualquier usuario autenticado tiene permiso para
modificar catálogos globales. Si el mecanismo de permisos todavía no
está implementado, el agente debe documentar la limitación y seguir el
patrón de autorización ya existente, sin inventar roles o claims nuevos.

## 15. Persistencia

Tabla:

``` text
laboratorio
```

Relación:

``` text
laboratorio.proveedor_id → proveedor.id
```

Restricciones:

-   `proveedor_id` obligatorio.
-   Clave foránea hacia `proveedor.id`.
-   Unicidad de `proveedor_id`.
-   `activo` con valor inicial `true`.
-   `fecha_creacion` generada por el backend.

Debe crearse una migración de Entity Framework Core siguiendo las
convenciones del proyecto.

No se deben introducir cambios no relacionados en las tablas de
proveedor u organización.

## 16. DTOs

### CrearLaboratorioDto

Debe contener únicamente:

-   `proveedorId`

No debe aceptar `id`, `activo` ni `fechaCreacion`.

### LaboratorioDto

Debe devolver los datos del laboratorio y, cuando resulte útil, una
proyección de lectura del proveedor asociado.

### Filtros de listado

El filtro `activo` debe ser opcional y admitir valores booleanos válidos
según el patrón de la API.

Los nombres y convenciones definitivos de los DTOs deben seguir los
patrones existentes del proyecto.

## 17. Errores

La API debe responder de manera consistente con el manejo de errores
existente.

Casos que deben cubrirse:

-   Solicitud inválida.
-   Proveedor inexistente.
-   Proveedor inactivo.
-   Proveedor ya registrado como laboratorio.
-   Laboratorio inexistente.
-   Intento de reactivar un laboratorio cuyo proveedor está inactivo.
-   Usuario no autenticado o sin autorización.

La aplicación debe convertir los conflictos de unicidad en respuestas
controladas; no debe devolver excepciones internas ni detalles sensibles
de PostgreSQL.

## 18. Arquitectura

La implementación debe respetar la separación de responsabilidades
existente:

-   **Domain:** entidad `Laboratorio` y reglas propias del dominio.
-   **Application:** casos de uso, validaciones y contratos de
    entrada/salida.
-   **Infrastructure:** configuración de Entity Framework Core,
    persistencia y migración.
-   **API:** endpoints, autenticación/autorización y respuestas HTTP.

Antes de implementar, el agente debe revisar los módulos existentes, en
especial `Proveedor`, para reutilizar sus patrones y evitar duplicar
lógica.

No introducir patrones, paquetes ni abstracciones nuevas sin una
necesidad concreta.

## 19. Pruebas

Agregar pruebas para verificar:

1.  Creación de laboratorio con proveedor existente y activo.
2.  Rechazo cuando el proveedor no existe.
3.  Rechazo cuando el proveedor está inactivo.
4.  Rechazo de un segundo laboratorio para el mismo proveedor.
5.  Listado con y sin filtro de estado.
6.  Consulta por ID.
7.  Desactivación lógica.
8.  Reactivación cuando el proveedor está activo.
9.  Rechazo de reactivación cuando el proveedor está inactivo.
10. Restricciones de persistencia y manejo controlado de conflictos.

Las pruebas deben seguir el framework, estructura y estilo ya utilizados
en el repositorio.

## 20. Fuera de alcance

Esta especificación no incluye:

-   Catálogo de productos o lunas.
-   Precios de compra o venta.
-   Equivalencias entre productos de distintos laboratorios.
-   Catálogo de organizaciones asociadas a cada proveedor.
-   Importación de archivos Excel.
-   Integración externa con laboratorios.
-   Sincronización de catálogos.
-   Datos comerciales que no hayan sido requeridos expresamente.

## 21. Instrucciones de implementación

Antes de modificar código:

1.  Revisar `spec-laboratorio.md`, `spec-proveedor.md` y las
    convenciones actuales del repositorio.
2.  Revisar la entidad y configuración de `Proveedor`, los endpoints
    existentes, los DTOs, la autenticación/autorización y las
    migraciones.
3.  Confirmar los nombres reales de tablas y propiedades antes de crear
    la migración.
4.  Implementar solo el alcance descrito en esta especificación.
5.  No modificar el módulo de proveedores salvo que sea estrictamente
    necesario y esté justificado.
6.  Ejecutar build y pruebas.
7.  Informar los archivos modificados, la migración creada, las pruebas
    ejecutadas y cualquier desviación o decisión pendiente.
