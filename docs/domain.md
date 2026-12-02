# Dominio del sistema de gestión para ópticas

## 1. Propósito

Este documento describe los conceptos, entidades, relaciones y reglas generales del negocio que debe soportar la plataforma de gestión para ópticas.

El documento representa el conocimiento funcional del negocio y no define detalles específicos de implementación, base de datos, framework o interfaz de usuario.

Las especificaciones funcionales de cada módulo se documentarán posteriormente en `docs/specs/`.

---

# 2. Alcance del dominio

El sistema debe permitir gestionar principalmente:

* Productos y monturas.
* Familias de productos.
* Marcas y modelos.
* Inventario.
* Entradas y salidas de mercadería.
* Movimientos de inventario.
* Transferencias entre tiendas.
* Ventas.
* Clientes.
* Historias/atenciones relacionadas con clientes.
* Caja.
* Proveedores.
* Usuarios y permisos.
* Reportes.
* Comprobantes de venta.
* Integración con SUNAT cuando corresponda.

El sistema debe poder funcionar inicialmente en una instalación local y posteriormente evolucionar hacia instalaciones multi-sucursal y/o cloud.

---

# 3. Conceptos principales

## 3.1. Tienda

Representa un establecimiento físico perteneciente a la empresa.

Una empresa puede tener una o varias tiendas.

Una tienda puede:

* Mantener inventario.
* Registrar ventas.
* Recibir mercadería.
* Enviar mercadería a otra tienda.
* Registrar movimientos de caja.
* Consultar información correspondiente a su operación.

---

## 3.2. Producto

Representa un artículo comercializado por la óptica.

Ejemplos:

* Monturas.
* Lentes.
* Accesorios.
* Otros productos comercializados por la empresa.

Un producto puede tener información como:

* Código.
* Descripción.
* Familia.
* Marca.
* Modelo.
* Diseño.
* Color.
* Género.
* Precio de compra.
* Precio de venta.
* Estado.
* Fotografía.
* Características comerciales.

El producto constituye una de las entidades centrales del sistema.

---

## 3.3. Montura

Una montura es un tipo de producto utilizado para la comercialización de armazones ópticos.

Las monturas pueden clasificarse mediante diferentes características comerciales:

* Marca.
* Modelo.
* Diseño.
* Color.
* Género.
* Material.
* Tecnología.
* Tipo de uso.
* Índice u otras características cuando correspondan.

El sistema debe permitir consultar la disponibilidad de monturas y su historial de movimientos y ventas.

---

## 3.4. Familia

Permite clasificar productos dentro de una categoría comercial.

Ejemplos:

* Monturas.
* Lentes.
* Accesorios.
* Otros.

Un producto pertenece a una familia.

La familia puede utilizarse para:

* Clasificación.
* Filtros.
* Reportes.
* Análisis de ventas.
* Análisis de inventario.

---

## 3.5. Marca

Representa la marca comercial de un producto.

Una marca puede tener múltiples modelos o productos asociados.

---

## 3.6. Modelo

Representa el modelo comercial de un producto.

Un modelo puede estar relacionado con una marca.

---

## 3.7. Diseño

Representa una característica de diseño del producto o montura.

Puede utilizarse para clasificar y filtrar productos.

---

# 4. Inventario

El inventario representa las existencias disponibles de productos en cada tienda.

El stock puede modificarse como consecuencia de operaciones como:

* Entrada de mercadería.
* Venta.
* Salida.
* Transferencia.
* Ajuste.
* Anulación de una operación cuando corresponda.

El sistema debe mantener trazabilidad de los movimientos que afectan al inventario.

---

# 5. Movimiento de inventario

Un movimiento representa una operación que modifica o registra el movimiento de productos.

Entre los principales tipos de movimiento pueden existir:

* Entrada.
* Salida.
* Transferencia.
* Ajuste.
* Otros movimientos definidos por el negocio.

Cada movimiento debe permitir conocer, cuando corresponda:

* Producto.
* Cantidad.
* Fecha.
* Tienda de origen.
* Tienda de destino.
* Usuario responsable.
* Motivo.
* Documento relacionado.
* Estado.

Los movimientos históricos deben conservarse para permitir auditoría y generación de reportes.

---

# 6. Entrada de mercadería

Representa el ingreso de productos a una tienda.

Una entrada normalmente se origina por la recepción de mercadería proveniente de un proveedor u otra fuente autorizada.

Una entrada puede registrar:

* Producto.
* Cantidad.
* Precio de compra.
* Precio de venta.
* Movimiento asociado.
* Fecha de ingreso.

Las entradas forman parte del historial de inventario del producto.

---

# 7. Salida de mercadería

Representa la disminución de inventario por una operación distinta de una venta, cuando corresponda.

Puede utilizarse para:

* Transferencias.
* Ajustes.
* Devoluciones.
* Productos retirados.
* Otras operaciones definidas por el negocio.

Debe quedar registrada como movimiento.

---

# 8. Transferencia

Una transferencia representa el traslado de productos entre tiendas.

Una transferencia tiene:

* Tienda origen.
* Tienda destino.
* Productos.
* Cantidades.
* Fecha.
* Usuario responsable.
* Estado.
* Movimientos asociados.

Conceptualmente:

```text
Tienda A
   │
   │ transferencia
   ▼
Tienda B
```

La transferencia debe producir los movimientos de inventario correspondientes.

---

# 9. Venta

Una venta representa una operación comercial realizada por una tienda.

Una venta puede contener:

* Cliente.
* Fecha.
* Tienda.
* Productos.
* Cantidades.
* Precios.
* Descuentos cuando correspondan.
* Total.
* Forma de pago.
* Usuario responsable.
* Información del comprobante.
* Estado.

Una venta normalmente genera una disminución del inventario.

---

# 10. Detalle de venta

Representa cada producto incluido en una venta.

Debe permitir registrar como mínimo:

* Producto.
* Cantidad.
* Precio.
* Subtotal.
* Descuento cuando corresponda.
* Estado.

Una venta contiene uno o varios detalles.

```text
Venta
 ├── Detalle
 │    └── Producto
 ├── Detalle
 │    └── Producto
 └── Detalle
      └── Producto
```

---

# 11. Cliente

Cliente

Un cliente representa al receptor de productos o servicios
de la óptica.

Un cliente puede corresponder a:

- Persona natural.
- Empresa/persona jurídica.
- Persona natural que utiliza RUC para operaciones comerciales.

El cliente se almacena en una única entidad.

La identificación se realiza mediante:

- Tipo de documento.
- Número de documento.

Los datos de identificación pueden incluir:

- Nombres.
- Apellido paterno.
- Apellido materno.
- Razón social.

La información de facturación histórica debe conservarse
en el comprobante emitido y no depender exclusivamente
de los datos actuales del cliente.
---

# 12. Historia / atención

Representa información relacionada con la atención del cliente en la óptica.

Puede incluir información clínica o comercial relacionada con la atención, según las funcionalidades del sistema.

La información exacta que debe almacenarse será definida en la especificación correspondiente del módulo.

Por tratarse potencialmente de información sensible, el acceso debe estar controlado mediante permisos.

---

# 13. Caja

La caja representa el control de movimientos monetarios asociados a la operación de una tienda.

Puede registrar:

* Apertura.
* Ingresos.
* Egresos.
* Ventas.
* Formas de pago.
* Cierre.
* Diferencias de caja.

Las reglas exactas de apertura y cierre serán definidas en la especificación del módulo de caja.

---

# 14. Proveedor

Representa una empresa o persona que suministra productos a la óptica.

Puede estar relacionado con:

* Entradas de mercadería.
* Compras.
* Documentos de adquisición.
* Historial de productos adquiridos.

---

# 15. Usuario

Representa a una persona autorizada para utilizar el sistema.

Un usuario puede tener:

* Credenciales.
* Rol.
* Permisos.
* Tienda asignada.
* Estado.

Los permisos determinan qué operaciones puede realizar el usuario.

---

# 16. Comprobante

Representa un documento asociado a una operación comercial.

Dependiendo de la operación puede existir:

* Boleta.
* Factura.
* Nota de crédito.
* Otros documentos soportados por el sistema.

Cuando corresponda, el sistema podrá integrarse con SUNAT para la emisión y consulta de comprobantes electrónicos.

La integración con SUNAT debe mantenerse aislada del núcleo del dominio para evitar que la lógica específica del proveedor externo contamine las reglas principales del negocio.

---

# 17. Reportes

Los reportes permiten transformar la información operativa del sistema en información útil para la gestión.

Entre los posibles reportes:

* Ventas por período.
* Ventas por tienda.
* Ventas por producto.
* Ventas por familia.
* Rotación de productos.
* Inventario.
* Movimientos.
* Transferencias.
* Utilidad.
* Productos con bajo stock.
* Productos sin movimiento.
* Compras.
* Caja.

Los reportes no deben modificar información operativa.

Los reportes complejos pueden utilizar consultas SQL optimizadas mediante Dapper cuando EF Core no sea la alternativa más conveniente.

---

# 18. Rotación de productos

La rotación permite analizar el tiempo transcurrido entre el ingreso registrado de un producto y su venta.

Para las monturas, normalmente un código/producto representa una unidad física y suele registrarse una única entrada.

Por este motivo, inicialmente no se implementará trazabilidad por lote o FIFO para determinar exactamente qué unidad física fue vendida.

El análisis de rotación utilizará la información histórica de entradas y ventas disponible en el sistema.

Si posteriormente el negocio requiere trazabilidad por unidades, lotes o múltiples entradas del mismo producto, dicha funcionalidad podrá incorporarse mediante una especificación independiente.

---

# 19. Estado de las entidades

Las entidades que tengan historial operativo no deben eliminarse físicamente cuando la eliminación provoque pérdida de trazabilidad.

Cuando corresponda, se utilizará un estado para representar situaciones como:

* Activo.
* Inactivo.
* Anulado.
* Eliminado lógicamente.

La eliminación física solamente debe utilizarse cuando no exista dependencia histórica o funcional que requiera conservar el registro.

---

# 20. Trazabilidad

Las operaciones importantes deben permitir identificar:

* Qué ocurrió.
* Cuándo ocurrió.
* Qué usuario lo realizó.
* Sobre qué entidad ocurrió.
* Qué tienda estuvo involucrada.
* Qué documento u operación originó el cambio.

La trazabilidad es especialmente importante para:

* Inventario.
* Ventas.
* Transferencias.
* Caja.
* Anulaciones.
* Comprobantes.

---

# 21. Multi-tienda

El sistema debe considerar desde su diseño la posibilidad de trabajar con múltiples tiendas.

Una instalación puede comenzar con una sola tienda, pero el modelo de dominio no debe impedir posteriormente incorporar:

```text
Empresa
 ├── Tienda 1
 ├── Tienda 2
 └── Tienda 3
```

El inventario y las operaciones comerciales deben poder asociarse a una tienda.

---

# 22. Instalación local y cloud

El dominio debe ser independiente de la infraestructura donde se ejecute.

El mismo sistema debe poder desplegarse inicialmente en:

```text
Servidor local
    │
    └── Docker
```

y posteriormente:

```text
VPS / Cloud
    │
    └── Docker
```

La lógica de negocio no debe depender de que el sistema se encuentre en un servidor local o en la nube.

---

# 23. Principios del dominio

Las siguientes reglas deben guiar el desarrollo:

1. El dominio representa las necesidades reales de una óptica.
2. Las reglas de negocio deben estar explícitas.
3. Las operaciones históricas deben conservar trazabilidad.
4. No se debe eliminar información histórica innecesariamente.
5. La complejidad debe introducirse solamente cuando exista una necesidad real.
6. No implementar funcionalidades únicamente porque sean técnicamente posibles.
7. La solución debe poder evolucionar desde una tienda pequeña hacia múltiples tiendas.
8. La infraestructura no debe dictar las reglas del negocio.
9. Los agentes de IA deben respetar este documento y las especificaciones funcionales.
10. Los cambios importantes en las reglas del negocio deben reflejarse en la documentación.
11. Las decisiones técnicas deben documentarse separadamente en `docs/decisions/`.
12. Las especificaciones concretas de cada módulo deben mantenerse en `docs/specs/`.

---

# 24. Relación con las especificaciones

Este documento define el contexto general del dominio.

No debe utilizarse como sustituto de las especificaciones detalladas.

La estructura esperada será:

```text
docs/
├── domain.md
│
└── specs/
    ├── productos.md
    ├── inventario.md
    ├── movimientos.md
    ├── transferencias.md
    ├── ventas.md
    ├── clientes.md
    ├── historias.md
    ├── caja.md
    ├── usuarios.md
    └── reportes.md
```

Cada especificación debe definir:

* Objetivo.
* Alcance.
* Reglas de negocio.
* Casos de uso.
* Datos involucrados.
* Criterios de aceptación.
* Casos límite.
* Pruebas requeridas.

La implementación debe derivarse de estas especificaciones y no al contrario.
