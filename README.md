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

- **Backend:** ASP.NET Core (.NET 10), Clean Architecture, SignalR, EF Core + PostgreSQL, FluentValidation, xUnit, FluentAssertions, Moq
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
| POST | `/api/boards/{id}/members` | Invita por email a un usuario registrado (solo el propietario) |
| POST | `/api/columns/{id}/cards` | Crea una tarjeta al final de la columna |
| PATCH, DELETE | `/api/cards/{id}` | Edita o elimina una tarjeta (`version` en el body del PATCH) |
| PUT | `/api/cards/{id}/position` | Mueve: `{ targetColumnId, beforeCardId, afterCardId, version }` |
| GET | `/health` | Estado de la API y de la base de datos |

Tiempo real: hub en `/hubs/board` (`JoinBoard`, `LeaveBoard`; eventos `CardCreated`, `CardUpdated`, `CardMoved`, `CardDeleted`). El cliente envía su id de conexión en el encabezado `X-SignalR-Connection-Id` para no recibir su propio evento.

## Integración continua

Cada push o pull request a `main` ejecuta en GitHub Actions:

- **`api.yml`** (cambios en `api/`): restore, build, `dotnet format --verify-no-changes`, pruebas y construcción de la imagen Docker.
- **`web.yml`** (cambios en `web/`): `npm ci`, lint, typecheck, pruebas con Vitest y `next build`.

Los workflows no necesitan secretos. Render y Vercel despliegan solos desde `main` con su integración de Git.

## Despliegue

Orden: **Supabase → Render → Vercel → volver a Render para CORS**. Todo usa planes gratuitos. Los valores entre `< >` los completas tú; no los subas al repositorio.

### 1. Supabase (PostgreSQL)

1. Crea un proyecto en [supabase.com](https://supabase.com) y guarda la contraseña de la base de datos.
2. Ve a **Connect → Session pooler** y copia los datos de conexión. Supabase los muestra como URI (`postgresql://...`); la API usa el formato de Npgsql:

   ```
   Host=<aws-0-REGION.pooler.supabase.com>;Port=5432;Database=postgres;Username=postgres.<PROJECT-REF>;Password=<CONTRASEÑA>;SSL Mode=Require
   ```

   Usa el **Session pooler** (puerto 5432), no el Transaction pooler (6543): las migraciones de EF Core necesitan sesión.
3. No hace falta crear tablas: la API aplica las migraciones y crea la cuenta demo al arrancar.

### 2. Render (API .NET en Docker)

1. **New → Web Service** → conecta el repositorio de GitHub.
2. Configura:

   | Campo | Valor |
   | --- | --- |
   | Root Directory | `api` |
   | Runtime / Language | **Docker** (usa `api/Dockerfile`) |
   | Instance Type | Free |
   | Health Check Path | `/health` |
   | Auto-Deploy | On Commit (despliega cada push a `main`) |

3. Variables de entorno (**Environment**):

   | Variable | Valor |
   | --- | --- |
   | `ConnectionStrings__Default` | La cadena de Npgsql del paso 1 |
   | `Jwt__Key` | Clave aleatoria de 32+ caracteres (comando abajo) |
   | `Cors__AllowedOrigins` | `<https://TU-APP.vercel.app>` (sin `/` al final; varias separadas por coma). Pon `http://localhost:3000` mientras no tengas Vercel |
   | `Database__MigrateOnStartup` | `true` |

   Render define `PORT` (10000); la API lo lee sola. Para generar `Jwt__Key` en PowerShell:

   ```powershell
   $b = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)
   ```

4. Cuando termine el primer despliegue, abre `https://<TU-API>.onrender.com/health`: debe responder `Healthy`.

### 3. Vercel (frontend Next.js)

1. **Add New → Project** → importa el repositorio.
2. **Root Directory:** `web` (Vercel detecta Next.js solo).
3. Variables de entorno, antes de desplegar:

   | Variable | Valor |
   | --- | --- |
   | `API_URL` | `https://<TU-API>.onrender.com` |
   | `NEXT_PUBLIC_HUB_URL` | `https://<TU-API>.onrender.com/hubs/board` |

   `NEXT_PUBLIC_HUB_URL` se incrusta al compilar: si la cambias, vuelve a desplegar (**Deployments → Redeploy**).
4. Despliega y copia la URL de producción (`https://<TU-APP>.vercel.app`).

### 4. Cerrar el círculo

1. En Render, cambia `Cors__AllowedOrigins` a la URL de Vercel (puedes dejar también `http://localhost:3000`, separado por coma). Render redespliega solo.
2. Abre la URL de Vercel, pulsa **Probar demo** y abre el mismo tablero en el celular: mueve una tarjeta y debe aparecer en el otro dispositivo.
3. Actualiza la línea "Demo · API" al inicio de este README.

### Antes de una demo

- El plan gratuito de Render apaga la API tras ~15 min sin uso: abre `/health` unos minutos antes (el primer arranque tarda ~1 min).
- Supabase pausa el proyecto tras una semana sin actividad: entra al panel y confirma que esté activo.
- Si algo falla en la nube, la demo funciona en local con `docker compose up -d` y `npm run dev` (ver `docs/PROMPTS.md` → "Plan B sin despliegue").

---

Hecho por Juan Sebastián Pérez.
