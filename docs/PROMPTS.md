# Prompts para Claude Code

Copia cada prompt en Claude Code, en orden. Espera a que termine cada fase, revisa lo que hizo y haz commit antes de pasar a la siguiente. Los comandos `/historia`, `/verificar` y `/demo-lista` están en `.claude/commands/`.

Consejo: para las fases grandes, activa el modo de planificación (Shift+Tab hasta ver "plan mode"). Claude te muestra el plan, lo apruebas y luego lo ejecuta.

---

## Modo exprés (si la feria es mañana)

Objetivo: una demo que funcione en el portátil y en el celular con solo las historias que se ven en vivo. Se saltan las pruebas de integración y la presencia. Tiempo estimado: 4 a 6 horas con Claude Code trabajando.

### E1 · Backend mínimo

```
Lee CLAUDE.md y docs/ingenieria.md. Estamos en modo exprés: la demo es mañana.
Crea la solución .NET en /api con los 4 proyectos de Clean Architecture y solo un proyecto de pruebas (FlowBoard.Application.Tests).
Implementa HU-01, HU-02, HU-04, HU-05, HU-09, HU-10, HU-11 y HU-15 con los endpoints de la sección "Endpoints REST" que necesitan.
Incluye el hub /hubs/board con JoinBoard/LeaveBoard e IRealtimeNotifier para CardCreated, CardUpdated, CardMoved y CardDeleted (HU-12).
Usa xmin para la concurrencia y posiciones fraccionarias. Agrega datos semilla: usuario demo@flowboard.dev con un tablero "Lanzamiento FlowBoard" de 3 columnas y 8 tarjetas realistas.
Agrega /health, CORS desde configuración, el Dockerfile multi-stage y docker-compose.yml con PostgreSQL.
Escribe pruebas unitarias solo para el cálculo de posición y para MoveCard (miembro vs. no miembro).
Al final, ejecuta docker compose up y prueba con curl: login demo, GET del tablero y mover una tarjeta.
```

### E2 · Frontend mínimo

```
Crea el frontend en /web con Next.js (App Router), TypeScript estricto, Tailwind, dnd-kit, motion y @microsoft/signalr, todo con renderizado en el cliente.
Pantallas: /login (con botón grande "Probar demo"), /boards (lista) y /boards/[id] (tablero).
Tablero: columnas con tarjetas, arrastrar y soltar con mouse, pantalla táctil y teclado (sensores de dnd-kit), actualización optimista con reversión si la API falla, panel para crear y editar tarjetas.
REST por el proxy app/api/[...path]/route.ts usando API_URL; SignalR directo a NEXT_PUBLIC_HUB_URL con accessTokenFactory, reconexión automática y JoinBoard al abrir el tablero.
Aplica los eventos al estado y anima las tarjetas con layout de motion.
Responsive: en menos de 768 px, columnas con scroll horizontal y scroll snap.
Diseño limpio y profesional: fondo neutro, tarjetas con sombra suave, color de prioridad y fecha vencida en rojo.
Al final, levanta todo en local y verifica que mover una tarjeta en una pestaña la mueve en otra.
```

### E3 · Despliegue

```
Prepara el despliegue: 
1) Revisa que el Dockerfile de /api escuche en el puerto de la variable PORT y corra como usuario sin privilegios.
2) Haz que la API aplique las migraciones y los datos semilla al arrancar si la variable Database__MigrateOnStartup es true (solo para el modo exprés).
3) Crea .github/workflows/api.yml (build + test) y web.yml (lint + typecheck + build).
4) Escribe en el README los pasos exactos para Supabase (Session pooler), Render (Docker, root directory api, health check /health) y Vercel (root directory web) con la lista de variables de entorno.
No inventes valores de variables: déjame marcadores para completar.
```

Después de E3 haces tú los pasos en Supabase, Render y Vercel (los deja escritos en el README). Luego:

```
/demo-lista
```

### Plan B sin despliegue

Si Render o Vercel fallan esta noche, la demo funciona igual en tu red local:

```
Configura la demo local para mostrar desde el portátil y el celular en la misma red Wi-Fi:
la API con docker compose, Next.js con "npm run dev -- --hostname 0.0.0.0", CORS y NEXT_PUBLIC_HUB_URL apuntando a la IP local del portátil.
Escribe los pasos en docs/demo-local.md, incluyendo cómo ver la IP en Windows y en macOS.
```

Y graba un video de 30 segundos de la demo funcionando, por si en la feria no hay buena conexión.

---

## Plan completo (por fases)

Úsalo después de la feria para terminar el proyecto con toda la ingeniería del documento.

### Fase 0 · Base del repositorio

```
Lee CLAUDE.md y docs/ingenieria.md completos.
Crea la estructura del monorepo: /api con la solución .NET de 4 proyectos y 3 proyectos de pruebas, /web vacío por ahora, docker-compose.yml con PostgreSQL, .editorconfig, Directory.Build.props con Nullable y TreatWarningsAsErrors, y un README inicial.
Verifica que dotnet build y dotnet test pasen. No implementes historias todavía.
```

### Fase 1 · Dominio y autenticación

```
/historia HU-01
```

```
/historia HU-02
```

```
/historia HU-15
```

### Fase 2 · Tableros, columnas y tarjetas

```
/historia HU-04
```

```
/historia HU-05
```

```
/historia HU-09
```

```
/historia HU-10
```

```
/historia HU-08
```

### Fase 3 · Movimiento y tiempo real

```
/historia HU-11
```

```
/historia HU-12
```

```
Agrega una prueba de integración de tiempo real: dos HubConnection en el mismo tablero; una mueve una tarjeta por REST y la otra debe recibir CardMoved en menos de 1 s. Usa WebApplicationFactory y Testcontainers.
```

### Fase 4 · Nube y CI/CD

```
Implementa la sección "Despliegue, Docker y CI/CD" de docs/ingenieria.md: Dockerfile multi-stage sin root, migration bundle de EF Core, .github/workflows/api.yml con build, format, tests, imagen Docker, migraciones a Supabase y deploy hook de Render solo en main, y web.yml para el frontend.
Usa secretos de GitHub con los nombres de la tabla "Variables de entorno". Documenta en el README qué secreto crear y dónde.
```

### Fase 5 · Frontend

Usa los prompts E2 del modo exprés y luego:

```
/historia HU-16
```

### Fase 6 · Historias Should

```
/historia HU-06
```

```
/historia HU-07
```

```
/historia HU-13
```

```
/historia HU-14
```

### Fase 7 · Pruebas de punta a punta y pulido

```
Agrega una prueba de Playwright con dos contextos de navegador en el mismo tablero: mover una tarjeta en uno debe hacerla aparecer en el otro. Agrégala al workflow web.yml contra un entorno local levantado con docker compose.
```

```
/verificar
```

```
Actualiza el README para reclutadores: qué es, enlace a la demo, GIF del tiempo real, diagrama de arquitectura (de docs/diagramas.md), stack, decisiones técnicas en 5 viñetas y cómo correrlo en local con dos comandos.
```
