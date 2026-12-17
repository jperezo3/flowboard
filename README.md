# FlowBoard

Tablero Kanban colaborativo en tiempo real. Cuando alguien mueve una tarjeta, todos los miembros que tienen el tablero abierto la ven moverse en menos de un segundo, sin recargar.

> 🚧 En construcción. Demo: _(URL de Vercel)_ · API: _(URL de Render)_

## Arquitectura

```mermaid
flowchart LR
    B["Navegador<br/>portátil y celular"] -- HTTPS --> V["Vercel<br/>Next.js"]
    V -- REST --> R["Render · Docker<br/>.NET 10 API + SignalR"]
    R -- SQL --> S[("Supabase<br/>PostgreSQL")]
    B <-. WebSocket .-> R
```

Más diagramas en [docs/diagramas.md](docs/diagramas.md) y el diseño completo en [docs/ingenieria.md](docs/ingenieria.md).

## Stack

- **Backend:** ASP.NET Core (.NET 10), Clean Architecture, SignalR, EF Core + PostgreSQL, FluentValidation, xUnit, Testcontainers
- **Frontend:** Next.js, TypeScript, Tailwind CSS, dnd-kit, Motion
- **Infraestructura:** Docker, GitHub Actions, Render, Vercel, Supabase

## Decisiones técnicas

- Escrituras por REST y eventos por SignalR: la validación y la autorización viven en un solo lugar.
- Concurrencia optimista con `xmin` de PostgreSQL: si dos personas editan la misma tarjeta, la segunda recibe 409 y su vista se resincroniza.
- Posiciones fraccionarias: mover una tarjeta actualiza una sola fila.
- Inversión de dependencias para el tiempo real: los casos de uso usan `IRealtimeNotifier` sin conocer SignalR.

## Correr en local

```bash
cp .env.example .env        # una sola vez: completa POSTGRES_PASSWORD y JWT_KEY (32+ caracteres)
docker compose up -d        # API en http://localhost:8080 y PostgreSQL, con migraciones y cuenta demo
cp web/.env.example web/.env.local     # una sola vez: API_URL y NEXT_PUBLIC_HUB_URL
cd web && npm install && npm run dev   # http://localhost:3000
```

Verificaciones del frontend: `cd web && npm run lint && npm run typecheck && npm test && npm run build`.

| Variable (web) | Para qué | Local |
| --- | --- | --- |
| `API_URL` | URL de la API para el proxy REST de Next.js (solo servidor) | `http://localhost:8080` |
| `NEXT_PUBLIC_HUB_URL` | Hub de SignalR; el navegador conecta directo | `http://localhost:8080/hubs/board` |

Para correr la API fuera de Docker (`cd api && dotnet run --project src/FlowBoard.Api`), copia `api/src/FlowBoard.Api/appsettings.Example.json` como `appsettings.Development.json` y completa los valores.

### Endpoints disponibles

| Método | Ruta | Qué hace |
| --- | --- | --- |
| POST | `/api/auth/register`, `/api/auth/login`, `/api/auth/demo` | Registro, inicio de sesión y cuenta demo (devuelven el JWT) |
| GET | `/api/auth/me` | Usuario del token actual |
| GET, POST | `/api/boards` | Lista (propios y compartidos) y creación |
| GET | `/api/boards/{id}` | Tablero completo con columnas y tarjetas |
| POST | `/api/columns/{id}/cards` | Crea una tarjeta al final de la columna |
| PATCH, DELETE | `/api/cards/{id}` | Edita o elimina una tarjeta (`version` en el body del PATCH) |
| PUT | `/api/cards/{id}/position` | Mueve: `{ targetColumnId, beforeCardId, afterCardId, version }` |
| GET | `/health` | Estado de la API y de la base de datos |

Tiempo real: hub en `/hubs/board` (`JoinBoard`, `LeaveBoard`; eventos `CardCreated`, `CardUpdated`, `CardMoved`, `CardDeleted`). El cliente envía su id de conexión en el encabezado `X-SignalR-Connection-Id` para no recibir su propio evento.

---

Hecho por Juan Sebastián Pérez.
