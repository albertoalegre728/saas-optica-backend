# AGENTS.md

## Proyecto

Sistema de gestión para ópticas.

## Stack

Consultar `stack.md`.

## Principios

1. Seguir las especificaciones existentes.
2. No implementar funcionalidades no especificadas.
3. Evitar sobreingeniería.
4. Mantener una arquitectura modular y mantenible.
5. Priorizar código simple y comprensible.
6. No introducir microservicios sin una necesidad real.
7. No agregar dependencias innecesarias.
8. Las reglas de negocio deben estar claramente identificadas.
9. Los cambios importantes deben documentarse.
10. Toda funcionalidad importante debe tener pruebas.

## SDD

Antes de implementar una funcionalidad:

1. Leer la spec correspondiente.
2. Revisar la arquitectura.
3. Analizar el código existente.
4. Elaborar un plan de implementación.
5. Implementar.
6. Ejecutar las pruebas.
7. Verificar los criterios de aceptación.

## TDD

Las reglas de negocio importantes deben tener pruebas automatizadas.

## Restricciones

No modificar arquitectura, reglas de negocio o tecnologías
principales sin justificar el cambio.