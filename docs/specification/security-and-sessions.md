# Seguridad, sesiones y autorización

> **Fase 1 — Seguridad, sesiones y autorización.** Incorpora D-07, D-14, D-15, D-16, D-22, D-23, D-27, D-28, D-33, D-36, D-37, D-38 y D-39.
> No se define implementación concreta de ASP.NET Core; se describen requisitos funcionales y de seguridad.
> Las decisiones de Fase 2 PD-001, PD-003, PD-012 y PD-015 precisan los requisitos de sesión, CSRF y rate limiting; se reflejan en las secciones correspondientes.

## 1. Decisiones aplicables

| Decisión | Efecto |
|---|---|
| D-07 | Cookie `HttpOnly` + sesión de servidor; 60 minutos deslizantes; invalidación por baja, cambio de rol/área o blanqueo; nuevo blanqueo al reactivar. |
| D-14 | Zona horaria `America/Argentina/Buenos_Aires` por defecto, configurable por el Administrador. |
| D-15 | Legajo inmutable. |
| D-16 | Correo obligatorio e interno. |
| D-22 | Auditoría sólo de cambios de negocio; retención total en principio. |
| D-23 | Política de contraseñas configurable, bloqueo temporal y rate limiting; MFA fuera de alcance. |
| D-27 | ETag/`If-Match`, `409` e `Idempotency-Key` opcional. |
| D-33 | Sólo el `SUPERUSER` gestiona usuarios; autogestión limitada; inactivos excluidos de listados operativos. |
| D-36 | Protección del último `SUPERUSER` activo. |
| D-37 | `/settings` sólo expone `timezone` en la primera versión. |
| D-38 | Login por usuario o correo; registro de `last_login_at`. |
| D-39 | Auditoría de negocio separada de logs de seguridad. |

## 2. Autenticación

### 2.1 Mecanismo aprobado

- Cookie de sesión `HttpOnly`, `Secure` y `SameSite=Lax`.
- Sesión de servidor; el cliente no guarda tokens en `localStorage`.
- Expiración deslizante de 60 minutos (D-07).
- No hay expiración absoluta aprobada; no se implementa sin decisión.
- No hay refresh token aprobado; no se implementa sin decisión.

### 2.2 Identificador de login

El login acepta **usuario o correo** (D-38). Preferentemente, el `username` coincide con la parte local del correo. El contrato acepta un `identifier` y resuelve ambos casos; no se distingue en el mensaje de error si el identificador existe.

### 2.3 Flujo

1. El cliente obtiene un token pre-sesión mediante `GET /auth/csrf` y lo envía en `X-CSRF-TOKEN`.
2. El usuario envía identificador y contraseña.
3. El backend busca al usuario por `username` o `email`, verifica el hash y el estado `ACTIVE`.
4. Verifica que tenga al menos una membresía activa.
5. Crea una sesión nueva y emite cookie `HttpOnly`; no invalida las sesiones anteriores del mismo usuario.
6. Registra `last_login_at`.
7. Devuelve identidad, membresías, roles y permisos efectivos.
8. El cliente obtiene el token de sesión mediante `GET /auth/csrf`; el token pre-sesión deja de ser válido.
9. Cada request autenticado actualiza `last_activity_at` y `expires_at`.

### 2.4 Errores

- Credenciales inválidas y usuario inactivo comparten el mismo mensaje genérico.
- `401` para no autenticado o sesión expirada.
- `403` para autenticado sin permiso o para fallo de validación CSRF (`CSRF_VALIDATION_FAILED`).
- `429` para rate limiting.

## 3. Sesiones

### 3.1 Contenido de la sesión

| Dato | Uso |
|---|---|
| `user_id` | Identidad estable. |
| `session_id` | Identificador de sesión. |
| `issued_at` | Inicio. |
| `last_activity_at` | Se actualiza en cada request autenticado. |
| `expires_at` | 60 minutos desde la última actividad. |
| `membership_version` | Detección de cambios de rol/área. |
| `csrf_token` | Token CSRF de sesión derivado del `session_id`; no se almacena como columna. |

No se guarda el hash ni datos sensibles en la cookie.

### 3.2 Invalidación

La sesión se invalida cuando:

1. el usuario se da de baja;
2. cambia el rol de una membresía;
3. cambia el área de una membresía;
4. se blanquea la contraseña;
5. el usuario se reactiva (se exige nuevo blanqueo);
6. el usuario cierra sesión;
7. expira por inactividad.

Un login exitoso no invalida las sesiones anteriores del mismo usuario; pueden coexistir varias sesiones. El cambio de contraseña propia (PD-015) invalida las demás y conserva la actual.

### 3.3 Revalidación

En cada operación el backend revalida:

- que la sesión exista y no haya expirado;
- que el usuario esté `ACTIVE`;
- que la membresía siga activa;
- que el rol/área no haya cambiado;
- que el permiso y el alcance cubran la operación.

## 4. Contraseñas

### 4.1 Almacenamiento

- Hash con algoritmo seguro; nunca texto plano.
- El algoritmo y los parámetros se definen en Fase 2.
- No se registra la contraseña en logs.

### 4.2 Política

Configurable (D-23):

- longitud mínima;
- complejidad;
- historial, si se aprueba;
- vigencia, si se aprueba.

La política exacta se define en Fase 2; no se inventan valores.

### 4.3 Blanqueo administrativo

- El `SUPERUSER` ingresa nueva contraseña y confirmación.
- El backend valida coincidencia y política.
- Invalida sesiones del usuario.
- Audita el cambio.

### 4.4 Cambio propio

- D-33 aprueba que el usuario cambie su contraseña.
- Se valida la contraseña actual como control técnico de seguridad en Fase 2.
- Valida política y confirmación.
- Audita el cambio.
- Al cambiar la contraseña propia se invalidan todas las demás sesiones del usuario, manteniendo solo la actual (PD-015).

### 4.5 Reactivación

Al reactivar un usuario se exige nuevo blanqueo de contraseña (D-07). No se reutiliza la contraseña anterior.

## 4.6 Seed del `SUPERUSER` inicial

- El seed crea roles, permisos y un `SUPERUSER` inicial para el desarrollador. D-28 queda superado en este punto por PD-007.
- El seed genera una contraseña provisional criptográficamente aleatoria de 12 caracteres, almacena únicamente su hash y marca la cuenta como obligada a cambiarla.
- La contraseña provisional vence a las 72 horas y es de un solo uso. La credencial en texto plano se entrega una única vez por la salida de consola en un arranque interactivo/de bootstrap, sin persistirla en archivos, logs con retención, salida de CI ni mecanismos de logging habituales.
- La ejecución repetida del seed es idempotente: no regenera la contraseña, no invalida la credencial entregada ni reinicia su vencimiento.
- La cuenta solo puede operar normalmente tras cambiar la contraseña provisional.

### 4.7 Requisito técnico de activación inicial del `SUPERUSER`

En Fase 2 se deberá implementar un mecanismo seguro para establecer la primera contraseña del `SUPERUSER` inicial:

- contraseña provisional de un solo uso de 12 caracteres;
- vencimiento de 72 horas;
- entrega segura, fuera del código fuente y de credenciales predeterminadas;
- invalidación de la contraseña provisional tras su uso o vencimiento;
- registro del evento en `SecurityEvent`.

No se introducen contraseñas fijas ni credenciales de ejemplo utilizables.

## 5. Protección de cuentas

### 5.1 Bloqueo temporal

- Tras 3 intentos fallidos por identificador, bloqueo temporal de 15 minutos (PD-012).
- Sólo los intentos fallidos incrementan el contador; un login exitoso lo reinicia.
- El bloqueo no revela si el usuario existe.

### 5.2 Rate limiting

- Límite por IP y por identificador: 5 intentos fallidos por IP en 15 minutos; 3 por identificador (PD-012).
- Sólo los intentos fallidos incrementan los contadores; un login exitoso reinicia ambos.
- Respuesta `429` con `Retry-After`; los incrementos son atómicos y compartidos entre instancias (PostgreSQL).

### 5.3 MFA

Fuera de alcance inicial (D-23). No se implementa SSO ni autenticación federada.

## 6. Autorización

### 6.1 Principios

1. El backend es la autoridad; la UI sólo anticipa.
2. Se deniega por defecto.
3. Permiso ≠ alcance.
4. El alcance se calcula por membresías activas.
5. Un `SUPERUSER` activo tiene alcance global.
6. Un `AGENT` ve asignados y sin asignar de sus áreas.
7. `ADMINISTRATIVE` edita sólo tickets creados por él.
8. `AREA_MANAGER` opera sobre su área.
9. No se puede dejar el sistema sin `SUPERUSER` activo (D-36).

### 6.2 Evaluación

Para cada operación:

1. autenticar;
2. verificar sesión;
3. verificar permiso;
4. verificar alcance sobre el recurso;
5. verificar estado y versión;
6. ejecutar y auditar si corresponde.

### 6.3 Ocultamiento

Para no revelar existencia de recursos fuera de alcance, se prefiere `404` sobre `403` cuando el recurso existe pero el usuario no debe saberlo. La decisión exacta por endpoint se define en Fase 2.

## 7. Correo y datos de usuario

- El correo es obligatorio (D-16).
- Debe pertenecer a un dominio interno configurado.
- Es único.
- El legajo es único e inmutable (D-15).
- El nombre de usuario es único (Q-013).
- El login acepta usuario o correo (D-38).
- El usuario edita nombre, apellido, correo y contraseña; no rol, áreas, legajo ni `username` (D-33).
- Los usuarios inactivos conservan historial y tickets y se excluyen de listados operativos (D-33).

## 8. Fechas y zona horaria

- Almacenamiento en UTC.
- Zona de negocio: `America/Argentina/Buenos_Aires` por defecto.
- El Administrador puede cambiarla (D-14).
- Los filtros por día y los KPIs usan la zona configurada.
- El cambio se audita.
- `/settings` sólo expone `timezone` en la primera versión (D-37).

## 9. Auditoría y logs

### 9.1 Auditoría de negocio

Se auditan:

- altas, ediciones y bajas de usuarios;
- cambios de membresía/rol;
- altas/ediciones de direcciones y áreas;
- creación, edición, asignación, reasignación, toma, inicio, completion, cancelación, reapertura, eliminación y restauración de tickets;
- cambios de configuración.

No se auditan lecturas ni descargas (D-22).

### 9.2 Retención

Se retiene toda la auditoría de negocio en principio (D-22). La política de purga no está definida.

### 9.3 Logs de seguridad

Login, logout, intentos fallidos, bloqueos, rate limiting e invalidaciones de sesión se registran en `SecurityEvent`, separados de la auditoría de negocio. No se exponen por `/audit-events` (D-39).

## 10. Concurrencia e idempotencia

- `version`/ETag en usuarios, direcciones, áreas y tickets.
- `If-Match` en escrituras.
- `409` si la versión no coincide.
- `Idempotency-Key` opcional en altas (D-27).
- Las transiciones no son idempotentes.

## 11. Transporte y CSRF

- HTTPS obligatorio.
- Cookie `Secure`, `HttpOnly`, `SameSite=Lax`.
- CORS restringido al origen del frontend.
- `X-CSRF-TOKEN` obligatorio en todas las operaciones inseguras, incluso cuando `Origin` es válido. `Origin` se valida contra la allowlist cuando está presente; no se confía en `Host`.
- Si `Origin` no está presente, se rechaza salvo el login con token pre-sesión válido.
- El token se obtiene o rota mediante `GET /auth/csrf`: token pre-sesión para el login y token de sesión después. Tras un login exitoso, el cliente debe solicitar el token nuevo.
- Fallo de validación: `403` (`CSRF_VALIDATION_FAILED`).
- No se aceptan credenciales en query string.

## 12. Riesgos residuales

| Riesgo | Impacto | Tratamiento |
|---|---|---|
| Sin expiración absoluta | Medio: sesión prolongada con actividad. | Evaluar en Fase 2; no inventar. |
| Logs de seguridad sin política de retención | Medio: operación y auditoría. | Definir política operativa en Fase 2. |
| Correo interno sin lista de dominios | Medio: validación. | Definir dominios en Fase 2. |
| CSRF | Resuelto | PD-003/ADR-016: token obligatorio en operaciones inseguras y rotación vía `GET /auth/csrf`. |
| Política de contraseñas sin valores | Medio: seguridad. | Configurar en Fase 2. |
| Invalidación de otras sesiones al cambiar contraseña | Resuelto | PD-015: se invalidan las demás sesiones. |

## 13. Decisiones incorporadas

No quedan decisiones pendientes que afecten seguridad. D-33, D-36, D-37, D-38 y D-39 están incorporadas; los riesgos residuales están en [`open-decisions.md`](./open-decisions.md).

## 14. Trazabilidad

| Decisión | Dónde se refleja |
|---|---|
| D-07 | §2, §3, §4.5. |
| D-14 | §8. |
| D-15 | §7. |
| D-16 | §7. |
| D-22 | §9. |
| D-23 | §4, §5. |
| D-27 | §10. |
| D-33 | §4.4, §7, §9. |
| D-36 | §6.1. |
| D-37 | §8. |
| D-38 | §2.2, §2.3, §7. |
| D-39 | §9.3. |
| Q-001 | §3.2, §4.5. |
| Q-002 | §6. |
| Q-006 | §4.4. |
| Q-009 | §4.3. |
| Q-012 | §3.1. |
| Q-013 | §7. |
| Q-026 | §8. |
| PD-001 | §2.1, §3.1, §3.2. |
| PD-003 | §2.3, §11. |
| PD-012 | §5.1, §5.2. |
| PD-015 | §3.2, §4.4. |
