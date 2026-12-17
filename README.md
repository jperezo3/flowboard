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
docker compose up -d        # API en http://localhost:8080 y PostgreSQL
cd web && npm install && npm run dev   # http://localhost:3000
```

---

Hecho por Juan Sebastián Pérez.
