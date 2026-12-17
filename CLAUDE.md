# FlowBoard: Kanban colaborativo en tiempo real

Proyecto de portafolio de Juan Sebastián Pérez (desarrollador full stack, Medellín) para mostrar en ferias de empleo y entrevistas. Cuando alguien mueve una tarjeta, los demás miembros ven el cambio en menos de 1 s.

**La fuente de verdad es `docs/ingenieria.md`** (requisitos, casos de uso, historias HU-01 a HU-16, API, modelo de datos, pruebas). Los diagramas están en `docs/diagramas.md`. Antes de implementar una historia, lee su fila en la tabla de historias de usuario y sus criterios de aceptación. Si algo del código contradice el documento, pregunta antes de cambiar el diseño.

## Stack

| Capa | Tecnología | Despliegue |
| --- | --- | --- |
| Backend | ASP.NET Core en .NET 10, Web API con controllers, SignalR, EF Core con Npgsql, FluentValidation, Serilog | Render (Docker) |
| Frontend | Next.js (App Router) con TypeScript estricto, Tailwind CSS, dnd-kit, Motion, `@microsoft/signalr` | Vercel |
| Base de datos | PostgreSQL | Supabase (Session pooler) |
| Pruebas | xUnit, FluentAssertions, Moq, WebApplicationFactory, Testcontainers; Vitest, Testing Library, Playwright | GitHub Actions |

## Estructura del repositorio (monorepo)

```
/api                         Solución .NET (root directory del servicio en Render)
  FlowBoard.sln
  src/FlowBoard.Domain/
  src/FlowBoard.Application/
  src/FlowBoard.Infrastructure/
  src/FlowBoard.Api/
  tests/FlowBoard.Domain.Tests/
  tests/FlowBoard.Application.Tests/
  tests/FlowBoard.Api.IntegrationTests/
  Dockerfile
/web                         Next.js (root directory del proyecto en Vercel)
/docs                        Documento de ingeniería y diagramas
docker-compose.yml           API + PostgreSQL para desarrollo local
.github/workflows/           api.yml y web.yml
```

Esto reemplaza al árbol de la sección "Solución" de `docs/ingenieria.md`, que muestra solo la parte .NET.

## Comandos

```bash
# Backend
cd api && dotnet build
cd api && dotnet test
cd api && dotnet format --verify-no-changes
cd api && dotnet ef migrations add <Nombre> -p src/FlowBoard.Infrastructure -s src/FlowBoard.Api
docker compose up -d            # API en http://localhost:8080 + PostgreSQL

# Frontend
cd web && npm run dev           # http://localhost:3000
cd web && npm run lint && npm run typecheck && npm test
cd web && npx playwright test
```

Si un comando no existe todavía (por ejemplo `typecheck`), créalo en `package.json` en lugar de saltarte la verificación.

## Reglas de arquitectura (no negociables)

- **Dependencias:** Api → Application e Infrastructure; Infrastructure → Application; Application → Domain. Domain no referencia ningún paquete externo. Application no referencia EF Core, ASP.NET ni SignalR.
- **Escrituras solo por REST.** El hub `/hubs/board` únicamente une o saca conexiones de grupos (`JoinBoard`, `LeaveBoard`) y difunde eventos. Nunca escribe en la base.
- **Tiempo real con `IRealtimeNotifier`** (interfaz en Application, implementación `SignalRNotifier` en Api). Los eventos se envían con `Clients.GroupExcept` para excluir la conexión que hizo el cambio, y solo **después** de `SaveChanges`.
- **Concurrencia optimista** con la columna de sistema `xmin` de PostgreSQL como token de concurrencia. Un conflicto se devuelve como 409.
- **Posiciones fraccionarias** (`double`): la nueva posición es el punto medio entre las vecinas. Si la diferencia baja de 1e-6, se renumera la columna en una transacción.
- **Result pattern** para errores esperados (NotFound → 404, Forbidden → 403, Conflict → 409, Validation → 400). Las excepciones son solo para lo inesperado. Todos los errores salen como ProblemDetails.
- **Sin MediatR**: un handler por caso de uso, registrado con la inyección de dependencias nativa.
- **UUID generados en la aplicación**, para que el frontend pueda crear elementos de forma optimista.
- **Frontend con renderizado en el cliente** (`"use client"`, datos con fetch y skeletons). REST va por el proxy `web/app/api/[...path]/route.ts`; SignalR conecta directo a la API con `accessTokenFactory`.
- **Animaciones con Motion** (`motion/react`): `layout` en las tarjetas para que se deslicen al recibir `CardMoved`.

## Convenciones

- Código, nombres y commits en inglés; textos de la interfaz en español.
- Conventional Commits: `feat(api): ...`, `fix(web): ...`, `test: ...`, `chore: ...`. Menciona la historia: `feat(api): move card endpoint (HU-11)`.
- Una rama por historia (`feat/hu-11-move-card`) cuando haya tiempo; en modo exprés se puede trabajar directo en `main`.
- Nunca subas secretos. Usa `appsettings.Development.json` (ignorado) o `dotnet user-secrets` en local, y `.env.local` en `web/`. Mantén actualizados `.env.example` y `appsettings.Example.json`.
- Responsive desde 360 px. En menos de 768 px, las columnas se desplazan en horizontal con scroll snap. Botones de al menos 44 px.

## Definición de terminado

Una historia está terminada cuando:

1. Cumple todos sus criterios de aceptación de `docs/ingenieria.md`.
2. Tiene pruebas, y `dotnet test` y las verificaciones de `web` pasan.
3. Funciona en un viewport de escritorio y en uno de celular.
4. El README refleja cualquier cambio de configuración.

Al terminar una historia, resume en 3 o 4 líneas qué cambió y qué falta, y propón el commit.

## Prioridad

Primero las historias Must: HU-01, 02, 04, 05, 09, 10, 11, 12, 15 y 16. Después las Should: HU-06, 07, 08, 13 y 14. HU-03 (refresh token) es Could. Si el tiempo es corto, consulta `docs/PROMPTS.md` → "Modo exprés".
