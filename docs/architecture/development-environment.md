# Entorno de desarrollo — Sistema de Gestión de Tickets

> **Incremento F2-I6 — Entorno de desarrollo, pruebas y documentación técnica.**
> Entorno previsto, sin credenciales reales; su documentación no supone el inicio del incremento.
> **Ajustes de F2-I3:** PostgreSQL 18, EF Core, `dotnet-ef`, migración inicial, seed y pruebas de persistencia quedaron materializados. Docker Compose es la vía principal para PostgreSQL; una instalación local de PostgreSQL 17 no sustituye la versión aprobada.

## 1. Versiones

| Componente | Versión | Estado |
|---|---|---|
| .NET SDK | 10.0.403 (pin) | [A] Aprobado; parches por `latestPatch` |
| EF Core | 10.0.15 | [A] Implementado |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | [A] Implementado |
| dotnet-ef | 10.0.15 (manifest) | [A] Implementado |
| PostgreSQL | 18.x | [A] Aprobado (PD-011); Compose usa `postgres:18` |
| Testcontainers.PostgreSql | 4.17.0 | [A] Implementado |
| Node.js | 24 LTS o superior | [A] Aprobado (PD-008) |
| Gestor de paquetes | pnpm + pnpm-lock.yaml | [A] Aprobado (PD-009) |
| VS Code | Última estable | [A] Aprobado |
| OpenCode | Disponible | [A] Aprobado |

## 2. Reproducibilidad .NET

- `global.json` en `backend/` fijando el SDK: `{ "sdk": { "version": "10.0.403", "rollForward": "latestPatch", "allowPrerelease": false } }`.  
- `latestPatch` permite aplicar parches del SDK sin cambiar la versión aprobada; PD-021 considera los parches mantenimiento de rutina. Si el equipo tiene instalado, por ejemplo, `10.0.404`, ese parche se usa automáticamente.  
- Manifiesto local de herramientas: `backend/.config/dotnet-tools.json` con `dotnet-ef` 10.0.15 fijado.  
- Instalación de herramientas: `dotnet tool restore`.

## 3. .NET SDK y herramientas

Desde `backend/`:

```bash
dotnet --version
dotnet --list-sdks
dotnet tool restore
dotnet ef --version
```

Extensiones VS Code: C# Dev Kit, .NET, ESLint, Prettier, GitLens (opcional), REST Client (opcional).

Comandos:

```bash
dotnet restore GestionTickets.sln
dotnet build GestionTickets.sln
dotnet test GestionTickets.sln
dotnet run --project src/GestionTickets.Api --launch-profile https
```

Comandos de migración:

```bash
dotnet ef migrations add <Nombre> --project src/GestionTickets.Infrastructure --startup-project src/GestionTickets.Api
dotnet ef migrations script --project src/GestionTickets.Infrastructure --startup-project src/GestionTickets.Api
dotnet ef database update --project src/GestionTickets.Infrastructure --startup-project src/GestionTickets.Api
```

La factory de diseño de EF Core usa `GESTION_TICKETS_CONNECTION`; si no está definida, usa una cadena local sin credenciales. Para aplicar la migración, definirla con las credenciales de desarrollo (ver §4 y §8).

## 4. PostgreSQL

La vía principal es el `docker-compose.yml` de la raíz del repositorio. Levanta PostgreSQL 18 con un volumen persistente:

```bash
docker compose up -d postgres
docker compose ps
docker compose logs postgres
```

- Imagen: `postgres:18`.
- Base, usuario y contraseña de desarrollo por defecto: `gestion_tickets_dev`, `gestion_tickets`, `gestion_tickets`. Se pueden cambiar con variables de entorno `POSTGRES_DB`, `POSTGRES_USER` y `POSTGRES_PASSWORD`; los valores por defecto son sólo para desarrollo y no deben usarse en producción.
- Puerto publicado: `5432` por defecto. Si una instalación local ya ocupa ese puerto, usar `POSTGRES_PORT=5433` y ajustar la cadena de conexión.  
- Volumen: `gestion_tickets_pgdata`.
- Detener: `docker compose down`. Borrar datos: `docker compose down -v`.
- Conexión: `Host=localhost;Port=5432;Database=gestion_tickets_dev;Username=gestion_tickets;Password=gestion_tickets` (sin credenciales reales).

Alternativa local: instalar PostgreSQL 18 (PD-011). No se valida la migración contra PostgreSQL 17 ni se cambia la versión aprobada por una instalación local.

## 5. EF Core y migraciones

- Paquetes NuGet en `Infrastructure` y `Api`.  
- Migraciones versionadas en `Infrastructure/Persistence/Migrations/`; `InitialCreate` es la migración inicial de F2-I3, `AddSessionAndDataProtectionPersistence` la de F2-I4.1, `AddPasswordPolicyAndEmailDomainSettings` la de F2-I4.2 y `AddLoginAttempts` la de F2-I4.4.  
- Desarrollo: `dotnet ef database update` contra PostgreSQL 18.  
- Producción: pipeline controlado (decisión operativa).  
- No editar migraciones ya aplicadas; los ajustes posteriores se agregan con una migración nueva.  
- `dotnet ef migrations script` permite revisar el SQL sin conectarse a la base.

Ejemplo en PowerShell:

```powershell
$env:GESTION_TICKETS_CONNECTION = "Host=localhost;Port=5432;Database=gestion_tickets_dev;Username=gestion_tickets;Password=gestion_tickets"
dotnet ef database update --project src/GestionTickets.Infrastructure --startup-project src/GestionTickets.Api
```

## 6. Node.js y gestor de paquetes

- Instalar Node.js 24 LTS o superior (PD-008).
- El frontend declara la versión en `frontend/.nvmrc` (`24`) y en `engines` de `frontend/package.json` (`>=24.15.0`).
- Verificar: `node --version`, `pnpm --version`.  
- Usar pnpm con `pnpm-lock.yaml`; se activa vía `corepack enable` (PD-009); instalaciones reproducibles con `pnpm install --frozen-lockfile`. `package.json` declara `packageManager: pnpm@10.33.2`.

Comandos:

```bash
pnpm install --frozen-lockfile
pnpm dev
pnpm build
pnpm test
pnpm test:coverage
```

## 7. VS Code

Extensiones: C# Dev Kit, .NET, ESLint, Prettier, GitLens (opcional), REST Client (opcional).  
Configuración de workspace versionada sin secretos. Depuración backend mediante launch config.

## 8. Configuración local

- Backend: `appsettings.json` (no sensibles) + `appsettings.Development.json` + User Secrets. `Bootstrap:Superuser` (default `false`) es opt-in para una ejecución controlada e interactiva; el bootstrap no se ejecuta en arranques normales ni en CI. La credencial se entrega solo por consola interactiva, nunca mediante `ILogger` ni sinks persistentes.  
- Frontend: `.env.development` y `.env.example` (sin secretos, URL base de API) se incorporan con el cliente HTTP; en F2-I2 todavía no existen.
- Variables de entorno en producción.  
- No se versionan secretos.

`GestionTickets.Api` declara `UserSecretsId`; la cadena de conexión se configura fuera del repositorio:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=gestion_tickets_dev;Username=gestion_tickets;Password=gestion_tickets" --project src/GestionTickets.Api
```

La API valida que `ConnectionStrings:Default` exista al arrancar. No se conecta a PostgreSQL durante el arranque; la conexión se abre cuando se usa el `DbContext`.

CORS es obligatorio en **todos** los entornos (F2-I2):

```json
{
  "Cors": {
    "AllowedOrigins": ["https://localhost:5173"]
  }
}
```

- `Cors:AllowedOrigins` no tiene valor por defecto. La API valida la allowlist al arrancar y **no inicia** si falta, está vacía o contiene un origen inválido.
- Solo se aceptan orígenes absolutos HTTPS, sin comodines, ruta, query, fragmento ni barra final. Un comodín tampoco es compatible con `AllowCredentials`.
- `appsettings.Development.json` declara el origen local `https://localhost:5173`; `appsettings.json` queda vacío para no habilitar orígenes por defecto en otros entornos.
- En despliegues, la allowlist se configura por variables de entorno. Las colecciones usan claves indexadas:

```bash
Cors__AllowedOrigins__0=https://app.example.com
Cors__AllowedOrigins__1=https://admin.example.com
```

- La ausencia de estas variables en un entorno distinto de Development impide el arranque; es una falla deliberada y segura, no un fallback silencioso.

Frontend (F2-I2): el cliente HTTP y los archivos `.env.development`/`.env.example` quedan pendientes de un incremento posterior, todavía sin asignación en el plan actual. La URL base prevista es `https://localhost:5001` con prefijo `/api/v1`.

## 9. Ejecución local y topología segura

- PostgreSQL primero: `docker compose up -d postgres`.  
- HTTPS ya está configurado en backend (`https://localhost:5001`) y frontend (`https://localhost:5173` con Vite y `@vitejs/plugin-basic-ssl`; certificado autofirmado de desarrollo).
- CORS permite origen exacto `https://localhost:5173` con credenciales.  
- React usa `credentials: 'include'`.  
- La confianza formal de los certificados de desarrollo no está resuelta. El backend requiere `dotnet dev-certs https --trust` y el frontend requiere aceptar/confiar una vez el certificado autofirmado de `@vitejs/plugin-basic-ssl`. La resolución reproducible queda pendiente de F2-I6.
- Este estado no modifica PD-005 ni los requisitos de `docs/architecture/security-design.md` §11.1. El requisito de certificados confiados no debe declararse cumplido hasta que se valide.
- Cookie `Secure=true`, `SameSite=Lax`, host-only.  
- Esta topología evita debilitar seguridad de producción.

## 10. Pruebas

### 10.1 Backend

- Framework: xUnit.  
- `backend/tests/GestionTickets.Api.Tests/`: pruebas de arranque, configuración CORS y opciones de autenticación por cookie con `WebApplicationFactory<Program>`.  
- `backend/tests/GestionTickets.Infrastructure.Tests/`: pruebas de persistencia con Testcontainers PostgreSQL 18. Aplican las migraciones y validan seed, índices, restricciones, numeración de tickets, modelo, store de sesiones, revalidación de sesión, persistencia de claves Data Protection, configuración de política/dominios e idempotencia del bootstrap del SUPERUSER.
- `backend/tests/GestionTickets.Application.Tests/`: pruebas unitarias de política de contraseñas, validación de dominios, derivación de username, contraseña provisional y hash PBKDF2.
- Unitarias de dominio (invariantes, máquina de estados, elegibilidad) se agregan con los casos de uso.
- Aplicación con repositorios en memoria/mocks.
- Integración con autenticación en F2-I4.

Las pruebas de persistencia requieren Docker en ejecución. Si Docker no está disponible, el fixture falla con un mensaje que indica iniciar Docker Desktop; no se sustituyen por una base local de otra versión.

### 10.2 Frontend

- Framework: Vitest + React Testing Library + jsdom, coverage con provider V8 [A] (PD-010; materializado en F2-I2).
- Comandos desde `frontend/`: `pnpm test` y `pnpm test:coverage`.
- Prueba de humo del shell en `src/app/__tests__/App.test.tsx`; no hay pruebas de funcionalidad de negocio todavía.
- Componentes, hooks y features con mocks del cliente API se agregan con cada funcionalidad.

### 10.3 Base de datos de pruebas

- Contenedor PostgreSQL 18 por Testcontainers; base `gestion_tickets_test`.  
- Las migraciones se aplican antes de las pruebas.  
- Cada prueba usa datos únicos para no depender del orden de ejecución; no se comparte la base local de desarrollo.

## 11. Git

### 11.1 Ramas

`main`, `feature/<desc>`, `fix/<desc>`, `docs/<desc>`.

### 11.2 Commits

Conventional Commits propuesto: `feat`, `fix`, `docs`, `refactor`, `test`, `chore`, `build`, `ci`. Mensajes consistentes (actualmente español).

### 11.3 Pull requests

Descripción, referencia al incremento, verificación de ausencia de secretos, coherencia con especificación.

### 11.4 Ignorados

`bin/`, `obj/`, `node_modules/`, archivos de entorno con secretos, User Secrets, logs, archivos de IDE locales, `.env*` con valores sensibles y datos de volúmenes Docker. `.gitignore` debe cubrirlos al crear proyectos.

## 12. Uso de OpenCode

Revisar código generado, no incluir secretos en prompts/archivos, validar propuestas técnicas, no modificar especificación ni eliminar `/legacy` sin verificación.

## 13. Trazabilidad

Stack, zona horaria D-14/D-37, sin secretos en repositorio, PostgreSQL 18, seguridad según `security-and-sessions.md`.
