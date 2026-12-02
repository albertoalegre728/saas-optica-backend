# SPEC — Platform Authentication

## 1. Objetivo

Definir el mecanismo de autenticación para los usuarios de plataforma
(`PlatformUser`) que acceden al backoffice administrativo de Optica Platform.

La autenticación permitirá que un `PlatformUser` valide sus credenciales y
obtenga un access token JWT que será utilizado para acceder posteriormente
a endpoints protegidos del ámbito de plataforma.

Este mecanismo corresponde exclusivamente al contexto `PLATFORM`.

Los usuarios pertenecientes a una `Organizacion` tendrán posteriormente su
propio mecanismo de autenticación, definido en otro SPEC.

---

## 2. Alcance

Este SPEC define:

- Endpoint de inicio de sesión de plataforma.
- Validación de credenciales.
- Verificación del estado del `PlatformUser`.
- Generación de access tokens JWT.
- Claims mínimos del token.
- Configuración del JWT.
- Validación de tokens mediante ASP.NET Core JWT Bearer.
- Protección de endpoints del ámbito de plataforma.
- Endpoint para consultar la identidad autenticada.
- Respuestas de autenticación exitosa y fallida.
- Configuración segura de la clave de firma.

Este SPEC NO define:

- Usuarios de organizaciones.
- Organizaciones/tenants.
- Roles.
- Permisos.
- Autorización granular.
- MFA/2FA.
- OAuth/OpenID Connect.
- SSO.
- Recuperación de contraseña.
- Cambio de contraseña.
- Refresh tokens.
- Revocación individual de tokens.
- Gestión de sesiones persistentes.
- Auditoría avanzada.

---

## 3. Contexto de autenticación

Existen dos ámbitos de autenticación en la plataforma:

### PLATFORM

Corresponde a los usuarios que administran Optica Platform como proveedor
del servicio.

Entidad utilizada:

`PlatformUser`

### TENANT

Corresponderá posteriormente a los usuarios de una `Organizacion`.

Este SPEC implementa únicamente:

`PLATFORM`

Un token emitido para el ámbito `PLATFORM` no debe utilizarse como mecanismo
de autenticación de usuarios de una organización.

---

## 4. Inicio de sesión

### Endpoint

```http
POST /api/platform/auth/login
Request
{
  "username": "admin",
  "password": "password"
}

El campo username representa el identificador utilizado para localizar
al PlatformUser.

La contraseña se recibe únicamente para validación y nunca debe persistirse
directamente.

5. Validación de credenciales

El proceso de autenticación debe seguir este orden conceptual:

Request
   ↓
Validar datos de entrada
   ↓
Buscar PlatformUser
   ↓
¿Existe?
   │
   ├── No → autenticación fallida
   │
   └── Sí
         ↓
      ¿Activo?
         │
         ├── No → autenticación fallida
         │
         └── Sí
               ↓
       Verificar password
               │
          ┌────┴────┐
          │         │
        falla     válida
          │         │
         401        ▼
               Generar JWT

El sistema no debe revelar si el usuario existe pero está inactivo o si
las credenciales son incorrectas.

Las credenciales inválidas deben producir una respuesta genérica de
autenticación fallida.

6. Usuario inactivo

Un PlatformUser con:

activo = false

no puede autenticarse.

La respuesta debe ser equivalente a una autenticación fallida y no debe
revelar información innecesaria sobre el estado de la cuenta.

7. Password hashing

La verificación de la contraseña debe utilizar la abstracción existente:

IPasswordHasher

El mecanismo concreto de hashing se encuentra en Infrastructure.

El proceso de autenticación no debe conocer ni implementar directamente
el algoritmo criptográfico.

No se debe comparar la contraseña con password_hash mediante comparación
de strings.

8. JWT

Cuando las credenciales sean válidas, el sistema debe generar un access
token JWT.

El token representa una autenticación exitosa dentro del contexto:

PLATFORM
Claims mínimos

El JWT debe contener como mínimo:

sub: identificador del PlatformUser.
scope: valor platform.

El identificador del usuario debe representar el PlatformUser autenticado.

Ejemplo conceptual:

{
  "sub": "1",
  "scope": "platform"
}

No se deben incluir datos innecesarios del usuario dentro del token.

No se deben incluir:

password.
password_hash.
información sensible.
listas grandes de permisos.
listas de organizaciones.
listas de tiendas.

Los roles y permisos, si se implementan posteriormente, serán definidos
por otro SPEC.

9. Configuración JWT

La configuración del JWT debe provenir de la configuración de la aplicación
y no debe estar hardcodeada en el código fuente.

Configuración mínima:

Jwt
├── Issuer
├── Audience
├── SecretKey
└── ExpirationMinutes
SecretKey

La clave utilizada para firmar los tokens:

no debe estar en el código fuente.
no debe estar en appsettings.json con un valor real.
debe poder proporcionarse mediante User Secrets durante desarrollo.
debe poder proporcionarse mediante variables de entorno/secrets en
ambientes desplegados.

La clave debe tener suficiente longitud y entropía para el algoritmo
de firma seleccionado.

10. Firma del token

El sistema utilizará un algoritmo de firma simétrica soportado por
ASP.NET Core JWT Bearer.

La implementación concreta debe quedar centralizada en el servicio
responsable de generar tokens.

No se debe duplicar la lógica de generación JWT en controllers o servicios
de negocio.

11. Expiración

El access token debe tener una expiración limitada.

Para la primera versión:

ExpirationMinutes = 60

La duración debe ser configurable.

El sistema no debe emitir tokens sin expiración.

Un token expirado debe ser rechazado por el middleware de autenticación.

12. Validación del JWT

ASP.NET Core debe validar automáticamente:

firma.
issuer.
audience.
expiración.
lifetime.

La validación debe ejecutarse mediante el middleware estándar de
autenticación JWT Bearer.

Los controllers no deben implementar manualmente la validación de tokens.

13. Autenticación de endpoints

Los endpoints que pertenezcan al ámbito de plataforma deberán poder
protegerse mediante:

[Authorize]

o mediante la política de autenticación definida para plataforma.

La implementación debe dejar preparado el sistema para distinguir:

PLATFORM

de futuros contextos de autenticación.

En esta iteración no se implementará todavía autorización basada en roles
o permisos.

14. Endpoint de identidad autenticada

Para poder verificar el flujo completo de autenticación se implementará:

GET /api/platform/auth/me

Este endpoint requiere un JWT válido.

Debe obtener el identificador del usuario desde el contexto autenticado,
no desde parámetros enviados por el cliente.

Respuesta
{
  "id": 1,
  "username": "admin",
  "email": "admin@optica-platform.com",
  "nombre": "Administrador",
  "activo": true
}

No debe devolver:

password
password_hash

Este endpoint sirve además como prueba funcional del flujo:

login
  ↓
JWT
  ↓
Authorization: Bearer <token>
  ↓
middleware
  ↓
/api/platform/auth/me
15. Respuestas HTTP
Login exitoso
200 OK

Ejemplo:

{
  "accessToken": "eyJhbGciOi...",
  "expiresIn": 3600
}

expiresIn representa la duración del token en segundos.

No devolver el password_hash.

Credenciales inválidas
401 Unauthorized

La respuesta debe ser genérica.

Ejemplo:

{
  "message": "Credenciales inválidas."
}

No indicar:

Usuario inexistente.
Usuario inactivo.
Contraseña incorrecta.

por separado.

Token ausente o inválido

Un endpoint protegido sin un token válido debe responder:

401 Unauthorized
16. Logout

No se implementará logout server-side en esta iteración.

Los access tokens son stateless y permanecerán válidos hasta su expiración,
salvo que posteriormente se implemente un mecanismo explícito de revocación.

El cliente deberá eliminar localmente el access token cuando el usuario
cierre sesión.

17. Refresh tokens

No se implementarán refresh tokens en esta iteración.

Cuando el access token expire, el cliente deberá volver a autenticarse.

La incorporación de refresh tokens deberá realizarse mediante un SPEC
posterior si se determina que son necesarios.

18. Seguridad

El sistema debe cumplir las siguientes reglas:

Nunca registrar passwords en logs.
Nunca registrar JWT completos en logs.
Nunca devolver password_hash.
Nunca incluir passwords dentro de claims.
Nunca hardcodear Jwt:SecretKey.
No aceptar el identificador del usuario autenticado desde el body para
/api/platform/auth/me.
La identidad debe obtenerse del token validado.
Los endpoints protegidos deben depender del middleware de autenticación.
Las credenciales inválidas deben producir respuestas genéricas.
19. Arquitectura

La implementación debe respetar Clean Architecture.

Domain

No debe contener:

JWT.
ASP.NET Core.
ClaimsPrincipal.
HttpContext.
configuración de JWT.
Application

Debe contener las abstracciones necesarias para:

autenticación de PlatformUser.
generación de tokens.

La lógica de aplicación no debe depender directamente de una implementación
concreta de JWT.

Infrastructure

Debe contener:

implementación de generación JWT.
configuración JWT Bearer.
integración con ASP.NET Core.
acceso al repositorio de PlatformUser.
API

Debe contener:

PlatformAuthController.
configuración del pipeline de autenticación/autorización.
endpoints HTTP.

Los controllers deben permanecer delgados.

20. Dependencias

No incorporar ASP.NET Core Identity completo.

Se reutilizarán únicamente los componentes necesarios para:

hashing de contraseñas.
autenticación JWT.

No crear:

IdentityUser.
IdentityDbContext.
tablas de Identity.
sistema de roles de ASP.NET Identity.

PlatformUser continúa siendo una entidad propia del dominio de Optica
Platform.

21. Fuera de alcance

No implementar en esta SPEC:

Roles.
Permisos.
Policies específicas por rol.
MFA.
SSO.
OAuth.
OpenID Connect.
Refresh tokens.
Revocación de tokens.
Recuperación de contraseña.
Cambio de contraseña.
Gestión de sesiones.
Usuarios de tenant.
Organización.
Tiendas.
Suscripciones.
22. Criterios de aceptación
Un PlatformUser válido puede iniciar sesión.
Un username inexistente produce 401 Unauthorized.
Una contraseña incorrecta produce 401 Unauthorized.
Un PlatformUser inactivo no puede iniciar sesión.
Las respuestas de autenticación fallida no revelan si el usuario existe.
Un login exitoso devuelve un access token JWT.
El JWT contiene el identificador del PlatformUser.
El JWT contiene el contexto platform.
El JWT tiene expiración.
La clave de firma no está hardcodeada.
La configuración JWT puede proporcionarse mediante configuración externa.
Un JWT válido permite acceder a /api/platform/auth/me.
Un JWT inválido produce 401 Unauthorized.
Un JWT expirado produce 401 Unauthorized.
/api/platform/auth/me obtiene la identidad desde el token.
/api/platform/auth/me no devuelve password ni password_hash.
Los endpoints protegidos utilizan el middleware JWT Bearer.
No se implementan roles ni permisos en esta iteración.
No se implementan refresh tokens en esta iteración.
No se implementa ASP.NET Core Identity completo.
Los tests unitarios cubren la lógica de autenticación.
Existen pruebas de integración suficientes para verificar el flujo:
login → JWT → endpoint protegido.
dotnet build finaliza sin errores ni advertencias.
Todos los tests existentes y nuevos pasan correctamente.
23. Flujo funcional completo

El flujo esperado al finalizar esta SPEC es:

PlatformUser
     │
     ▼
POST /api/platform/auth/login
     │
     ├── credenciales inválidas
     │       └── 401
     │
     └── credenciales válidas
             │
             ▼
         generar JWT
             │
             ▼
          200 OK
             │
             ▼
      accessToken
             │
             ▼
GET /api/platform/auth/me
Authorization: Bearer <token>
             │
             ▼
       JWT Bearer
       valida token
             │
             ▼
        PlatformUser
             │
             ▼
          200 OK