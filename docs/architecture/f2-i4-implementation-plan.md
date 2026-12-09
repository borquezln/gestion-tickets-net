# Plan de implementación — F2-I4: Autenticación, sesiones y contraseñas

> Plan de trabajo para F2-I4. No implementa código ni inicia incrementos.  
> Complementa `security-design.md`, `api-contracts.md`, `architecture-definitions.md` y `security-and-sessions.md`.  
> Las decisiones aprobadas (PD-001 a PD-021, ADR y D-xx) prevalecen sobre este plan.

## 1. Alcance

F2-I4 cubre autenticación, sesiones de servidor, contraseñas, CSRF, fuerza bruta y configuración asociada.  
No incluye autorización general, permisos ni alcance (F2-I5), ni entorno/CI/documentación transversal (F2-I6).

## 2. Decisiones que prevalecen

- Duración de sesión: 60 minutos deslizantes, sin expiración absoluta ni refresh tokens (D-07). PD-001 resuelve solo el almacenamiento.
- Almacenamiento de sesiones: PostgreSQL detrás de `ITicketStore` (PD-001, ADR-018).
- Hash: `PasswordHasher` PBKDF2-HMAC-SHA256 ~600.000 iteraciones (PD-002, ADR-P-002).
- CSRF: `SameSite=Lax`, `X-CSRF-TOKEN` obligatorio en toda operación insegura, validación adicional de `Origin` y rotación mediante `GET /auth/csrf` (PD-003, ADR-016).
- Data Protection: claves persistidas en PostgreSQL (PD-004).
- Bootstrap SUPERUSER: cuenta `superuser@organizacion` permanente, con contraseña provisional generada por el seed (PD-006, PD-007).
- Umbrales de bloqueo: 3 intentos fallidos por identificador, 5 por IP en 15 min, `429` con `Retry-After`; sólo los fallos incrementan y un login exitoso reinicia ambos contadores (PD-012).
- Política de contraseñas: defaults NIST, configurable por SUPERUSER, no retroactiva (PD-013).
- Dominios de correo: allowlist en `SystemSetting`, seed con `organizacion` (PD-014).
- Cambio de contraseña propia invalida las demás sesiones (PD-015).
- Sesiones concurrentes: un login exitoso crea una sesión nueva y no invalida las sesiones anteriores del mismo usuario; el cambio de contraseña propia (PD-015) es la excepción que revoca las demás (PD-001).
- `username` inmutable y derivado del correo (PD-016).

## 3. Rate limiting — estrategia definida

Los contadores de intentos fallidos se almacenarán en PostgreSQL, medio compartido entre instancias, mediante una tabla de contadores de autenticación por identificador e IP con ventana fija de 15 minutos. Sólo los intentos fallidos incrementan los contadores; un login exitoso reinicia ambos contadores, el del identificador y el de la IP. Los incrementos deben ser atómicos en PostgreSQL. Los umbrales permanecen fijos en código (PD-012). La respuesta `429` incluye `Retry-After` calculado a partir de la tabla. Cada bloqueo y rate limiting se registra en `SecurityEvent` en el mismo incremento en que ocurre.

## 4. Incrementos

### I4.1 — Persistencia de sesiones y claves Data Protection

- **Objetivo:** crear soporte de persistencia para sesiones y claves Data Protection.
- **Componentes:** entidad/configuración `UserSession`, `DbSet<UserSession>`, contexto Data Protection con `DataProtectionKeys`, configuración EF, migración.
- **Comportamiento:** `user_sessions` almacena `session_id`, `user_id`, `issued_at`, `last_activity_at`, `expires_at`, `membership_version`, `is_revoked` y ticket cifrado; las claves Data Protection sobreviven reinicios. El token CSRF es stateless y se vincula al `session_id` mediante HMAC con Data Protection (PD-003), sin columna dedicada.
- **Tests:** existencia de tablas en migración, CRUD básico del store, persistencia de claves.
- **Criterios de aceptación:** migración aplica sobre PostgreSQL 18; store puede crear, recuperar, actualizar y revocar sesiones.
- **Dependencias:** ninguna.

### I4.2 — Política de contraseñas, dominios de correo, derivación de username y configuración

- **Objetivo:** implementar política configurable, allowlist de dominios, derivación de `username` y configuración de `SystemSetting`.
- **Responsabilidades separadas:**
  - **Política de contraseñas:** defaults NIST, validación de longitud/composición/lista de comunes, no retroactiva, fallback a defaults si falta configuración.
  - **Dominios de correo permitidos:** validación de correo interno al crear/editar usuario; allowlist en `SystemSetting`.
  - **Derivación de username:** parte local del correo institucional; unicidad case-insensitive.
  - **Contraseñas provisionales:** generación de 12 caracteres, vencimiento 72 h, un solo uso.
  - **Configuración de `SystemSetting`:** claves y check constraints necesarios, versionado con `If-Match`, auditoría de cambios.
- **Tests:** unitarios de política, validación de dominio, derivación de username, generación y vencimiento de provisional; idempotencia del seed (ejecución repetida no regenera ni reinicia vencimiento); persistencia del hash de la credencial provisional.
- **Criterios de aceptación:** cada responsabilidad se verifica por separado; no se crean campos ni comportamientos no respaldados por decisiones aprobadas.
- **Dependencias:** I4.1 para cambios de esquema coordinados.

### I4.3 — Autenticación por cookie y revalidación de sesión

- **Objetivo:** configurar cookie authentication con `ITicketStore`, Data Protection, expiración deslizante y revalidación en cada request.
- **Comportamiento:** cookie `HttpOnly`, `Secure`, `SameSite=Lax`, host-only, 60 minutos deslizantes; `last_activity_at` y `expires_at` se actualizan en cada request autenticado; rechazo de sesión inexistente, expirada, revocada, usuario inactivo o `membership_version` desactualizada.
- **Tests:** arranque y sesiones válidas/inválidas.
- **Criterios de aceptación:** una sesión válida se renueva por actividad y actualiza `last_activity_at` en cada request autenticado; una sesión revocada o desactualizada devuelve `401`.
- **Dependencias:** I4.1.

### I4.4 — Endpoints de sesión, CSRF y fuerza bruta

- **Objetivo:** implementar login, logout, sesión actual, CSRF y protección contra fuerza bruta.
- **Criterios de aceptación verificables por separado:**
  - **Login:** por `identifier` (usuario o correo), mensaje genérico en fallo, emisión de cookie solo tras éxito, registro de `last_login_at`; cada login crea una sesión nueva y no invalida las sesiones anteriores del mismo usuario.
  - **Logout y revocación:** revoca la sesión y limpia la cookie; sesiones revocadas devuelven `401`.
  - **Sesión actual:** devuelve usuario, membresías, permisos y `expires_at`; `401` si no hay sesión válida.
  - **CSRF:** `GET /auth/csrf` emite token pre-sesión; `X-CSRF-TOKEN` es obligatorio en todas las operaciones inseguras, incluso con `Origin` válido; el login usa token pre-sesión y las operaciones autenticadas usan token de sesión; tras el login, el cliente obtiene el token nuevo mediante `GET /auth/csrf`.
  - **Rate limiting y fuerza bruta:** 3 intentos fallidos por identificador y 5 por IP en 15 min; sólo los fallos incrementan los contadores; un login exitoso reinicia ambos contadores; `429` con `Retry-After`.
  - **Eventos de seguridad:** `LOGIN_SUCCESS`, `LOGIN_FAILURE`, `LOGOUT`, `ACCOUNT_LOCKED`, `RATE_LIMITED`, `SESSION_INVALIDATED` se registran junto con la operación que los origina.
- **Tests:** integración de cada criterio por separado.
- **Dependencias:** I4.1, I4.2, I4.3.

### I4.5 — Contraseña provisional y restricción de sesión

- **Objetivo:** implementar activación/restauración con contraseña provisional de un solo uso.
- **Comportamiento:** login con provisional crea sesión restringida solo a cambio de contraseña; la provisional no sirve en el siguiente login; re-generar invalida la anterior; vencimiento de 72 h.
- **Tests:** generación y vencimiento; login provisional y restricción; cambio obligatorio de contraseña antes de operar.
- **Criterios de aceptación:** una sesión provisional no puede operar otros endpoints; tras vencimiento el login falla.
- **Dependencias:** I4.2, I4.4.

### I4.6 — Cambio propio de contraseña e invalidación de sesiones

- **Objetivo:** implementar `PUT /me/password`.
- **Comportamiento:** valida contraseña actual, política y confirmación; actualiza hash y `PasswordSetAt`; invalida las demás sesiones; mantiene la actual.
- **Auditoría y seguridad:** se registran en el mismo incremento el cambio de contraseña y el evento de seguridad correspondiente.
- **Tests:** cambio exitoso/fallido e invalidación de sesiones concurrentes.
- **Criterios de aceptación:** otras sesiones reciben `401`; la sesión actual permanece válida.
- **Dependencias:** I4.2, I4.4, I4.5.

### I4.7 — Blanqueo administrativo y configuración SUPERUSER

- **Objetivo:** implementar blanqueo de contraseña y endpoints de política/dominios.
- **Límite con F2-I5:** solo se implementan los controles mínimos necesarios para proteger estas operaciones dentro de F2-I4 (autenticación y verificación mínima de membresía SUPERUSER activa). El contrato declara `P-USER_RESET_PASSWORD` y `S-GLOBAL`; su aplicación completa mediante autorización general por permisos y alcance se implementa en F2-I5. No se crea un sistema de autorización paralelo ni temporal.
- **Comportamiento:** el sistema genera la provisional y la muestra una sola vez; invalida sesiones del usuario; registra auditoría y evento de seguridad. Política y dominios son editables por SUPERUSER con `If-Match`.
- **Contrato:** `PUT /users/{id}/password` no recibe contraseña elegida por el administrador; devuelve la provisional generada y su vencimiento.
- **Tests:** blanqueo, vencimiento, auditoría, configuración.
- **Criterios de aceptación:** no se acepta contraseña elegida por el administrador; la provisional queda hasheada; cambios quedan auditados.
- **Dependencias:** I4.2, I4.4, I4.5, I4.6.

### I4.8 — Mantenimiento, observabilidad y validación final

- **Objetivo:** limpieza de sesiones expiradas, consolidación de observabilidad y validación integral.
- **Comportamiento:** sesiones expiradas se eliminan periódicamente; no quedan operaciones anteriores pendientes de auditoría ni de eventos de seguridad.
- **Tests:** limpieza y cobertura de endpoints.
- **Criterios de aceptación:** no quedan sesiones expiradas indefinidamente; pruebas de F2-I4 pasan con PostgreSQL 18.
- **Dependencias:** I4.1 a I4.7.

## 5. Bootstrap del SUPERUSER (aplicación de la recomendación)

- El seed genera una contraseña provisional criptográficamente aleatoria de 12 caracteres.
- Almacena únicamente su hash y marca la cuenta como obligada a cambiarla.
- Vencimiento de 72 horas; un solo uso.
- La credencial en texto plano se entrega una única vez por la salida de consola en un arranque interactivo/de bootstrap, sin persistirla en archivos, logs con retención, salida de CI ni mecanismos de logging habituales.
- El seed es idempotente: su ejecución repetida no regenera la contraseña, no invalida la credencial entregada ni reinicia su vencimiento.
- Se mantiene el mecanismo de recuperación previsto para evitar bloqueo irrecuperable.
- **Validación:** pruebas explícitas de idempotencia del seed, persistencia del hash de la credencial provisional y cambio obligatorio de contraseña en el primer login.

## 6. Orden de ejecución

```text
I4.1 -> I4.2 -> I4.3 -> I4.4 -> I4.5 -> I4.6 -> I4.7 -> I4.8
```

## 7. Riesgos y cuestiones no resueltas

- La entrega de la contraseña provisional del seed requiere definir el formato exacto de la salida de consola y el procedimiento operativo de captura.
- Los campos de estado provisional del usuario deben definirse e implementarse en F2-I4; su diseño exacto debe mantenerse alineado con las decisiones aprobadas.
- Los endpoints administrativos de I4.7 dependerán de F2-I5 para autorización completa; hasta entonces solo tendrán controles mínimos.
- R-001, R-004 y R-005 permanecen fuera de alcance.