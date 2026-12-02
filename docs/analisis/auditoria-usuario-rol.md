# Auditoría de `UsuarioRol` frente a su SPEC

**Proyecto:** Optica
**Fecha:** 2026-10-18
**Entidad:** `UsuarioRol` / tabla `usuario_rol`
**Documentos relacionados:** `docs/specs/usuario-rol.md`, `docs/arquitectura/adr-usuario-rol-organizacion.md`

> **Conclusión anticipada:** `organizacion_id` no es un campo de conveniencia ni una desviación arbitraria. Es el discriminador técnico que permite dos FK compuestas para garantizar en PostgreSQL que `Usuario.organizacion_id = Rol.organizacion_id`. Se conserva y se documenta formalmente la diferencia con el modelo lógico.

---

## 1. Causa identificada de la presencia de `organizacion_id`

La columna se incorporó en la migración `20261003162500_AddUsuarioRol`, junto con:

- `UNIQUE (id, organizacion_id)` en `usuario` (`AK_usuario_id_organizacion_id`).
- `UNIQUE (id, organizacion_id)` en `rol` (`AK_rol_id_organizacion_id`).
- Dos FK compuestas desde `usuario_rol`:
  - `(usuario_id, organizacion_id) → usuario(id, organizacion_id)`
  - `(rol_id, organizacion_id) → rol(id, organizacion_id)`

No es una decisión de consulta ni un atributo de negocio: es el **discriminador compartido** que hace que ambas FK apunten a filas de la misma organización. Sin esa columna, PostgreSQL no puede expresar la igualdad entre la organización del usuario y la del rol mediante claves foráneas simples.

El SPEC §11 delega explícitamente la solución concreta:

> "La implementación concreta de esta restricción deberá resolverse durante el diseño de persistencia, manteniendo la regla de negocio como requisito obligatorio."

Además, el SPEC de `trabajador-tienda` §17 establece la preferencia del proyecto por resolver la integridad multi-tenant con claves, "sin recurrir a triggers, siempre que sea posible". `trabajador_tienda` y `profesional_salud` ya usan el mismo patrón de `organizacion_id` + FK compuestas.

---

## 2. Evidencia encontrada

### Dominio y EF Core

- `src/Optica.Domain/Entities/UsuarioRol.cs`: expone `OrganizacionId`, `UsuarioId`, `RolId`, `FechaCreacion`.
- `src/Optica.Infrastructure/Persistence/Configurations/UsuarioRolConfiguration.cs`:
  - índice único `ux_usuario_rol_usuario_rol` sobre `(UsuarioId, RolId)`;
  - FK compuesta a `Usuario` por `(UsuarioId, OrganizacionId)`;
  - FK compuesta a `Rol` por `(RolId, OrganizacionId)`;
  - ambas con `OnDelete(DeleteBehavior.Restrict)`.

### Migración

`src/Optica.Infrastructure/Persistence/Migrations/20261003162500_AddUsuarioRol.cs`:

- crea `usuario_rol` con `organizacion_id`;
- agrega las claves alternativas en `usuario` y `rol`;
- crea las dos FK compuestas y el índice único `(usuario_id, rol_id)`.

### PostgreSQL (`optica_test`)

```text
FK_usuario_rol_rol_rol_id_organizacion_id
  FOREIGN KEY (rol_id, organizacion_id) REFERENCES rol(id, organizacion_id) ON DELETE RESTRICT

FK_usuario_rol_usuario_usuario_id_organizacion_id
  FOREIGN KEY (usuario_id, organizacion_id) REFERENCES usuario(id, organizacion_id) ON DELETE RESTRICT
```

### Aplicación

- `UsuarioRolService` carga usuario y rol **dentro de la organización** (`ObtenerPorIdAsync(organizacionId, ...)`) y valida estado activo, duplicados y pertenencia.
- `UsuarioRolRepository` filtra todas las consultas por `OrganizacionId`.
- `UsuarioRolDto` expone solo `Id`, `UsuarioId`, `RolId`, `FechaCreacion` (sin organización ni datos sensibles).

### Inmutabilidad de las organizaciones relacionadas

- `Usuario.OrganizacionId` y `Rol.OrganizacionId` tienen `private set` y no existe operación de dominio para cambiarlas.
- Por tanto, no hay riesgo de que una asignación quede desincronizada por un cambio posterior de organización.

---

## 3. Comparación con el SPEC

| Requisito del SPEC | Implementación actual | Cumple | Observaciones |
|---|---|---|---|
| Modelo lógico: `id`, `usuario_id`, `rol_id`, `fecha_creacion` | La entidad y la tabla añaden `organizacion_id` | **Parcial** | Desviación técnica justificada: discriminador de FK compuestas. Ver ADR. |
| Relación N:N Usuario–Rol mediante `UsuarioRol` | Sí | Sí | — |
| FK `usuario_id → usuario.id` | FK compuesta `(usuario_id, organizacion_id) → usuario(id, organizacion_id)` | Sí | Más estricta que la FK simple. |
| FK `rol_id → rol.id` | FK compuesta `(rol_id, organizacion_id) → rol(id, organizacion_id)` | Sí | Más estricta que la FK simple. |
| `UNIQUE (usuario_id, rol_id)` | `ux_usuario_rol_usuario_rol` | Sí | — |
| `Usuario.organizacion_id = Rol.organizacion_id` en aplicación | El servicio busca ambos dentro de la organización; si uno no pertenece, devuelve 404 | Sí | — |
| La misma igualdad en persistencia | Las dos FK comparten `usuario_rol.organizacion_id` | Sí | Garantía declarativa, sin triggers. |
| Usuario existente antes de asignar | FK + comprobación en servicio | Sí | — |
| Rol existente antes de asignar | FK + comprobación en servicio | Sí | — |
| Solo usuarios activos | `UsuarioRolService.AsignarAsync` rechaza inactivos | Sí | — |
| Solo roles activos | `UsuarioRolService.AsignarAsync` rechaza inactivos | Sí | — |
| Asignación duplicada rechazada | Comprobación en servicio + índice único | Sí | PostgreSQL refuerza la concurrencia. |
| Sin campo `activo`; retirar elimina la fila | No existe `activo`; `RetirarAsync` elimina | Sí | — |
| Desactivar usuario no elimina asignaciones | No hay lógica de borrado al desactivar; FK `RESTRICT` | Sí | — |
| Desactivar rol no elimina asignaciones | Ídem | Sí | — |
| Asignaciones de usuario inactivo no efectivas | `ListarRolesDeUsuarioAsync` devuelve vacío si el usuario está inactivo | Sí | — |
| Asignaciones de rol inactivo no efectivas | Se filtran salvo `incluirInactivos=true` | Sí | — |
| Retirar rol solo elimina la relación | `RetirarAsync` elimina `UsuarioRol` | Sí | No toca usuario ni rol. |
| Múltiples roles por usuario y rol sin usuarios | Soportado por el modelo | Sí | — |
| `fecha_creacion` UTC e inmutable | `DateTimeOffset.UtcNow`; `private set`; sin actualización | Sí | — |
| Aislamiento por organización en todas las operaciones | Repositorio y servicio filtran por `organizacionId`; el controlador es administrativo de plataforma | Sí | El controlador usa el `organizacionId` de la ruta y el servicio valida que usuario y rol pertenezcan a ella. |
| `organizacion_id` no provisto libremente por el cliente | La ruta administrativa lo indica; el servicio no confía en él para saltarse la pertenencia | **Parcial** | En el flujo administrativo de plataforma la organización viene de la ruta. Para un flujo de usuario de organización debería derivarse de `IUsuarioContext`. Ver §9. |
| No exponer `password_hash` | `UsuarioRolDto` solo contiene IDs y fecha | Sí | Prueba explícita añadida. |

---

## 4. Decisión técnica y justificación

**Se conserva `organizacion_id`.**

Motivos:

1. Es el mecanismo que permite la garantía de integridad en PostgreSQL sin triggers.
2. Es consistente con `trabajador_tienda` y `profesional_salud`, que usan el mismo patrón.
3. No genera redundancia peligrosa: las dos FK obligan a que `usuario_rol.organizacion_id` coincida simultáneamente con la del usuario y la del rol. No puede quedar desincronizado.
4. Los identificadores de organización de usuario y rol son inmutables en el dominio.
5. El coste es una columna técnica y una propiedad de persistencia; no se expone en la API.

**Alternativa descartada:** eliminar la columna y usar un trigger `BEFORE INSERT OR UPDATE`. Aunque alinearía la tabla con los cuatro campos lógicos, introduce lógica procedural, no se modela en EF Core y contradice la preferencia del proyecto por claves declarativas.

La decisión completa está en `docs/arquitectura/adr-usuario-rol-organizacion.md`.

---

## 5. Archivos modificados

- `tests/Optica.IntegrationTests/UsuarioRolEndpointsTests.cs` — tres pruebas adicionales:
  - no exponer `password_hash`;
  - retirar una asignación desde otra organización devuelve 404;
  - intento de forzar la organización del rol en la fila es rechazado por PostgreSQL.
- `docs/analisis/auditoria-usuario-rol.md` — este informe.
- `docs/arquitectura/adr-usuario-rol-organizacion.md` — decisión formal.
- `docs/specs/usuario-rol.md` — nota de implementación que referencia el ADR.

**No se modificó código de producción** porque la auditoría concluyó que el campo es necesario y correcto.

---

## 6. Migración generada

**No se generó ninguna migración.** No hubo cambios de esquema. La estructura actual de `usuario_rol` ya implementa la solución de integridad elegida.

---

## 7. Mecanismo de integridad organizacional

Se mantienen las FK compuestas:

```text
(usuario_id, organizacion_id) -> usuario(id, organizacion_id)
(rol_id,     organizacion_id) -> rol(id, organizacion_id)
```

Con `ON DELETE RESTRICT` y las claves alternativas `usuario(id, organizacion_id)` y `rol(id, organizacion_id)`. Esto impide, incluso con inserciones directas en PostgreSQL, que una asignación relacione un usuario y un rol de organizaciones distintas.

---

## 8. Pruebas ejecutadas y resultados

### Específicas de UsuarioRol

`dotnet test --filter "FullyQualifiedName~UsuarioRolEndpointsTests"`:

- **16** correctas, 0 errores.

Cubren: asignación válida, duplicado, usuario/rol inactivo, rol de otra organización, listados, retiro, aislamiento en el retiro, no exposición de datos sensibles y las dos direcciones de la FK compuesta.

### Suite completa

- Domain: **353** correctas.
- Application: **437** correctas.
- Integration: **362** correctas.
- `dotnet build`: **0 advertencias, 0 errores**.

---

## 9. Confirmación sobre `optica`

- **No se modificó `optica`.**
- **No se aplicó ninguna migración** (no se generó ninguna).
- Las pruebas de integración usaron exclusivamente `optica_test`.

---

## 10. Cómo documentar formalmente la diferencia con el SPEC

Se creó el ADR `docs/arquitectura/adr-usuario-rol-organizacion.md` y se añadió una nota de implementación en `docs/specs/usuario-rol.md` §10–§11.

Recomendación para el equipo:

1. Tratar el ADR como la decisión de persistencia oficial de `UsuarioRol`.
2. Mantener el modelo lógico del SPEC con cuatro campos; el ADR explica la quinta columna física.
3. Si en el futuro se decide eliminar `organizacion_id`, el reemplazo debe ser un trigger (u otro mecanismo declarativo equivalente) y debe conservar las pruebas de integridad multi-tenant antes de retirar las FK compuestas.
4. Si `UsuarioRolesController` deja de ser administrativo de plataforma y pasa a ser usado por usuarios de organización, debe cambiar a la política `Organizacion` y derivar la organización de `IUsuarioContext`, no de la ruta. Esto es una decisión de autenticación separada y no forma parte de esta auditoría.
