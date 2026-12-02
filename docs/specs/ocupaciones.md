# Especificación: Ocupaciones

## 1. Objetivo

Permitir administrar el catálogo de ocupaciones utilizadas para clasificar a los clientes de la óptica.

La ocupación es un catálogo auxiliar utilizado por la entidad Cliente.

---

## 2. Alcance

El módulo permitirá:

* Consultar ocupaciones.
* Registrar una ocupación.
* Modificar una ocupación.
* Activar o desactivar una ocupación.
* Consultar únicamente ocupaciones activas cuando se utilice el catálogo para registrar o editar clientes.

No se permitirá eliminar físicamente una ocupación que tenga clientes asociados.

---

## 3. Datos

La entidad Ocupación tendrá inicialmente:

| Campo    | Tipo conceptual | Requerido | Descripción                                      |
| -------- | --------------- | --------: | ------------------------------------------------ |
| `id`     | Identificador   |        Sí | Identificador único                              |
| `nombre` | Texto           |        Sí | Nombre de la ocupación                           |
| `activo` | Booleano        |        Sí | Indica si puede utilizarse para nuevos registros |

---

## 4. Reglas de negocio

### 4.1. Nombre obligatorio

Una ocupación debe tener un nombre.

No se permiten nombres vacíos o compuestos únicamente por espacios.

### 4.2. Nombre único

No deben existir dos ocupaciones con el mismo nombre.

La unicidad es global: la comparación se realiza independientemente de si la
ocupación está activa o inactiva. No se permite reutilizar el nombre de una
ocupación inactiva.

La comparación debe realizarse ignorando diferencias de mayúsculas/minúsculas.

Por ejemplo:

```text
ABOGADO
abogado
Abogado
```

deben considerarse la misma ocupación.

### 4.3. Estado

Una ocupación puede estar:

* Activa.
* Inactiva.

Las ocupaciones inactivas no deben aparecer como opción al registrar una nueva relación con un cliente.

### 4.4. Conservación histórica

Una ocupación asociada a uno o más clientes no debe eliminarse físicamente.

Si deja de utilizarse, debe marcarse como inactiva.

### 4.5. Reactivación

Una ocupación inactiva puede volver a activarse.

Al activarla nuevamente debe respetarse la regla de unicidad global del nombre
(§4.2); no puede existir otra ocupación con el mismo nombre.

---

## 5. Casos de uso

### CU-01: Listar ocupaciones

Permitir consultar las ocupaciones registradas.

El sistema debe permitir filtrar:

* Todas.
* Solo activas.
* Solo inactivas.

### CU-02: Registrar ocupación

El usuario proporciona el nombre de la ocupación.

El sistema debe:

1. Validar que el nombre no esté vacío.
2. Normalizar el valor según las reglas establecidas.
3. Verificar que no exista otra ocupación con el mismo nombre, activa o inactiva.
4. Registrar la ocupación como activa.

### CU-03: Editar ocupación

Permitir modificar el nombre de una ocupación.

Debe mantenerse la regla de unicidad.

### CU-04: Desactivar ocupación

Permitir marcar una ocupación como inactiva.

La operación no debe eliminar físicamente el registro.

### CU-05: Reactivar ocupación

Permitir volver a activar una ocupación previamente desactivada, siempre que no exista otra ocupación con el mismo nombre.

---

## 6. Criterios de aceptación

### Registro

* [ ] Se puede registrar una ocupación con nombre válido.
* [ ] No se puede registrar una ocupación sin nombre.
* [ ] No se puede registrar una ocupación con un nombre ya existente, esté activa o inactiva.
* [ ] La nueva ocupación se registra como activa.

### Edición

* [ ] Se puede modificar el nombre.
* [ ] No se puede modificar a un nombre utilizado por otra ocupación, esté activa o inactiva.

### Estado

* [ ] Se puede desactivar una ocupación.
* [ ] Una ocupación desactivada no aparece entre las opciones activas.
* [ ] Se puede reactivar una ocupación.
* [ ] No se puede reactivar si ya existe otra ocupación con el mismo nombre.

### Integridad

* [ ] Una ocupación asociada a clientes no se elimina físicamente.

---

## 7. Relación con Cliente

Un cliente puede tener una ocupación.

```text
Ocupación 1 ──────── N Cliente
```

La ocupación será opcional para el cliente mientras el dominio no establezca que sea un dato obligatorio.

---

## 8. Fuera de alcance

Por ahora no se contempla:

* Jerarquía de ocupaciones.
* Categorías de ocupaciones.
* Historial de cambios de ocupación.
* Clasificación CIIU.
* Integración con catálogos externos.

Estas funcionalidades solamente deberán incorporarse mediante una nueva especificación si aparece una necesidad real del negocio.

---

## 9. Pruebas requeridas

Como mínimo se deben cubrir:

* Crear ocupación válida.
* Rechazar nombre vacío.
* Rechazar duplicado, esté activa o inactiva la ocupación existente.
* Editar ocupación.
* Desactivar ocupación.
* Reactivar ocupación.
* Rechazar reactivación si ya existe otra ocupación con el mismo nombre.
* Verificar que una ocupación asociada a clientes no sea eliminada físicamente.
