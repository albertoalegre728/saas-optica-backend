# SPEC — Empresa Fiscal

## 1. Propósito

`EmpresaFiscal` representa la identidad fiscal mediante la cual una
`Organizacion` realiza sus operaciones de facturación.

Una organización utiliza una empresa fiscal para emitir comprobantes
electrónicos asociados a su RUC.

La EmpresaFiscal contiene la identidad fiscal y la configuración necesaria
para relacionar posteriormente las operaciones de facturación con SUNAT.

Los correlativos y series de comprobantes no forman parte de esta entidad.

---

## 2. Relación con Organización

La relación inicial es:

Organizacion 1 ─── 1 EmpresaFiscal

Una organización puede tener una única empresa fiscal activa en esta
iteración.

Una EmpresaFiscal pertenece exclusivamente a una organización.

La EmpresaFiscal no puede existir sin una organización.

La misma empresa fiscal no se comparte entre organizaciones mediante un
registro global.

---

## 3. Entidad

EmpresaFiscal

├── id
├── organizacion_id
├── ruc
├── razon_social
├── nombre_comercial
├── direccion_fiscal
├── telefono
├── activo
└── fecha_creacion


Observación importante
Estoy usando razon_social en lugar de razon, porque es mucho más claro y consistente con nuestro modelo.
También usaría:
direccion_fiscal

en lugar de simplemente direccion, porque estamos hablando específicamente de la identidad fiscal.
4. RUC
El RUC es obligatorio.
Reglas:
- Debe contener exactamente 11 dígitos.
- Solo se aceptan caracteres ASCII 0-9.
- Se aplica Trim.
- Es único.
- No se realiza consulta externa a SUNAT en esta iteración.
La unicidad debe estar protegida en PostgreSQL.
UNIQUE(ruc)

Como cada RUC representa una identidad fiscal, no tendría sentido permitir que dos registros EmpresaFiscal tengan el mismo RUC.
5. Razón Social
razon_social es obligatoria.
- No puede estar vacía después de Trim.
- Se almacena sin espacios externos.
- Se conserva la capitalización proporcionada.
- No necesita ser globalmente única.
6. Nombre Comercial
nombre_comercial es opcional.
- Se aplica Trim.
- Vacío → null.
- Se conserva la capitalización.
Puede ser diferente de la razón social.
Ejemplo:
razon_social:
GRUPO OPTICO C.T. SOCIEDAD ANONIMA CERRADA

nombre_comercial:
OPTICA BUENA VISION

7. Dirección Fiscal
direccion_fiscal es obligatoria.
- Se aplica Trim.
- No puede quedar vacía.
- No se establece validación específica de formato en esta iteración.
8. Teléfono
telefono es opcional.
- Se aplica Trim.
- Vacío → null.
- No se establece validación específica de formato.
9. Activo
La EmpresaFiscal se crea activa.
activo = true

La desactivación es lógica.
No se elimina físicamente mediante las operaciones normales.
Una EmpresaFiscal inactiva no debe utilizarse para nuevas operaciones de
facturación.
10. FechaCreacion
- Se genera automáticamente.
- Se almacena en UTC.
- No puede ser proporcionada por el cliente.
- No puede modificarse.
11. Credenciales SUNAT
Las credenciales necesarias para operar con SUNAT pertenecen
conceptualmente a la identidad fiscal de la organización.
Sin embargo, no deben mezclarse con los datos públicos de EmpresaFiscal.
Se consideran información sensible.
La configuración deberá contemplar posteriormente:
ConfiguracionSunat
├── empresa_fiscal_id
├── usuario_sol
├── password_sol
├── password_certificado
└── ...

Las credenciales:
- nunca deben aparecer en DTOs normales.
- nunca deben aparecer en respuestas de API.
- nunca deben registrarse en logs.
- nunca deben almacenarse en texto plano si la arquitectura de seguridad
  permite un mecanismo seguro de protección.
- deben gestionarse como secretos.
El certificado digital y su almacenamiento físico quedan fuera de este SPEC.
La configuración concreta de SUNAT se definirá en un SPEC separado.
12. Series y correlativos
Las series y correlativos NO forman parte de EmpresaFiscal.
No se deben almacenar columnas como:
serie_boleta
numero_boleta
serie_factura
numero_factura
serie_nota_credito
numero_nota_credito
...

dentro de EmpresaFiscal.
Esto evita repetir el diseño legacy.
Se modelarán posteriormente mediante una entidad específica para
numeración de comprobantes.
Conceptualmente:
EmpresaFiscal
↓

SerieComprobante
├── tipo_comprobante
├── serie
└── correlativo

La estructura definitiva se definirá en el SPEC correspondiente.
13. Numeración de Notas de Venta / Órdenes de Venta
Las notas de venta u órdenes de venta son operaciones comerciales internas
y no deben mezclarse con la numeración de comprobantes electrónicos SUNAT.
Su numeración se manejará mediante un mecanismo independiente.
Conceptualmente:
Organizacion
    │
    └── NumeracionOperativa
          └── NOTA_VENTA / ORDEN_VENTA
La entidad transaccional correspondiente se definirá posteriormente.
No se agregan campos de notas de venta u órdenes de venta a
EmpresaFiscal.
14. Normalización
Antes de validar y persistir:
ruc               → Trim
razon_social      → Trim
nombre_comercial  → Trim
direccion_fiscal  → Trim
telefono          → Trim

Los campos opcionales vacíos se almacenan como null.
No se modifica la capitalización de los datos.
15. Operaciones
Crear
Crear una EmpresaFiscal asociada a una organización.
Obtener
Obtener la EmpresaFiscal de una organización.
Editar
Permite modificar:
ruc
razon_social
nombre_comercial
direccion_fiscal
telefono

No permite modificar:
id
organizacion_id
fecha_creacion

Desactivar
Cambia:
activo = false

Reactivar
Cambia:
activo = true

16. API
El CRUD pertenece al contexto de la organización.
Ruta:
POST
/api/organizaciones/{organizacionId}/empresa-fiscal
GET
/api/organizaciones/{organizacionId}/empresa-fiscal
PUT
/api/organizaciones/{organizacionId}/empresa-fiscal
PATCH
/api/organizaciones/{organizacionId}/empresa-fiscal/desactivar
PATCH
/api/organizaciones/{organizacionId}/empresa-fiscal/reactivar
No se permite crear una segunda EmpresaFiscal para una organización que ya
tenga una registrada.
17. Aislamiento
Todas las operaciones deben estar limitadas por organización.
Una organización no puede consultar ni modificar la EmpresaFiscal de otra
organización.
Conceptualmente:
empresa_fiscal.organizacion_id == organizacionId
Si no corresponde:
404 Not Found
No se debe revelar información de otra organización.
18. Persistencia
Tabla:
empresa_fiscal
Columnas:
id
organizacion_id
ruc
razon_social
nombre_comercial
direccion_fiscal
telefono
activo
fecha_creacion
Relación:
empresa_fiscal.organizacion_id → organizacion.id
Debe existir:
- FK hacia organización.
- índice sobre organizacion_id.
- UNIQUE sobre ruc.
- restricción que impida más de una EmpresaFiscal por organización.
19. DTOs
CrearEmpresaFiscalDto
ruc
razon_social
nombre_comercial
direccion_fiscal
telefono
EditarEmpresaFiscalDto
ruc
razon_social
nombre_comercial
direccion_fiscal
telefono
EmpresaFiscalDto
id
organizacion_id
ruc
razon_social
nombre_comercial
direccion_fiscal
telefono
activo
fecha_creacion
Las credenciales SUNAT no forman parte de estos DTOs.
20. Errores
Organización inexistente:
404 Not Found
EmpresaFiscal inexistente:
404 Not Found
EmpresaFiscal de otra organización:
404 Not Found
RUC duplicado:
409 Conflict
Organización ya tiene EmpresaFiscal:
409 Conflict
Datos inválidos:
400 Bad Request
Sin autenticación:
401 Unauthorized
Los errores no deben exponer detalles internos de PostgreSQL.
21. Arquitectura
Domain
EmpresaFiscal
Reglas de:
- RUC
- razón social
- estado
- pertenencia a organización
No depende de:
- ASP.NET Core
- EF Core
- PostgreSQL
- HTTP
- JWT
Application
IEmpresaFiscalRepository
EmpresaFiscalService
DTOs
validaciones
casos de uso
Infrastructure
EmpresaFiscalConfiguration
EmpresaFiscalRepository
FK
índices
restricciones
migración
API
EmpresaFiscalController
Debe reutilizar la autenticación y middleware existentes.
El controller debe permanecer delgado.
22. Tests
Domain
Probar:
- creación válida.
- RUC obligatorio.
- RUC válido.
- RUC inválido.
- razón social obligatoria.
- nombre comercial opcional.
- dirección fiscal obligatoria.
- teléfono opcional.
- normalización.
- opcionales → null.
- activo por defecto.
- fecha de creación.
- edición.
- id inmutable.
- organizacion_id inmutable.
- desactivación.
- reactivación.
Application
Probar:
- creación.
- organización inexistente.
- EmpresaFiscal duplicada para organización.
- RUC duplicado.
- obtener.
- inexistente.
- aislamiento por organización.
- edición.
- desactivación.
- reactivación.
Integration
Utilizar PostgreSQL real.
Probar:
- creación persistida.
- FK organización.
- unicidad RUC.
- una EmpresaFiscal por organización.
- listado/obtención.
- edición.
- desactivación.
- reactivación.
- organización inexistente.
- EmpresaFiscal inexistente.
- EmpresaFiscal de otra organización.
- sin JWT → 401.
- JWT inválido/expirado → 401.
No utilizar EF Core InMemory.
23. Fuera de alcance
No implementar en este SPEC:
- Credenciales SUNAT como API de configuración.
- Certificados digitales.
- almacenamiento de certificados.
- envío de comprobantes.
- facturación electrónica.
- Series.
- Correlativos.
- Notas de venta.
- Órdenes de venta.
- Boletas.
- Facturas.
- Notas de crédito.
- Notas de débito.
- Guías.
- Integración directa con SUNAT.
- Usuario SOL en DTOs normales.
- contraseña SOL en DTOs.
- roles.
- permisos.
- usuarios tenant.
- RLS.
- auditoría avanzada.
24. Criterios de aceptación
1. Existe la entidad EmpresaFiscal.
2. Existe la tabla empresa_fiscal.
3. Una EmpresaFiscal pertenece a una organización.
4. Una organización puede tener como máximo una EmpresaFiscal.
5. RUC obligatorio.
6. RUC exactamente de 11 dígitos.
7. RUC único.
8. Razón social obligatoria.
9. Nombre comercial opcional.
10. Dirección fiscal obligatoria.
11. Teléfono opcional.
12. Campos de texto normalizados con Trim.
13. Opcionales vacíos almacenados como null.
14. EmpresaFiscal creada activa.
15. fecha_creacion automática e inmutable.
16. organizacion_id inmutable.
17. Desactivación lógica.
18. Reactivación.
19. Aislamiento por organización.
20. No existen series ni correlativos dentro de EmpresaFiscal.
21. No existen correlativos de notas de venta dentro de EmpresaFiscal.
22. RUC duplicado devuelve 409.
23. Segunda EmpresaFiscal para una organización devuelve 409.
24. Organización inexistente devuelve 404.
25. EmpresaFiscal inexistente devuelve 404.
26. Acceso no autorizado devuelve 401.
27. Los errores no exponen detalles internos de PostgreSQL.
28. Tests de dominio pasan.
29. Tests de aplicación pasan.
30. Tests de integración contra PostgreSQL real pasan.
31. Build sin errores ni advertencias.
32. No se implementan funcionalidades fuera de este SPEC.