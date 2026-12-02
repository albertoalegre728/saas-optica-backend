# ADR — `organizacion_id` en `usuario_rol`

- **Estado:** Aceptado
- **Fecha:** 2026-10-18
- **Ámbito:** Persistencia de `UsuarioRol`
- **Relacionado:** `docs/specs/usuario-rol.md`, `docs/analisis/auditoria-usuario-rol.md`

## Contexto

El SPEC de `UsuarioRol` define el modelo lógico con cuatro campos:

`usuario_rol(id, usuario_id, rol_id, fecha_creacion)`

y exige, además, que la persistencia garantice:

`Usuario.organizacion_id = Rol.organizacion_id`

sin confiar únicamente en la capa de aplicación (§11 del SPEC).

La tabla implementada contiene una quinta columna, `organizacion_id`, que no forma parte del modelo lógico. Es necesario decidir si se elimina (con un trigger u otro mecanismo) o se conserva como parte de la solución de integridad.

## Decisión

Se conserva `organizacion_id` como **discriminador técnico de persistencia**, no como atributo del modelo lógico de la asignación.

La integridad se garantiza con dos claves foráneas compuestas:

```text
(usuario_id, organizacion_id) -> usuario(id, organizacion_id)
(rol_id,     organizacion_id) -> rol(id, organizacion_id)
```

Ambas usan `ON DELETE RESTRICT`. La unicidad de la asignación se mantiene con:

```text
UNIQUE (usuario_id, rol_id)
```

Para que las FK compuestas sean válidas, `usuario` y `rol` tienen claves alternativas:

```text
UNIQUE (id, organizacion_id)   -- en usuario
UNIQUE (id, organizacion_id)   -- en rol
```

La columna no se expone en `UsuarioRolDto` y no se acepta desde el cliente.

## Justificación

1. **Integridad declarativa en PostgreSQL.** Las dos FK comparten el mismo `organizacion_id`; por tanto, la organización del usuario, la del rol y la de la asignación son necesariamente la misma. No depende de validaciones de aplicación.
2. **Sin triggers.** El SPEC de `trabajador-tienda` establece la preferencia del proyecto por resolver la integridad multi-tenant con claves, "sin recurrir a triggers, siempre que sea posible dentro del modelo relacional". `trabajador_tienda` y `profesional_salud` ya usan el mismo patrón.
3. **Atomicidad y concurrencia.** Un trigger requeriría lógica procedural y pruebas adicionales; las FK son atómicas y las garantiza el motor.
4. **Rendimiento.** Los índices de las FK permiten filtrar por organización sin consultas adicionales.
5. **Sin riesgo de deriva.** `Usuario.OrganizacionId` y `Rol.OrganizacionId` son inmutables en el dominio. Si se intentara modificarlos, las FK impedirían dejar asignaciones inconsistentes.

## Alternativas consideradas

### A. Eliminar `organizacion_id` y usar un trigger

`BEFORE INSERT OR UPDATE` sobre `usuario_rol` que consulte `usuario.organizacion_id` y `rol.organizacion_id` y rechace si difieren.

- **Ventaja:** la tabla coincide exactamente con los cuatro campos del SPEC.
- **Desventajas:** lógica procedural fuera del modelo EF; más difícil de mantener y probar; el proyecto ya adoptó FK compuestas para casos equivalentes.

### B. FK simples y validación solo en aplicación

- **Desventaja:** no cumple el requisito de integridad en persistencia; una inserción directa podría crear asignaciones entre organizaciones.

### C. FK compuestas con `organizacion_id` (elegida)

- **Ventaja:** integridad declarativa, sin triggers, consistente con el resto del proyecto.
- **Costo:** una columna técnica adicional y su propiedad en la entidad de dominio.

## Consecuencias

- La entidad `UsuarioRol` expone `OrganizacionId` por necesidades de persistencia. Los DTOs no lo exponen.
- La tabla física tiene cinco columnas; el modelo lógico del SPEC sigue teniendo cuatro.
- El servicio obtiene la organización del contexto autorizado (ruta administrativa validada) y verifica que usuario y rol pertenezcan a ella antes de crear la asignación.
- Cualquier operación directa en PostgreSQL queda protegida por las FK compuestas.

## Referencias

- `docs/specs/usuario-rol.md` §10–§11.
- `docs/specs/trabajador-tienda.md` §17 (preferencia por claves sin triggers).
- `src/Optica.Infrastructure/Persistence/Configurations/UsuarioRolConfiguration.cs`.
- `src/Optica.Infrastructure/Persistence/Migrations/20261003162500_AddUsuarioRol.cs`.
