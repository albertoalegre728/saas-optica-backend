# Arquitectura del sistema

## 1. Objetivo

Definir la arquitectura técnica de la plataforma de gestión para ópticas.

La arquitectura debe:

* Mantener separación clara de responsabilidades.
* Facilitar el mantenimiento y evolución del sistema.
* Permitir trabajar con agentes de IA de forma controlada.
* Facilitar pruebas automatizadas.
* Permitir despliegue local mediante Docker.
* Permitir posteriormente despliegue en VPS o cloud.
* Evitar complejidad innecesaria.
* Mantener el dominio independiente de infraestructura y frameworks.

La arquitectura seguirá los principios de Clean Architecture, aplicados de forma pragmática.

---

# 2. Principios arquitectónicos

## 2.1. Simplicidad

La solución debe ser tan simple como sea posible, pero sin sacrificar mantenibilidad.

No se introducirán patrones, abstracciones, servicios o tecnologías únicamente por considerarlos buenas prácticas.

Cada elemento arquitectónico debe responder a una necesidad real del sistema.

---

## 2.2. Modularidad

El sistema estará organizado por responsabilidades.

La arquitectura inicial estará compuesta por:

* Domain.
* Application.
* Infrastructure.
* API.

No se utilizarán microservicios inicialmente.

La aplicación será un **monolito modular**.

---

## 2.3. Independencia del dominio

El dominio no debe depender de:

* ASP.NET Core.
* Entity Framework Core.
* Dapper.
* PostgreSQL.
* Docker.
* HTTP.
* Servicios externos.

El dominio debe representar únicamente las reglas y conceptos propios del negocio.

---

## 2.4. Dependencias hacia el interior

Las dependencias deben apuntar hacia el dominio.

Conceptualmente:

```text
API
 │
 ▼
Application
 │
 ▼
Domain

Infrastructure
 │
 ▼
Application / Domain
```

El dominio no debe conocer las capas externas.

---

# 3. Estructura de la solución

La solución tendrá inicialmente la siguiente estructura:

```text
Optica.sln
│
├── src/
│   │
│   ├── Optica.Api/
│   │
│   ├── Optica.Application/
│   │
│   ├── Optica.Domain/
│   │
│   └── Optica.Infrastructure/
│
└── tests/
    │
    ├── Optica.Domain.Tests/
    │
    └── Optica.Application.Tests/
```

La estructura podrá evolucionar cuando aparezcan necesidades reales.

---

# 4. Domain

Proyecto:

```text
Optica.Domain
```

Responsabilidad:

Representar el dominio del negocio y sus reglas fundamentales.

Puede contener:

* Entidades.
* Value Objects.
* Enumeraciones.
* Reglas de dominio.
* Excepciones específicas del dominio.
* Interfaces de dominio cuando sean necesarias.

No debe contener:

* Controllers.
* EF Core.
* Dapper.
* PostgreSQL.
* HTTP.
* DTOs de API.
* Configuración de ASP.NET Core.
* Dependencias de infraestructura.

Ejemplo:

```text
Optica.Domain/
│
├── Entities/
│   ├── Cliente.cs
│   └── Ocupacion.cs
│
├── ValueObjects/
│
├── Enums/
│
├── Exceptions/
│
└── Interfaces/
```

La estructura interna podrá organizarse posteriormente por módulo cuando el número de entidades aumente.

---

# 5. Application

Proyecto:

```text
Optica.Application
```

Responsabilidad:

Implementar los casos de uso de la aplicación.

Esta capa coordina el comportamiento necesario para ejecutar las operaciones del sistema.

Puede contener:

* Casos de uso.
* Commands.
* Queries.
* DTOs.
* Interfaces de repositorios.
* Interfaces de servicios.
* Validaciones.
* Mapeos.
* Servicios de aplicación.

La capa Application puede depender de Domain.

No debe depender directamente de:

* Controllers.
* PostgreSQL.
* EF Core.
* Dapper.
* Docker.
* Detalles concretos de infraestructura.

Ejemplo:

```text
Optica.Application/
│
├── Clientes/
│   ├── Commands/
│   ├── Queries/
│   ├── DTOs/
│   └── Validators/
│
├── Ocupaciones/
│   ├── Commands/
│   ├── Queries/
│   └── DTOs/
│
└── Common/
```

No se requiere implementar CQRS completo ni MediatR inicialmente.

Si una funcionalidad sencilla puede resolverse directamente mediante un servicio de aplicación, se utilizará esa solución.

---

# 6. Infrastructure

Proyecto:

```text
Optica.Infrastructure
```

Responsabilidad:

Implementar detalles técnicos externos a la lógica de negocio.

Puede contener:

* Entity Framework Core.
* PostgreSQL.
* Dapper.
* Implementaciones de repositorios.
* Configuración de persistencia.
* Migraciones.
* Integraciones externas.
* Servicios de archivos.
* Servicios de correo.
* Implementaciones de almacenamiento.
* Otros servicios técnicos.

Ejemplo:

```text
Optica.Infrastructure/
│
├── Persistence/
│   ├── AppDbContext.cs
│   ├── Configurations/
│   └── Migrations/
│
├── Repositories/
│
├── Reports/
│   └── Dapper/
│
└── ExternalServices/
```

---

# 7. Persistencia

La base de datos principal será:

```text
PostgreSQL
```

Entity Framework Core será utilizado principalmente para:

* Persistencia de entidades.
* Operaciones CRUD.
* Configuración de relaciones.
* Migraciones.
* Transacciones cuando corresponda.

Dapper se utilizará cuando proporcione una ventaja clara, especialmente para:

* Reportes.
* Consultas complejas.
* Consultas de lectura optimizadas.
* Consultas que requieran SQL específico.

No se utilizará Dapper y EF Core simultáneamente para una misma operación sin una razón técnica clara.

---

# 8. EF Core

EF Core será la herramienta principal de persistencia transaccional.

Las configuraciones de entidades deberán mantenerse separadas de las clases de dominio cuando sea necesario para evitar contaminar el dominio con detalles de persistencia.

Ejemplo:

```text
Persistence/
└── Configurations/
    ├── ClienteConfiguration.cs
    └── OcupacionConfiguration.cs
```

Las configuraciones definirán:

* Claves.
* Relaciones.
* Longitudes.
* Restricciones.
* Índices.
* Tipos de datos.

Las migraciones serán administradas mediante EF Core.

---

# 9. Dapper

Dapper se utilizará principalmente para escenarios de lectura y reporting.

Ejemplos:

* Ventas por período.
* Rotación de productos.
* Inventario.
* Utilidad.
* Estadísticas.
* Reportes complejos.

Las consultas SQL complejas deberán permanecer cerca del módulo al que pertenecen y estar documentadas cuando su comportamiento no sea evidente.

No se utilizará Dapper simplemente para evitar EF Core.

---

# 10. API

Proyecto:

```text
Optica.Api
```

Responsabilidad:

Exponer la funcionalidad de la aplicación mediante HTTP/REST.

Puede contener:

* Controllers.
* Configuración de ASP.NET Core.
* Middleware.
* Autenticación.
* Autorización.
* Manejo de errores HTTP.
* OpenAPI/Swagger.
* Configuración de dependencias.

Ejemplo:

```text
Optica.Api/
│
├── Controllers/
├── Middleware/
├── Extensions/
└── Program.cs
```

Los controllers deben ser delgados.

No deben contener reglas complejas del negocio.

El flujo esperado es:

```text
HTTP Request
     │
     ▼
Controller
     │
     ▼
Application
     │
     ▼
Domain
     │
     ▼
Infrastructure
     │
     ▼
PostgreSQL
```

---

# 11. API REST

La API utilizará HTTP/REST inicialmente.

Los endpoints deben representar recursos y operaciones del sistema de forma consistente.

Ejemplo:

```text
GET    /api/clientes
GET    /api/clientes/{id}
POST   /api/clientes
PUT    /api/clientes/{id}
DELETE /api/clientes/{id}
```

La eliminación física no debe utilizarse cuando una entidad tenga historial que deba conservarse.

En esos casos se utilizarán operaciones de desactivación o anulación según las reglas del dominio.

---

# 12. DTOs

Los DTOs se utilizarán para separar el contrato de la API de las entidades internas.

No se expondrán directamente las entidades de dominio como respuesta de la API.

Ejemplo:

```text
Cliente
   │
   ▼
ClienteResponse
```

Los DTOs deberán contener únicamente la información necesaria para el caso de uso correspondiente.

---

# 13. Validación

La validación se dividirá según su naturaleza.

## Validación de entrada

Validaciones relacionadas con la solicitud HTTP pueden realizarse en Application.

Ejemplos:

* Campos obligatorios.
* Longitud.
* Formato.
* Valores permitidos.

## Reglas de dominio

Las reglas que representan invariantes del negocio deben pertenecer al dominio o estar protegidas por la capa de aplicación según corresponda.

Ejemplo:

> Una ocupación no puede tener un nombre duplicado.

La validación de entrada no reemplaza las reglas del dominio.

---

# 14. Transacciones

Las operaciones que modifiquen varias entidades y deban ejecutarse como una unidad deben utilizar transacciones.

Ejemplo:

```text
Registrar venta
      │
      ├── Crear venta
      ├── Crear detalles
      ├── Actualizar inventario
      └── Registrar movimiento
```

Si una operación falla, las modificaciones que formen parte de la misma transacción deben revertirse.

La estrategia concreta de transacciones se definirá en Application/Infrastructure según el caso de uso.

---

# 15. Autenticación y autorización

La API tendrá autenticación y autorización.

La implementación concreta se definirá mediante una decisión arquitectónica independiente antes de implementar el módulo de usuarios.

El dominio no debe depender directamente del mecanismo de autenticación.

La autorización debe poder determinar:

* Quién es el usuario.
* Qué rol tiene.
* Qué permisos posee.
* Qué tienda puede administrar.

---

# 16. Multi-tienda

El sistema debe diseñarse considerando múltiples tiendas.

La primera implementación puede utilizar una sola tienda.

Sin embargo, las entidades operativas que dependan de una tienda deben poder asociarse a ella.

Ejemplo:

```text
Empresa
 ├── Tienda A
 ├── Tienda B
 └── Tienda C
```

No se implementará infraestructura multi-tenant compleja inicialmente.

El soporte inicial será multi-tienda dentro de una misma instalación.

---

# 17. Integraciones externas

Las integraciones externas deben permanecer aisladas del dominio.

Ejemplos:

* SUNAT.
* Servicios de correo.
* Almacenamiento externo.
* Servicios de notificación.

El dominio no debe depender directamente de un proveedor externo.

Las integraciones deben implementarse mediante interfaces y adaptadores en Infrastructure cuando corresponda.

---

# 18. Generación de documentos

La generación de documentos PDF utilizará QuestPDF cuando corresponda.

La generación de documentos debe estar separada de la lógica principal del dominio.

Los datos necesarios para generar un documento deben provenir de un caso de uso o servicio de aplicación.

---

# 19. Frontend

El cliente principal será desarrollado utilizando:

```text
Kotlin Multiplatform
Compose Multiplatform
```

El frontend consumirá la API de .NET 10.

Arquitectura inicial del frontend:

```text
UI
 │
 ▼
ViewModel / Presentation
 │
 ▼
Use Case
 │
 ▼
Repository
 │
 ▼
API Client
 │
 ▼
.NET 10 API
```

La implementación detallada del frontend se documentará posteriormente.

---

# 20. Diseño UI

Stitch podrá utilizarse para generar conceptos y diseños iniciales de las interfaces.

Los diseños deberán adaptarse a:

* Kotlin.
* Compose.
* Desktop.
* Android.
* Usabilidad real del sistema.

El diseño generado por herramientas de IA no constituye automáticamente la arquitectura de UI.

---

# 21. Testing

El proyecto utilizará TDD de forma pragmática.

Se priorizarán pruebas para:

* Reglas de negocio.
* Casos de uso.
* Operaciones críticas.
* Inventario.
* Ventas.
* Caja.
* Transferencias.
* Facturación.
* Integraciones importantes.

No todas las líneas de código requieren una prueba individual.

La cobertura de pruebas debe concentrarse en comportamiento y riesgo.

---

# 22. Tests de dominio

Proyecto:

```text
Optica.Domain.Tests
```

Contendrá pruebas de:

* Entidades.
* Value Objects.
* Reglas de dominio.
* Validaciones que pertenezcan al dominio.

Los tests de dominio deben ejecutarse sin depender de PostgreSQL.

---

# 23. Tests de aplicación

Proyecto:

```text
Optica.Application.Tests
```

Contendrá pruebas de:

* Casos de uso.
* Validaciones.
* Reglas de aplicación.
* Coordinación entre componentes.

Cuando sea necesario se utilizarán mocks/fakes para aislar infraestructura.

No se deben utilizar mocks excesivamente complejos.

---

# 24. Tests de integración

Posteriormente se podrá incorporar:

```text
Optica.IntegrationTests
```

para validar:

```text
API
 ↓
Application
 ↓
Infrastructure
 ↓
PostgreSQL
```

Estos tests podrán utilizar una instancia de PostgreSQL dedicada a pruebas.

No son requisito para el primer bootstrap del proyecto.

---

# 25. Docker

La aplicación debe poder ejecutarse mediante Docker.

Inicialmente se contempla:

```text
Docker
├── API
├── PostgreSQL
└── Nginx
```

El entorno de desarrollo puede utilizar Docker Compose.

La infraestructura debe permitir ejecutar el sistema:

* En un servidor local.
* En un VPS.
* En un entorno cloud.

El código de negocio no debe depender del entorno donde se ejecuta.

---

# 26. Configuración

Las configuraciones específicas del entorno no deben almacenarse directamente en el código fuente.

Ejemplos:

* Connection strings.
* Secretos.
* JWT keys.
* Credenciales.
* URLs externas.

Se utilizarán mecanismos de configuración de ASP.NET Core y variables de entorno.

Los secretos no deben almacenarse en Git.

---

# 27. Logging y observabilidad

La aplicación debe generar logs suficientes para diagnosticar errores.

Los logs deben permitir identificar:

* Fecha/hora.
* Nivel.
* Operación.
* Usuario cuando corresponda.
* Identificador de correlación cuando sea necesario.
* Error y contexto técnico.

No deben registrarse datos sensibles innecesarios.

La observabilidad avanzada se incorporará cuando exista una necesidad real.

---

# 28. Manejo de errores

La API utilizará un mecanismo centralizado para manejar errores.

Los errores deben transformarse en respuestas HTTP consistentes.

No se deben exponer:

* Stack traces.
* Connection strings.
* Secretos.
* Información interna de infraestructura.

Los errores de negocio deben diferenciarse de errores técnicos.

---

# 29. Seguridad

Principios mínimos:

* Autenticación segura.
* Autorización basada en roles/permisos.
* Contraseñas almacenadas mediante hashing seguro.
* Protección de secretos.
* Validación de entrada.
* Control de acceso por tienda.
* HTTPS en producción.
* Logs sin información sensible.
* Backups protegidos.

Las decisiones concretas de seguridad se documentarán en ADRs cuando corresponda.

---

# 30. Backups

La base de datos debe contar con backups automáticos.

La estrategia inicial contempla:

```text
Servidor local
      │
      ▼
Backup automático
      │
      ▼
Almacenamiento externo
```

Los backups no deben depender exclusivamente del servidor donde se ejecuta PostgreSQL.

La estrategia concreta de frecuencia, retención, cifrado y restauración se definirá antes de la primera instalación productiva.

---

# 31. Despliegue inicial

El primer entorno productivo podrá ejecutarse en un servidor local económico.

Arquitectura:

```text
Servidor
│
├── Linux
├── Docker
│
├── Nginx
├── .NET 10 API
└── PostgreSQL
```

Posteriormente podrá migrarse a un VPS o cloud sin modificar la lógica de negocio.

---

# 32. Monolito modular

La primera versión será un monolito modular.

Esto significa:

* Una API.
* Una base de datos.
* Un despliegue principal.
* Módulos internos separados por responsabilidad.

No se utilizarán microservicios inicialmente.

Los módulos podrán evolucionar independientemente dentro del monolito.

Solo se evaluará una separación física en servicios si existe una necesidad real de:

* Escalabilidad independiente.
* Aislamiento.
* Disponibilidad.
* Seguridad.
* Organización del equipo.
* Requerimientos externos.

---

# 33. Organización por módulos

A medida que el sistema crezca, las capas podrán organizar su código por módulo.

Ejemplo:

```text
Optica.Application/
├── Clientes/
├── Ocupaciones/
├── Productos/
├── Inventario/
├── Movimientos/
├── Transferencias/
├── Ventas/
├── Caja/
└── Reportes/
```

Esto permitirá mantener relacionado el código de cada funcionalidad sin romper la separación arquitectónica.

---

# 34. Reglas para agentes de IA

Los agentes deben respetar esta arquitectura.

Antes de modificar código deben consultar:

```text
AGENTS.md
stack.md
vision.md
docs/domain.md
docs/architecture.md
docs/specs/
docs/decisions/
```

Antes de implementar una funcionalidad:

1. Identificar la SPEC correspondiente.
2. Verificar los criterios de aceptación.
3. Revisar las reglas de dominio.
4. Proponer un plan cuando el cambio sea significativo.
5. Implementar únicamente el alcance definido.
6. Ejecutar los tests.
7. Ejecutar el build.
8. Revisar los cambios.
9. Informar cualquier desviación respecto a la arquitectura.

Los agentes no deben introducir una nueva tecnología o patrón arquitectónico sin justificarlo.

---

# 35. Evolución de la arquitectura

La arquitectura no se considera inmutable.

Los cambios importantes deben estar justificados por una necesidad real.

Cuando una decisión tenga impacto significativo sobre:

* Persistencia.
* Seguridad.
* Infraestructura.
* Arquitectura.
* Integraciones.
* Escalabilidad.

debe documentarse mediante un Architecture Decision Record (ADR).

Ejemplo:

```text
docs/decisions/
├── ADR-001-postgresql.md
├── ADR-002-clean-architecture.md
└── ADR-003-authentication.md
```

---

# 36. Regla principal

La arquitectura debe servir al producto.

No se debe implementar complejidad anticipando problemas que todavía no existen.

La solución debe evolucionar de acuerdo con las necesidades reales del negocio.

> Construir lo necesario, mantenerlo simple y permitir que la arquitectura evolucione cuando el producto lo requiera.
