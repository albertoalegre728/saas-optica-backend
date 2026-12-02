# Tarea: implementar autenticación JWT para usuarios de organización

## 1. Contexto del proyecto

Proyecto Optica, backend .NET 10, Clean Architecture, EF Core y PostgreSQL.

Actualmente existe el endpoint:

`POST /api/platform/auth/login`

Este endpoint autentica a `PlatformUser`, una entidad global de plataforma que no tiene relación con una organización.

También existe la entidad `Usuario`, que pertenece a una organización mediante `OrganizacionId`.

Se ha implementado recientemente la unicidad global del username de `Usuario`:

- Índice único global `ux_usuario_username_global` sobre `lower(username)`.
- Validación global de username en repositorio y servicio.
- El email continúa siendo único por organización.
- Las pruebas de dominio, aplicación e integración están pasando.

La migración `20261017155624_GlobalUsernameUniqueness` está aplicada únicamente a `optica_test`. No debe aplicarse a `optica`.

## 2. Objetivo

Implementar un flujo de autenticación independiente para los usuarios de las ópticas.

El usuario debe poder iniciar sesión utilizando únicamente:

- `username`
- `password`

Como el username de `Usuario` ahora es único globalmente, el backend podrá localizar al usuario sin solicitar RUC ni `organizacion_id` durante el login.

Después de validar las credenciales, el JWT debe identificar al usuario y contener el identificador de su organización.

## 3. Inspección previa obligatoria

Antes de modificar código, revisa la implementación actual y el informe:

`docs/analisis/autenticacion-jwt-actual.md`

Inspecciona también:

- `PlatformAuthController`.
- `PlatformAuthenticationService`.
- `JwtTokenGenerator`.
- `ITokenGenerator` y `TokenAcceso`.
- Entidad `Usuario`.
- `IUsuarioRepository` y `UsuarioRepository`.
- `UsuarioService`.
- `IPasswordHasher` y su implementación.
- `UsuarioConfiguration`.
- Configuración de JWT y autenticación en ASP.NET Core.
- Registro de dependencias.
- Middleware de errores.
- Pruebas de autenticación existentes.
- Cambios recientes de unicidad global del username.

Confirma cómo se almacena y verifica actualmente la contraseña de `Usuario`. No asumas que el flujo de `PlatformUser` puede reutilizarse directamente sin comprobarlo.

Adapta la implementación a las clases, convenciones y contratos reales del proyecto.

## 4. Endpoint de login de organización

Implementa un nuevo endpoint:

`POST /api/auth/login`

No reemplaces ni cambies el contrato de:

`POST /api/platform/auth/login`

El nuevo endpoint debe recibir un DTO con:

- `username`
- `password`

Ejemplo de solicitud:

```json
{
  "username": "bv-caja1",
  "password": "contraseña-de-ejemplo"
}
```

El ejemplo es ilustrativo; no uses estas credenciales en las pruebas reales.

### Comportamiento

1. Validar que username y password tengan valores válidos.
2. Buscar `Usuario` globalmente por username, ignorando mayúsculas y minúsculas.
3. Recuperar los datos necesarios del usuario, incluyendo su ID, hash de contraseña, estado y `OrganizacionId`.
4. Rechazar usuarios inexistentes o inactivos.
5. Verificar la contraseña con el mecanismo seguro que utilice el proyecto.
6. Comprobar el estado de la organización si esto encaja con las reglas actuales del dominio; si no está implementado o no puede verificarse, documentarlo.
7. Generar el JWT de organización.
8. Devolver una respuesta consistente con los DTO y convenciones existentes.

Las credenciales inválidas deben producir una respuesta genérica HTTP 401, sin revelar si el username existe o si el usuario está inactivo.

No devolver nunca el hash de contraseña.

## 5. Repositorio y caso de uso

Revisa si el repositorio actual ya dispone de una consulta global adecuada.

Si no existe, incorpora el método necesario a `IUsuarioRepository` y su implementación en `UsuarioRepository`, siguiendo las convenciones existentes.

La consulta debe devolver los datos necesarios para autenticar al usuario y recuperar su organización.

No agregues consultas redundantes si el repositorio ya ofrece la funcionalidad.

Implementa el caso de uso de autenticación respetando Clean Architecture y las responsabilidades actuales de cada capa.

## 6. JWT de organización

El token de organización debe identificar al usuario y a su organización.

Como mínimo, debe contener:

- `sub`: ID de `Usuario`.
- `organizacion_id`: valor de `Usuario.OrganizacionId`.
- `scope`: un valor diferenciado para usuarios de organización, por ejemplo `organizacion`.

Los valores de los claims deben provenir del usuario encontrado y validado en el backend, nunca de valores enviados libremente por el cliente.

La estructura conceptual sería:

```json
{
  "sub": "123",
  "organizacion_id": "5",
  "scope": "organizacion"
}
```

Los identificadores son ilustrativos. El JWT real debe estar firmado y respetar la configuración de seguridad existente.

### Reutilización del generador

El generador actual recibe `PlatformUser`. Evalúa la alternativa más coherente con la arquitectura para admitir también usuarios de organización.

Puedes ampliar el contrato o generalizarlo para recibir los datos necesarios del token. Evita duplicar la implementación de firma, emisor, audiencia y expiración.

Requisitos:

- Mantener la compatibilidad del JWT de plataforma.
- Mantener el claim `sub` y `scope = "platform"` del token de plataforma.
- Emitir `scope = "organizacion"` para el nuevo flujo.
- Mantener la validación actual de firma, emisor, audiencia y expiración.
- No incluir contraseñas, hashes ni datos personales innecesarios en el token.

No modifiques el significado de los tokens de plataforma.

## 7. Contexto del usuario autenticado

Revisa si existe un servicio de contexto de usuario.

Si no existe, implementa un servicio apropiado para que los endpoints puedan obtener de forma centralizada:

- `UsuarioId`.
- `OrganizacionId`.
- El ámbito o tipo de autenticación, cuando sea necesario.

Puede utilizar `HttpContext.User` y los claims validados por JWT Bearer.

Registra el servicio mediante la inyección de dependencias existente.

No es necesario migrar ahora todos los controladores a este servicio. El objetivo de esta tarea es dejar disponible el contexto para los siguientes endpoints de negocio.

No confíes en un `organizacion_id` recibido en el body, query string o ruta como prueba de autorización.

## 8. Seguridad y compatibilidad

- No eliminar ni modificar el login de plataforma.
- No introducir roles ni permisos nuevos.
- No cambiar la relación entre `Usuario` y `Organizacion`.
- No modificar los endpoints CRUD de usuarios salvo que sea imprescindible para esta tarea.
- No permitir que el cliente seleccione arbitrariamente la organización del token.
- Mantener la separación entre tokens de plataforma y de organización mediante `scope`.
- No asumir que `[Authorize]` por sí solo comprueba el acceso a una organización.
- Documentar que los endpoints de negocio deberán aplicar el aislamiento organizacional cuando se integren con el nuevo contexto.
- Si existen tokens antiguos sin `organizacion_id`, no cambiar indiscriminadamente la validación global de JWT. Los endpoints que necesiten organización deberán comprobar ese requisito explícitamente.

## 9. Pruebas obligatorias

Añade o actualiza pruebas de aplicación e integración para comprobar:

1. Login correcto de un usuario de organización.
2. Login con contraseña incorrecta.
3. Login con username inexistente.
4. Rechazo de usuario inactivo.
5. Rechazo de organización inactiva, si se implementa esa validación.
6. Búsqueda global del username sin requerir `OrganizacionId`.
7. Emisión de `sub` con el ID correcto de `Usuario`.
8. Emisión de `organizacion_id` con el valor correcto de `Usuario.OrganizacionId`.
9. Emisión de `scope = "organizacion"`.
10. Firma, emisor, audiencia y expiración válidos.
11. Compatibilidad del login de plataforma y sus claims actuales.
12. Rechazo de tokens inválidos o expirados.
13. Recuperación de `UsuarioId` y `OrganizacionId` desde el contexto autenticado, si se implementa.
14. No exposición del hash ni de información sensible en la respuesta.

Ejecuta las pruebas existentes y nuevas, y la compilación completa.

## 10. Base de datos y migraciones

Esta tarea no debe requerir cambios de esquema si el modelo existente permite realizar el login.

Si descubres que una migración es imprescindible, explica por qué antes de realizar cambios estructurales.

En cualquier caso:

- No apliques migraciones a la base `optica`.
- Utiliza `optica_test` para pruebas de integración que necesiten PostgreSQL.
- No elimines ni modifiques datos de producción.
- No cambies la migración de unicidad global que ya fue creada.

## 11. Documentación

Actualiza `docs/analisis/autenticacion-jwt-actual.md` o crea un documento complementario que describa la nueva implementación.

Documenta:

- Endpoint de plataforma y endpoint de organización.
- Flujo de autenticación de cada uno.
- Claims de ambos tipos de token.
- Servicio de contexto.
- Decisiones de seguridad.
- Pruebas ejecutadas.
- Limitaciones pendientes, especialmente la aplicación del aislamiento organizacional en los endpoints de negocio.

## 12. Informe final

Al terminar, informa:

- Archivos creados y modificados.
- Endpoint implementado.
- Claims emitidos en cada tipo de token.
- Cómo se verifica la contraseña.
- Pruebas ejecutadas y resultados.
- Resultado de `dotnet build`.
- Confirmación de que no se aplicaron migraciones a `optica`.
- Cualquier problema o decisión que requiera aprobación.

Implementa el cambio siguiendo la arquitectura existente, sin hacer refactorizaciones no relacionadas con esta tarea.