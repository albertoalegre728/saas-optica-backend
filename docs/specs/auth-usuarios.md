# SPEC: Autenticación de usuarios de organización mediante JWT

## 1. Objetivo

Revisar, completar y validar la autenticación de usuarios pertenecientes a una organización en el backend de Óptica, desarrollado con .NET 10 y ASP.NET Core.

La autenticación debe permitir que un usuario inicie sesión con su nombre de usuario y contraseña, y que el backend emita un JWT que contenga su identificador y el identificador de la organización a la que pertenece.

El sistema debe mantener separada la autenticación de usuarios de organización de la autenticación de administradores de plataforma.

## 2. Instrucción principal para el agente

Antes de modificar el código:

1. Inspeccionar la solución y revisar la implementación existente.
2. Revisar `POST /api/auth/login` y `POST /api/platform/auth/login`.
3. Revisar `OrganizacionAuthenticationService`, `AuthController`, `IUsuarioRepository`, `ITokenGenerator`, `JwtTokenGenerator` e `IUsuarioContext`, si existen con esos nombres.
4. Revisar la configuración JWT y las pruebas existentes.
5. Identificar qué requisitos ya están implementados, cuáles faltan y cuáles presentan errores.

No crear clases, servicios, endpoints o mecanismos de autenticación duplicados. Reutilizar la arquitectura existente y realizar únicamente los cambios necesarios.

## 3. Alcance

Incluye:

- Inicio de sesión mediante `username` y `password`.
- Búsqueda global del usuario por nombre de usuario.
- Validación de contraseña.
- Validación de estado activo del usuario y de su organización.
- Generación de JWT con el identificador de organización.
- Separación entre tokens de organización y tokens de plataforma.
- Acceso al contexto del usuario autenticado.
- Pruebas unitarias y de integración.
- Documentación de la autenticación.

No incluye:

- Registro público de usuarios.
- Recuperación o cambio de contraseña.
- Refresh tokens.
- Autorización por roles o permisos, salvo los ajustes imprescindibles para no comprometer la separación entre ámbitos.
- Cambios de esquema o nuevas migraciones, salvo que la inspección demuestre una necesidad real.

## 4. Endpoint de autenticación

### Endpoint

`POST /api/auth/login`

### Request

```json
{
  "username": "bv-caja1",
  "password": "contraseña-de-ejemplo"
}
```

El ejemplo es ilustrativo; no utilizar estas credenciales en producción.

El cliente no debe enviar `organizacion_id` ni RUC para determinar la organización. El backend debe obtener la organización a partir del usuario encontrado en la base de datos.

### Comportamiento esperado

1. Validar el formato del request.
2. Buscar el usuario mediante su `username` global.
3. Verificar la contraseña utilizando el mecanismo de hash existente, basado en ASP.NET Identity PasswordHasher.
4. Verificar que el usuario esté activo.
5. Verificar que la organización asociada esté activa.
6. Generar un JWT de organización.
7. Devolver el token y los datos mínimos necesarios para el cliente.

No devolver hashes, contraseñas ni información sensible.

Si las credenciales son incorrectas, el usuario no existe, el usuario está inactivo o la organización está inactiva, devolver una respuesta de autenticación fallida consistente, sin revelar innecesariamente cuál condición falló.

## 5. Contenido obligatorio del JWT

El token de organización debe incluir, como mínimo, los siguientes claims:

| Claim | Valor |
|---|---|
| `sub` | Identificador de `Usuario.Id` |
| `organizacion_id` | Identificador de `Usuario.OrganizacionId` |
| `scope` | `organizacion` |
| `iss` | Emisor configurado en el proyecto |
| `aud` | Audiencia configurada en el proyecto |
| `exp` | Fecha de expiración |

El identificador de organización debe obtenerse de la entidad `Usuario` persistida en la base de datos, nunca de un valor enviado por el cliente.

Ejemplo conceptual del payload:

```json
{
  "sub": "123",
  "organizacion_id": "45",
  "scope": "organizacion",
  "iss": "emisor-configurado",
  "aud": "audiencia-configurada",
  "exp": 1790000000
}
```

Los identificadores se muestran como ejemplo. Deben respetarse los tipos y convenciones utilizados por el generador JWT existente.

Mantener el algoritmo de firma, la clave, el emisor, la audiencia y la expiración definidos en la configuración actual. No crear una segunda configuración criptográfica innecesaria.

## 6. Separación de la autenticación de plataforma

La autenticación de plataforma existente debe continuar disponible mediante:

`POST /api/platform/auth/login`

Su token debe conservar:

- `sub`: identificador de `PlatformUser.Id`.
- `scope`: `platform`.
- Emisor, audiencia, expiración y firma configurados actualmente.

No cambiar el significado de `sub` para los usuarios de plataforma ni introducir un `organizacion_id` ficticio en sus tokens.

Ambos tipos de tokens pueden compartir el generador y la configuración criptográfica existente, siempre que el tipo de identidad y su ámbito queden claramente diferenciados.

## 7. Contexto del usuario autenticado

Revisar la implementación de `IUsuarioContext` y `HttpUsuarioContext`.

El contexto debe permitir obtener desde los claims ya validados:

- `UsuarioId`.
- `OrganizacionId`.
- `Scope`.

Los identificadores deben convertirse al tipo definido por el dominio y manejar correctamente los claims ausentes o inválidos.

El contexto solo debe considerarse confiable cuando la petición haya superado la validación del JWT por el middleware de autenticación.

No aceptar como sustituto un identificador de organización enviado en el body, query string o cabeceras personalizadas.

## 8. Autorización por ámbito

Inspeccionar cómo están protegidos los endpoints existentes.

Un endpoint destinado a usuarios de organización no debe aceptar un token de plataforma simplemente porque ambos tokens tengan una firma válida.

Implementar o reutilizar un mecanismo de autorización que compruebe `scope = organizacion` para los endpoints de organización y `scope = platform` para los endpoints exclusivos de plataforma, según corresponda.

No asumir que `[Authorize]` por sí solo separa los ámbitos: por defecto puede aceptar cualquier token válido para el esquema configurado.

Aplicar la protección sin romper los endpoints públicos de autenticación ni otros endpoints que legítimamente deban permanecer públicos.

## 9. Aislamiento de datos por organización

Revisar los servicios y repositorios de negocio afectados por la autenticación.

Cuando una operación trabaje con datos pertenecientes a una organización:

- Obtener el `OrganizacionId` del contexto autenticado.
- Limitar las consultas y modificaciones al ámbito de esa organización.
- No confiar en el `organizacion_id` enviado por el frontend.
- Rechazar el acceso a recursos de otra organización.
- Verificar también las relaciones entre entidades cuando corresponda.

Si un endpoint administrativo de plataforma necesita operar sobre distintas organizaciones, debe conservar su flujo explícito de autorización administrativa. No reutilizar automáticamente el contexto de usuario de organización.

Este spec no autoriza a modificar indiscriminadamente todos los endpoints de negocio. Primero identificar los puntos de entrada y repositorios afectados y documentar los cambios necesarios.

## 10. Persistencia y unicidad del username

La búsqueda de usuario debe ser global, no condicionada por `OrganizacionId`.

El proyecto utiliza la regla de unicidad global del username, sin distinguir mayúsculas y minúsculas, mediante el índice único correspondiente sobre `lower(username)`.

Revisar que la consulta de autenticación siga esa regla y que el flujo de creación y edición de usuarios no permita duplicados.

El correo electrónico puede mantener la regla de unicidad por organización ya existente.

No crear una migración adicional si la migración `GlobalUsernameUniqueness` ya está aplicada y el esquema coincide con el modelo.

## 11. Respuestas HTTP

Mantener el formato de respuesta estándar utilizado por el proyecto.

Como referencia:

- `200 OK`: autenticación exitosa.
- `400 Bad Request`: request inválido.
- `401 Unauthorized`: credenciales inválidas o autenticación fallida.
- `403 Forbidden`: usuario autenticado sin el ámbito necesario para acceder a un recurso, cuando corresponda.

No devolver detalles internos de excepciones ni datos sensibles.

## 12. Pruebas requeridas

### Autenticación

- Usuario y contraseña válidos.
- Usuario inexistente.
- Contraseña incorrecta.
- Usuario inactivo.
- Organización inactiva.
- Request inválido.
- Username con diferencias de mayúsculas y minúsculas.
- JWT con los claims `sub`, `organizacion_id` y `scope` correctos.

### Separación de ámbitos

- Un token de organización contiene `scope = organizacion`.
- Un token de plataforma conserva `scope = platform`.
- Un token de plataforma no puede utilizarse en endpoints exclusivos de organización.
- Un token de organización no puede utilizarse en endpoints exclusivos de plataforma.
- Los endpoints públicos de login siguen funcionando sin autenticación previa.

### Aislamiento de organizaciones

- Un usuario de una organización no puede consultar recursos exclusivos de otra organización.
- Modificar el `organizacion_id` enviado por el cliente no permite cambiar la organización efectiva.
- Un JWT sin el claim requerido no permite ejecutar operaciones que dependen del contexto de organización.
- Los endpoints administrativos mantienen su comportamiento autorizado.

### Regresión

- Ejecutar todas las pruebas existentes de Domain, Application e Integration.
- No eliminar ni debilitar pruebas para conseguir que la suite pase.
- Añadir pruebas de regresión para cualquier comportamiento corregido.

## 13. Migraciones y base de datos

La migración `GlobalUsernameUniqueness` y las migraciones de catálogo pendientes se han ejecutado desde PowerShell según el avance reportado.

Verificar el estado real antes de realizar cualquier operación de esquema.

No aplicar migraciones adicionales automáticamente. No modificar datos de producción ni eliminar usuarios para hacer pasar pruebas.

Si se identifica una incompatibilidad entre el modelo y la base de datos, documentarla antes de proponer una nueva migración.

## 14. Criterios de aceptación

La tarea se considera terminada cuando:

1. `POST /api/auth/login` autentica usuarios de organización con username y contraseña.
2. El JWT incluye el identificador correcto de usuario y `organizacion_id`.
3. El claim `scope` identifica inequívocamente el token como perteneciente a una organización.
4. La organización se obtiene de la relación persistida del usuario.
5. La autenticación de plataforma sigue funcionando sin cambios incompatibles.
6. Los endpoints protegidos distinguen correctamente ambos ámbitos.
7. Las operaciones de negocio revisadas respetan el aislamiento entre organizaciones.
8. Las pruebas nuevas y existentes pasan.
9. La solución compila sin errores ni advertencias nuevas.
10. La documentación refleja la implementación real.

## 15. Informe final solicitado al agente

Al finalizar, presentar:

- Diagnóstico de lo que ya existía y de lo que faltaba.
- Archivos creados o modificados.
- Ejemplo del request de login y de la respuesta real.
- Ejemplo de los claims del JWT emitido.
- Endpoints revisados para separación de ámbitos y aislamiento de organizaciones.
- Pruebas ejecutadas y resultados.
- Confirmación de si se generó alguna migración y por qué.
- Limitaciones pendientes, si las hubiera.

No declarar completado el aislamiento de organizaciones si únicamente se añadió el claim `organizacion_id` al token.
