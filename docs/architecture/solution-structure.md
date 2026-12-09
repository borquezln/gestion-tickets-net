# Estructura de la solución — Sistema de Gestión de Tickets

> **Incremento F2-I3 — Persistencia PostgreSQL, entidades, migración y seed.**
> **Estado: implementado. Pendiente de revisión y cierre del incremento.**
> La solución backend compila, arranca y aplica la migración inicial sobre PostgreSQL 18; las pruebas de persistencia se ejecutan con Testcontainers.
> Fuera de este incremento: autenticación, sesiones, autorización, endpoints de negocio y seguridad de F2-I4/F2-I5.
> `/legacy` es una carpeta transitoria y excepcional en la raíz, no una cuarta carpeta principal permanente.

## 1. Principios

1. Tres directorios principales: `docs/`, `backend/`, `frontend/`.  
2. Proporcionalidad.  
3. Separación de responsabilidades.  
4. Dependencias dirigidas hacia el dominio.  
5. Transición controlada.

## 2. Árbol implementado

```text
gestion-tickets-net/
├── README.md
├── .gitignore
├── docker-compose.yml
├── docs/
├── backend/
│   ├── .config/dotnet-tools.json
│   ├── GestionTickets.sln
│   ├── global.json
│   ├── Directory.Build.props
│   ├── src/
│   │   ├── GestionTickets.Api/
│   │   │   ├── Configuration/
│   │   │   ├── Contracts/
│   │   │   ├── Endpoints/
│   │   │   ├── Filters/
│   │   │   ├── Mappings/
│   │   │   ├── Middleware/
│   │   │   ├── Properties/launchSettings.json
│   │   │   ├── Program.cs
│   │   │   └── appsettings*.json
│   │   ├── GestionTickets.Application/
│   │   ├── GestionTickets.Domain/
│   │   │   ├── Entities/
│   │   │   └── Enums/
│   │   └── GestionTickets.Infrastructure/
│   │       ├── DependencyInjection/
│   │       └── Persistence/
│   │           ├── Configurations/
│   │           ├── Migrations/
│   │           ├── GestionTicketsDbContext.cs
│   │           ├── GestionTicketsDbContextFactory.cs
│   │           └── SeedData.cs
│   └── tests/
│       ├── GestionTickets.Api.Tests/
│       └── GestionTickets.Infrastructure.Tests/
├── frontend/
│   ├── .nvmrc
│   ├── index.html
│   ├── package.json
│   ├── pnpm-lock.yaml
│   ├── tsconfig.json
│   ├── tsconfig.app.json
│   ├── tsconfig.node.json
│   ├── vite.config.ts
│   ├── public/
│   └── src/
│       ├── app/
│       ├── features/
│       ├── components/
│       ├── services/
│       ├── hooks/
│       ├── types/
│       ├── styles/
│       └── test/
└── legacy/     # transitoria
```

## 3. Responsabilidad de directorios principales

| Directorio | Responsabilidad |
|---|---|
| `docs/` | Documentación. |
| `backend/` | Solución ASP.NET Core. |
| `frontend/` | SPA React + TypeScript. |
| `legacy/` | Sistema PHP original, sólo referencia, transitoria. |

## 4. Backend

### 4.1 Proyectos

| Proyecto | Responsabilidad | Dependencias | Estado F2-I3 |
|---|---|---|---|
| `Domain` | Entidades, enums, invariantes, reglas puras. | Ninguna | Entidades y enums materializados; reglas de dominio pendientes de los casos de uso. |
| `Application` | Casos de uso, servicios, DTOs de aplicación, interfaces, autorización, validaciones. | `Domain` | Proyecto creado, sin casos de uso. |
| `Infrastructure` | EF Core, DbContext, configuraciones, migraciones, repositorios, archivos, settings. | `Domain`, `Application` | EF Core, DbContext, configuraciones, migración `InitialCreate`, seed y factory de diseño. |
| `Api` | Composición, endpoints, middleware, auth, errores, CORS/CSRF. | `Domain`, `Application`, `Infrastructure` | Arranque, CORS y composición de Infrastructure; sin endpoints de negocio. |

Las referencias entre proyectos se materializaron exactamente con la dirección anterior. `Api` referencia a las tres capas; no existe ninguna referencia desde `Domain` hacia otras capas. Las pruebas de persistencia viven en `tests/GestionTickets.Infrastructure.Tests` y referencian `Infrastructure`.

F2-I4.1 agrega la persistencia de sesiones (`user_sessions`) y de claves Data Protection (`DataProtectionKeys`), la implementación de `ITicketStore` y su registro en la composición de `Infrastructure`. F2-I4.3 agrega la configuración de autenticación por cookie con `ITicketStore`, expiración deslizante de 60 minutos, actualización de `last_activity_at` en cada request autenticado y revalidación de sesión en cada solicitud. F2-I4.4 agrega los endpoints de login, logout, sesión actual y CSRF, el middleware CSRF con `X-CSRF-TOKEN` obligatorio y los contadores de intentos fallidos en PostgreSQL; un login exitoso reinicia ambos contadores y no invalida las sesiones anteriores.

### 4.2 Estructura interna

Las carpetas se crearon como estructura de trabajo; las que aún no tienen código contienen un `.gitkeep`. `Directory.Build.props` centraliza `Nullable`, `ImplicitUsings` y `TreatWarningsAsErrors` para todos los proyectos. En F2-I3 se materializaron las entidades y enums de `Domain`, la persistencia de `Infrastructure` y el proyecto de pruebas de persistencia.

F2-I4.2 agrega en `Application` abstracciones de configuración, servicios de política de contraseñas, hash, contraseña provisional y reglas de identidad de usuario; en `Infrastructure` agrega lector/escritor de `SystemSetting` y el bootstrap idempotente del SUPERUSER. Se incorpora el proyecto de pruebas unitarias `GestionTickets.Application.Tests`.

```text
backend/src/GestionTickets.Domain/
├── Entities/
└── Enums/

backend/src/GestionTickets.Application/
├── Abstractions/
├── Authorization/
├── Common/
├── DTOs/
├── Features/
├── Mapping/
└── Validation/

backend/src/GestionTickets.Infrastructure/
├── DependencyInjection/
├── Security/
└── Persistence/
    ├── Configurations/
    ├── Migrations/
    ├── GestionTicketsDbContext.cs
    ├── GestionTicketsDbContextFactory.cs
    └── SeedData.cs

backend/src/GestionTickets.Api/
├── Configuration/
├── Contracts/
├── Endpoints/
├── Middleware/
├── Filters/
├── Mappings/
├── Program.cs
└── appsettings*.json

backend/tests/GestionTickets.Infrastructure.Tests/
├── PersistenceIntegrationTests.cs
└── PostgresFixture.cs
```

### 4.3 DTOs y contratos de transporte

- `Application` define los modelos de entrada/salida de los casos de uso (commands, queries, DTOs de aplicación).  
- `Api` puede reutilizar esos modelos como contrato de transporte cuando no haya necesidad de forma HTTP específica.  
- Si se requieren DTOs propios de transporte, se ubican en `Api/Contracts` y se mapean en `Api/Mappings`.  
- Se evita duplicar contratos: un solo modelo por caso de uso y mapeo explícito sólo para preocupaciones HTTP (ETag, headers, códigos).  
- La definición pública del contrato HTTP sigue en `docs/specification/api-contracts.md`.

### 4.4 Migraciones

`backend/src/GestionTickets.Infrastructure/Persistence/Migrations/`. La migración `InitialCreate` y el manifiesto `backend/.config/dotnet-tools.json` (dotnet-ef 10.0.15) quedaron materializados en F2-I3. La generación y aplicación se realizan con `dotnet-ef` versionado; ver `development-environment.md`. La factory de diseño permite generar migraciones sin depender de la configuración del host y usa `GESTION_TICKETS_CONNECTION` para aplicar la migración.

### 4.5 Configuración

`appsettings*.json` + User Secrets/variables de entorno. Sin secretos versionados.

Configuración implementada en F2-I2:

- `Cors:AllowedOrigins`: allowlist exacta de orígenes frontend. En `appsettings.json` queda vacía; `appsettings.Development.json` declara `https://localhost:5173`.
- La API valida la allowlist al arrancar: exige al menos un origen, HTTPS, sin comodines, sin ruta, query, fragmento ni barra final. Un valor inválido o ausente impide el arranque.
- El origen configurado se aplica con credenciales habilitadas (`AllowCredentials`), conforme a `security-design.md` §11 y ADR-017.
- `ConnectionStrings:Default` es obligatoria para `AddInfrastructure`; se configura por User Secrets o variables de entorno y no se versiona. La factory de diseño de EF Core acepta `GESTION_TICKETS_CONNECTION` para operaciones de migración.

### 4.6 Arranque y composición

`Program.cs` usa el modelo de hosting mínimo de ASP.NET Core y compone:

1. La configuración de la API y su política CORS (`AddApiConfiguration`).
2. El `DbContext` de EF Core y la cadena de conexión (`AddInfrastructure`).
3. La redirección HTTPS.
4. El enrutamiento y la política CORS.

No se registran endpoints, autenticación ni autorización en este incremento. La persistencia queda registrada y la API puede arrancar sin conectarse a PostgreSQL. El tipo `Program` se expone como parcial para las pruebas de integración.

### 4.7 Validaciones del backend

Desde `backend/`:

```bash
dotnet restore GestionTickets.sln
dotnet build GestionTickets.sln
dotnet test GestionTickets.sln
dotnet run --project src/GestionTickets.Api --launch-profile https
```

- `dotnet build` debe finalizar sin advertencias ni errores.
- `dotnet test` ejecuta las pruebas de arranque y configuración de `GestionTickets.Api.Tests` y las pruebas de persistencia de `GestionTickets.Infrastructure.Tests`.
- Las pruebas de persistencia requieren Docker y usan Testcontainers con `postgres:18`; aplican `InitialCreate` y validan seed, restricciones, índices y numeración de tickets.
- `dotnet run` debe escuchar en `https://localhost:5001`; una ruta inexistente responde `404`.
- Las pruebas de API verifican que la aplicación arranca, que el origen configurado pasa el preflight CORS con credenciales, que un origen desconocido no recibe cabecera de permiso y que la validación de configuración rechaza orígenes inválidos.

## 5. Frontend

### 5.1 Estructura

```text
frontend/
├── .nvmrc
├── index.html
├── package.json
├── pnpm-lock.yaml
├── tsconfig.json
├── tsconfig.app.json
├── tsconfig.node.json
├── vite.config.ts
├── public/
└── src/
    ├── app/
    │   ├── __tests__/App.test.tsx
    │   ├── App.tsx
    │   └── main.tsx
    ├── features/
    ├── components/
    ├── services/
    ├── hooks/
    ├── types/
    ├── styles/global.css
    ├── test/setup.ts
    └── vite-env.d.ts
```

Materializado en F2-I2:

- Vite + React + TypeScript, entrada `src/app/main.tsx`.
- Vitest + React Testing Library + jsdom y coverage V8 (PD-010), con setup en `src/test/setup.ts`.
- Dev server HTTPS en `https://localhost:5173` mediante `@vitejs/plugin-basic-ssl`, conforme a ADR-017/PD-005; el certificado autofirmado se acepta una vez por desarrollador.
- Node.js declarado en `.nvmrc` (`24`) y `engines` (`>=24.15.0`); pnpm declarado en `packageManager`.
- Sin funcionalidad de negocio, sin cliente HTTP y sin archivos `.env*`; esos elementos pertenecen a incrementos posteriores.

### 5.2 Cliente HTTP

Pendiente de implementación en un incremento posterior, todavía sin asignación en el plan actual. El cliente deberá centralizar el envío de solicitudes con credenciales (`credentials: 'include'`) y el tratamiento de respuestas (401, 403, 409, renovación de actividad implícita del backend).

No administra la cookie `HttpOnly`; esa responsabilidad corresponde al navegador.

La “renovación” observable corresponde a la expiración deslizante de 60 minutos gestionada por el backend ante actividad autenticada, no a refresh tokens.

### 5.3 Organización

Organización por feature (vertical slicing), con componentes compartidos sólo cuando se reutilizan. Tipos alineados al contrato de API.

### 5.4 Validaciones del frontend

Desde `frontend/`:

```bash
pnpm install --frozen-lockfile
pnpm build
pnpm test
pnpm test:coverage
pnpm dev
```

- `pnpm build` ejecuta TypeScript y el build de producción de Vite.
- `pnpm test` ejecuta Vitest con jsdom y React Testing Library.
- `pnpm test:coverage` genera coverage con provider V8.
- `pnpm dev` debe escuchar en `https://localhost:5173`.
- El esqueleto no contiene funcionalidad de negocio ni cliente HTTP; solo el shell de la aplicación y su prueba de humo.

## 6. Dependencias y reglas

- `Domain` no depende de otros proyectos.  
- `Application` depende sólo de `Domain`.  
- `Infrastructure` implementa interfaces de `Application`.  
- `Api` compone y expone.  
- Frontend depende sólo del contrato HTTP.  
- No crear proyectos adicionales sin responsabilidad concreta.  
- No poner lógica de negocio en endpoints ni componentes.

## 7. Ubicación de configuración, pruebas y migraciones

| Elemento | Ubicación |
|---|---|
| Configuración backend | `Api/appsettings*.json` + `Api/Configuration/` + User Secrets/env |
| Configuración frontend | `frontend/.env*` (sin secretos) |
| Migraciones | `Infrastructure/Persistence/Migrations/` |
| Pruebas backend | `backend/tests/GestionTickets.Api.Tests/` y futuros proyectos en `backend/tests/` |
| Pruebas frontend | `frontend/src/**/__tests__/` o `frontend/tests/` |
| Documentación | `docs/` |

## 8. Convenciones de nombres

### 8.1 Backend (C#)

PascalCase tipos/métodos/propiedades públicas; camelCase variables/parámetros; `_camelCase` campos privados; `I` para interfaces; un tipo por archivo; namespaces `GestionTickets.<Capa>.<Area>`; entidades/enums en inglés.

### 8.2 Base de datos (PostgreSQL)

Tablas/columnas `snake_case`; PK `pk_<tabla>` con columna `id` (uuid); FK `fk_<tabla>_<columna>`; índices `ix_<tabla>_<columna(s)>`; unicidad `uq_<tabla>_<columna(s)>`; checks `ck_<tabla>_<regla>`. `text` por defecto; `varchar(n)` sólo con límite aprobado; enums como `varchar(50)` en `UPPER_SNAKE_CASE`; temporales `timestamptz`; JSON `jsonb`. La unicidad funcional de `legajo`, `username` y `email` se implementa con índices únicos sobre `lower(...)`; los códigos reutilizables se protegen con índices únicos parciales `WHERE is_active`. La numeración de tickets usa la secuencia `ticket_number_seq`.

Límites aprobados en F2-I3: enums, códigos, `key`, `legajo`, `username`, `resource` y `action` usan `varchar(50)`; `email` e `identifier`, `varchar(254)`; `ip_address`, `varchar(45)`; `checksum`, `varchar(64)`; `content_type` y `entity_type`, `varchar(100)`; `original_file_name`, `varchar(255)`; `storage_key`, `varchar(200)`. El resto de los textos usa `text`.

### 8.3 Frontend (TypeScript/React)

Componentes `PascalCase`; hooks `useX`; funciones/variables `camelCase`; constantes `UPPER_SNAKE_CASE`; archivos de componente `PascalCase.tsx`; utilidades `camelCase.ts`; carpetas `kebab-case`.

### 8.4 API

Recursos en plural minúsculas; campos `snake_case`; códigos de error estables en inglés; mensajes al usuario en español.

## 9. Criterios para incorporar nuevas funcionalidades

1. Modelar regla en `Domain`.  
2. Agregar caso de uso en `Application`.  
3. Actualizar persistencia y migración si cambia el modelo.  
4. Agregar endpoint con permiso y alcance.  
5. Agregar feature frontend.  
6. Registrar auditoría/logs de seguridad.  
7. Agregar pruebas.  
8. Actualizar documentación si cambia contrato/permisos.  
9. Actualizar matriz de permisos/alcance.

No agregar funcionalidades fuera de la especificación sin actualizar primero la documentación de Fase 1.

## 10. Transición

- `/legacy`, `docs/analysis/` y `docs/definitions/analysis-definitions.md` son temporales.  
- Necesarios para trazabilidad y comprensión del legado.  
- Eliminables en limpieza controlada cuando su contenido relevante esté preservado.  
- No se eliminan en este incremento.

## 11. Pendientes inmediatos

| Tema | Incremento previsto |
|---|---|
| Autenticación, sesiones, contraseñas y autorización | F2-I4 |
| Seguridad, logs y comprobantes | F2-I5 |
| Integración frontend con la API (cliente HTTP y `.env*`) | Pendiente de asignación |
| Funcionalidades de negocio del frontend | Pendiente de asignación |
| Entorno de desarrollo, pruebas y documentación técnica | F2-I6 |

F2-I3 quedó materializado: PostgreSQL 18 por Docker Compose, EF Core, entidades, migración `InitialCreate`, seed y pruebas de persistencia con Testcontainers. PD-010 quedó materializado en F2-I2: el frontend existe y ejecuta Vitest + React Testing Library + jsdom + coverage V8. No se implementó funcionalidad de negocio ni integración con la API.
