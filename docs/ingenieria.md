# Kanban en tiempo real: documento de ingeniería

12 de diciembre de 2026 · Juan Sebastián Pérez

## Visión y alcance

FlowBoard es un tablero Kanban colaborativo en tiempo real: cuando alguien mueve una tarjeta, todos los que tienen el tablero abierto ven el cambio en menos de un segundo, sin recargar. El objetivo es mostrar un perfil full stack completo (backend .NET, frontend Next.js, base de datos, Docker, CI/CD y nube) en la feria de empleo del jueves 17 de diciembre de 2026.

**Problema que resuelve.** Los equipos pequeños necesitan ver en el mismo momento el estado del trabajo. Si cada persona tiene que recargar la página, el tablero se desactualiza y aparecen conflictos.

**Dentro del MVP**

- Registro e inicio de sesión con JWT, y un botón "Probar demo" con una cuenta precargada.
- Tableros con columnas y tarjetas: crear, editar, eliminar y reordenar.
- Arrastrar y soltar tarjetas con mouse, pantalla táctil y teclado.
- Sincronización en tiempo real con SignalR y presencia de quién está conectado.
- Invitación de miembros por email, con roles Propietario y Miembro.
- Interfaz responsive, de 360 px (celular) a 1440 px (portátil).

**Fuera del MVP:** adjuntos, comentarios, notificaciones por correo, inicio de sesión con Google o GitHub, modo sin conexión e historial de actividad. Quedan como trabajo futuro.

| Capa | Tecnología | Despliegue |
| --- | --- | --- |
| Frontend | Next.js (App Router, renderizado en el cliente), TypeScript, Tailwind CSS, dnd-kit, Motion, cliente de SignalR | Vercel |
| Backend | ASP.NET Core (.NET 10) Web API, SignalR, EF Core, FluentValidation, Serilog | Render, contenedor Docker |
| Base de datos | PostgreSQL | Supabase |
| CI/CD | GitHub Actions | GitHub |

## Requisitos

Hay 12 requisitos funcionales y 8 no funcionales. Los no funcionales son los que más pesan en una entrevista técnica: muestran que el sistema se pensó para producción y no solo para que funcione.

### Funcionales

| ID | Requisito | Historias |
| --- | --- | --- |
| RF-01 | Registrar usuarios con nombre, email único y contraseña | HU-01 |
| RF-02 | Autenticar con email y contraseña y emitir un JWT | HU-02, HU-03 |
| RF-03 | Entrar con una cuenta demo precargada | HU-15 |
| RF-04 | Crear, renombrar y eliminar tableros | HU-04, HU-07 |
| RF-05 | Listar los tableros propios y los compartidos | HU-05 |
| RF-06 | Invitar miembros por email, con rol Propietario o Miembro | HU-06 |
| RF-07 | Crear, renombrar, reordenar y eliminar columnas | HU-08 |
| RF-08 | Crear, editar y eliminar tarjetas (título, descripción, fecha límite, prioridad) | HU-09, HU-10 |
| RF-09 | Mover tarjetas entre columnas y dentro de una misma columna, guardando la posición | HU-11 |
| RF-10 | Avisar en tiempo real a los miembros conectados de cada cambio en el tablero | HU-12 |
| RF-11 | Mostrar quién está conectado al tablero | HU-13 |
| RF-12 | Reconectar y resincronizar el tablero tras perder la conexión | HU-14 |

### No funcionales

| ID | Atributo | Requisito medible |
| --- | --- | --- |
| RNF-01 | Rendimiento | Un cambio llega a los demás clientes en menos de 1 s con el servicio ya activo |
| RNF-02 | Seguridad | Contraseñas con BCrypt; JWT firmado con HS256 y vigencia de 60 min; HTTPS en todo; CORS limitado al dominio de Vercel |
| RNF-03 | Autorización | Toda operación sobre un tablero verifica que el usuario sea miembro; solo el propietario invita, renombra o elimina |
| RNF-04 | Consistencia | Control de concurrencia optimista: si dos personas editan la misma tarjeta a la vez, la segunda recibe 409 y su vista se resincroniza |
| RNF-05 | Usabilidad | Interfaz responsive de 360 a 1440 px; arrastrar y soltar con mouse, pantalla táctil y teclado |
| RNF-06 | Mantenibilidad | Clean Architecture en el backend; cobertura de pruebas de al menos 70 % en la capa Application |
| RNF-07 | Observabilidad | Endpoint `/health`; logs estructurados con Serilog; errores en formato ProblemDetails (RFC 9457) |
| RNF-08 | Portabilidad | La API corre igual en local (docker-compose) y en Render, porque usa la misma imagen Docker |

Restricción conocida: el plan gratuito de Render apaga el servicio cuando no se usa, así que la primera petición tarda más. RNF-01 se mide con el servicio activo, y antes de la demo se precalienta.

## Actores y casos de uso

Hay tres actores humanos y uno externo. El Propietario hereda todo lo que hace el Usuario registrado y además administra el tablero. El Hub de SignalR es un actor secundario: recibe cada cambio y lo difunde.

> **Diagrama:** 12 casos de uso: todo cambio en el tablero se difunde en tiempo real. Versión Mermaid en [diagramas.md](diagramas.md).

Gestionar columnas, gestionar tarjetas y mover tarjeta incluyen siempre CU-09: ningún cambio se guarda sin avisar a los demás miembros.

### Especificación de CU-08: Mover tarjeta

| Campo | Detalle |
| --- | --- |
| Actor principal | Usuario registrado, miembro del tablero |
| Actor secundario | Hub SignalR |
| Precondiciones | El usuario inició sesión, es miembro del tablero y lo tiene abierto |
| Disparador | El usuario suelta una tarjeta en otra posición o columna |
| Postcondiciones | La tarjeta queda en su nueva posición en la base de datos y todos los miembros conectados la ven ahí |
| Historias | HU-11, HU-12 |

**Flujo principal**

1. El usuario arrastra la tarjeta y la suelta en la posición de destino.
2. El frontend la mueve de inmediato en pantalla (actualización optimista).
3. El frontend envía `PUT /api/cards/{id}/position` con la columna destino, las tarjetas vecinas y la versión actual.
4. La API valida el token, verifica que el usuario sea miembro y calcula la nueva posición.
5. La API guarda el cambio y aumenta la versión de la tarjeta.
6. La API responde 200 con la tarjeta actualizada.
7. Se incluye CU-09: el hub envía `CardMoved` a los demás miembros conectados, que ven la tarjeta moverse con una animación.

**Flujos alternos**

- **4a. El usuario no es miembro:** la API responde 403 y el frontend devuelve la tarjeta a su lugar.
- **5a. Conflicto de versión:** otra persona movió o editó la tarjeta antes. La API responde 409, el frontend recarga el tablero y muestra "Otra persona cambió esta tarjeta".
- **6a. Error de red:** el frontend devuelve la tarjeta a su lugar y ofrece reintentar.
- **7a. Un miembro está desconectado:** no recibe el evento; al reconectarse recarga el tablero completo (HU-14).

### Trazabilidad

| Caso de uso | Actores | Historias |
| --- | --- | --- |
| CU-01 Registrarse | Visitante | HU-01 |
| CU-02 Iniciar sesión | Visitante | HU-02, HU-03 |
| CU-03 Probar demo | Visitante | HU-15 |
| CU-04 Crear tablero | Usuario registrado | HU-04 |
| CU-05 Ver tableros | Usuario registrado | HU-05 |
| CU-06 Gestionar columnas | Usuario registrado | HU-08 |
| CU-07 Gestionar tarjetas | Usuario registrado | HU-09, HU-10 |
| CU-08 Mover tarjeta | Usuario registrado | HU-11 |
| CU-09 Difundir cambio en tiempo real | Hub SignalR | HU-12, HU-14 |
| CU-10 Ver quién está conectado | Usuario registrado, Hub SignalR | HU-13 |
| CU-11 Invitar miembro | Propietario | HU-06 |
| CU-12 Renombrar o eliminar tablero | Propietario | HU-07 |

HU-16 (uso en el celular) es un requisito transversal: aplica a todos los casos de uso.

## Historias de usuario

Son 16 historias que suman 46 puntos. Las 10 marcadas como Must (29 puntos) son el MVP de la feria; las Should (14 puntos) entran si sobra tiempo; la Could queda para después. Prioridad con MoSCoW y estimación en puntos de historia (escala Fibonacci).

| ID | Épica | Historia | Criterios de aceptación | Prioridad | Puntos |
| --- | --- | --- | --- | --- | --- |
| HU-01 | Autenticación | Como visitante, quiero registrarme con nombre, email y contraseña para tener mis propios tableros. | Un email ya registrado devuelve 409 con un mensaje claro. La contraseña tiene al menos 8 caracteres y un número. Al registrarme quedo con la sesión iniciada. | Must | 3 |
| HU-02 | Autenticación | Como usuario, quiero iniciar y cerrar sesión para acceder a mis tableros de forma segura. | Con credenciales válidas recibo un JWT y voy a mis tableros. Con credenciales inválidas veo un mensaje genérico, sin decir qué dato falló. Al recargar sigo con la sesión iniciada. | Must | 2 |
| HU-03 | Autenticación | Como usuario, quiero que mi sesión se renueve sola para no tener que volver a entrar cada hora. | Un refresh token de 7 días renueva el JWT antes de que venza. Al cerrar sesión, el refresh token se revoca. | Could | 3 |
| HU-04 | Tableros | Como usuario, quiero crear un tablero para organizar un proyecto. | El tablero nace con 3 columnas: Por hacer, En progreso y Hecho. Quien lo crea queda como Propietario. El nombre es obligatorio y tiene máximo 80 caracteres. | Must | 2 |
| HU-05 | Tableros | Como usuario, quiero ver mis tableros y los que me compartieron para entrar rápido a cualquiera. | La lista separa "Propios" y "Compartidos conmigo". Mientras carga se ven skeletons. | Must | 2 |
| HU-06 | Tableros | Como propietario, quiero invitar a alguien por email para trabajar en equipo. | Solo el propietario puede invitar. El email debe pertenecer a un usuario registrado; si no, aparece un aviso. El invitado ve el tablero en su lista. | Should | 3 |
| HU-07 | Tableros | Como propietario, quiero renombrar o eliminar un tablero para mantener todo ordenado. | Eliminar pide confirmación y borra en cascada columnas y tarjetas. Un miembro que no es propietario recibe 403. | Should | 2 |
| HU-08 | Columnas | Como miembro, quiero agregar, renombrar y reordenar columnas para adaptar el flujo del equipo. | El nuevo orden se guarda y se ve en tiempo real. No se puede eliminar una columna que tenga tarjetas sin confirmarlo. | Should | 3 |
| HU-09 | Tarjetas | Como miembro, quiero crear una tarjeta con título, descripción, fecha límite y prioridad para registrar una tarea. | El título es obligatorio y tiene máximo 120 caracteres. La tarjeta aparece al final de la columna. Una fecha límite vencida se resalta. | Must | 3 |
| HU-10 | Tarjetas | Como miembro, quiero editar y eliminar tarjetas para mantener la información al día. | Se edita en un panel lateral (en el celular, una hoja inferior). Eliminar pide confirmación. | Must | 2 |
| HU-11 | Tarjetas | Como miembro, quiero arrastrar una tarjeta a otra columna o a otra posición para reflejar su avance. | Funciona con mouse, pantalla táctil y teclado. La tarjeta se mueve al instante (actualización optimista) y, si el servidor rechaza el cambio, vuelve a su lugar. La posición se mantiene al recargar. | Must | 5 |
| HU-12 | Tiempo real | Como miembro, quiero ver los cambios de los demás sin recargar para trabajar sobre el estado actual. | Crear, editar, mover y eliminar tarjetas o columnas llega a los demás clientes en menos de 1 s. Quien hizo el cambio no recibe su propio evento repetido. | Must | 5 |
| HU-13 | Tiempo real | Como miembro, quiero ver quién más está en el tablero para saber con quién coordino. | Se muestran los avatares de los conectados y se actualizan al entrar o salir alguien. | Should | 3 |
| HU-14 | Tiempo real | Como miembro, quiero que la app se reconecte sola si se cae la red para no perder cambios. | Se reintenta la conexión automáticamente y aparece un indicador de "Reconectando". Al volver la conexión, el tablero se recarga completo. | Should | 3 |
| HU-15 | Plataforma | Como reclutador, quiero probar la app con un solo clic para verla sin crear una cuenta. | El botón "Probar demo" entra con una cuenta que ya tiene un tablero de ejemplo con tarjetas. | Must | 2 |
| HU-16 | Plataforma | Como usuario, quiero usar la app cómodamente en el celular. | En pantallas de menos de 768 px las columnas se desplazan en horizontal con scroll snap. Los botones miden al menos 44 px. | Must | 3 |

## Arquitectura del sistema

El sistema tiene cuatro piezas en la nube, todas en planes gratuitos: el navegador carga el frontend desde Vercel, el frontend llama a la API en Render y la API guarda los datos en Supabase. GitHub Actions es el único camino para llegar a producción.

> **Diagrama:** Un solo contenedor en Render atiende REST y tiempo real. Versión Mermaid en [diagramas.md](diagramas.md).

Las peticiones REST pasan por un proxy en las Route Handlers de Next.js (`/api/*`), así que el navegador no necesita CORS para ellas. La conexión de SignalR (línea punteada) sí va directo del navegador a Render, porque las funciones de Vercel no mantienen conexiones WebSocket abiertas. Por eso la API habilita CORS solo para el dominio de Vercel.

### Decisiones de arquitectura

| Decisión | Alternativa descartada | Motivo |
| --- | --- | --- |
| SignalR para el tiempo real | Consultar la API cada pocos segundos (polling) | Menos peticiones, latencia menor a 1 s y reconexión automática incluida |
| Escrituras por REST, eventos por SignalR | Escribir a través del hub | Validación, autorización y códigos HTTP en un solo lugar, y endpoints fáciles de probar |
| Monolito modular en un contenedor | Microservicios | Un solo desarrollador y un plan gratuito; las capas permiten separar después si hace falta |
| Renderizado en el cliente | Renderizado en el servidor | El tablero es privado y muy interactivo: no necesita SEO |
| Supabase para PostgreSQL | Postgres de Render | El de Render vence a los 30 días; Supabase es gratuito sin fecha de vencimiento, aunque pausa el proyecto tras una semana sin actividad |

### Estructura del frontend

- `app/`: rutas (`/login`, `/boards`, `/boards/[id]`) y el proxy en `app/api/[...path]/route.ts`.
- `features/`: módulos por dominio (`auth`, `boards`, `cards`), cada uno con sus componentes, hooks y llamadas a la API.
- `lib/realtime/`: la conexión de SignalR, que se une al tablero al abrirlo y aplica los eventos al estado.
- `components/ui/`: componentes base reutilizables.

## Arquitectura .NET

El backend sigue Clean Architecture con cuatro proyectos. Las reglas de negocio viven en Domain y Application, que no saben que existen EF Core, PostgreSQL ni SignalR; por eso se pueden probar sin base de datos ni red.

> **Diagrama:** Todas las dependencias apuntan hacia el dominio. Versión Mermaid en [diagramas.md](diagramas.md).

El punto clave es `IRealtimeNotifier`: el caso de uso `MoveCard` avisa "se movió una tarjeta" sin saber que el aviso viaja por SignalR. La implementación vive en Api, que es la capa que conoce el hub. Es inversión de dependencias aplicada a un caso real, y es un buen ejemplo para explicar en una entrevista.

### Solución

```
FlowBoard.sln
├── src/
│   ├── FlowBoard.Domain/
│   ├── FlowBoard.Application/
│   ├── FlowBoard.Infrastructure/
│   └── FlowBoard.Api/
├── tests/
│   ├── FlowBoard.Domain.Tests/
│   ├── FlowBoard.Application.Tests/
│   └── FlowBoard.Api.IntegrationTests/
├── Dockerfile
├── docker-compose.yml
└── .github/workflows/ci.yml
```

### Patrones y decisiones

| Patrón | Dónde | Por qué |
| --- | --- | --- |
| Handlers simples por caso de uso | Application | Un caso de uso por clase, sin MediatR, que pasó a licencia comercial; la inyección de dependencias nativa alcanza |
| Result pattern | Application | Los errores esperados (no encontrado, sin permiso, conflicto) se devuelven como valores, no como excepciones, y Api los traduce a 404, 403 o 409 |
| Repositorio y Unit of Work | Application (interfaces) e Infrastructure (implementación) | Los casos de uso no dependen de EF Core y se prueban con Moq |
| Concurrencia optimista | Infrastructure | La columna de sistema `xmin` de PostgreSQL funciona como versión de la fila, sin columnas extra |
| Posiciones fraccionarias | Domain | Mover una tarjeta actualiza solo esa fila: su posición es el punto medio entre sus vecinas, sin renumerar la columna |
| Validación con FluentValidation | Application | Las reglas de entrada quedan en un solo lugar y se prueban aparte |

## Modelo de datos

Son cinco tablas en PostgreSQL. `BoardMember` resuelve la relación muchos a muchos entre usuarios y tableros y guarda el rol de cada uno. Cada tarjeta guarda su posición y su versión, que son las dos columnas que hacen posible el tiempo real sin conflictos.

> **Diagrama:** La tarjeta guarda su posición y su versión para moverse sin conflictos. Versión Mermaid en [diagramas.md](diagramas.md).

**Por qué la posición es un número decimal.** Al soltar una tarjeta entre otras dos con posiciones 1000 y 2000, la nueva queda en 1500. Solo cambia una fila, y el evento `CardMoved` lleva un solo valor. Si alguna vez dos posiciones quedan demasiado cerca, se renumera esa columna (1000, 2000, 3000…) en una sola transacción.

**Por qué `xmin`.** PostgreSQL cambia esta columna de sistema cada vez que una fila se actualiza. EF Core la usa como token de concurrencia: si la versión que envía el cliente ya no coincide, la actualización no se aplica y la API responde 409.

### Reglas de integridad

- Eliminar un tablero borra en cascada sus columnas, tarjetas y miembros.
- Eliminar un usuario no borra los tableros de otros: `Card.CreatedById` usa `ON DELETE SET NULL`.
- Índices: `User.Email` (único), `Column(BoardId, Position)`, `Card(ColumnId, Position)` y `BoardMember(UserId)` para listar rápido los tableros de un usuario.
- Todos los identificadores son UUID generados en la aplicación, así el frontend puede crear una tarjeta de forma optimista con su id definitivo.
- Si se implementa HU-03, se agrega la tabla `RefreshToken` (token cifrado con hash, usuario, vencimiento y fecha de revocación).

## Contrato de API y eventos en tiempo real

Todas las escrituras pasan por la API REST, donde se validan y autorizan. El hub de SignalR solo difunde lo que ya se guardó; así la lógica de negocio vive en un único lugar. Todas las rutas, menos las de autenticación y `/health`, requieren `Authorization: Bearer <JWT>`. Los errores se devuelven como ProblemDetails (RFC 9457).

### Endpoints REST

| Método | Ruta | Qué hace | Respuestas |
| --- | --- | --- | --- |
| POST | `/api/auth/register` | Registra un usuario y devuelve el token | 201, 400, 409 |
| POST | `/api/auth/login` | Inicia sesión y devuelve el token | 200, 401 |
| POST | `/api/auth/demo` | Inicia sesión con la cuenta demo | 200 |
| GET | `/api/boards` | Lista los tableros propios y compartidos | 200 |
| POST | `/api/boards` | Crea un tablero con 3 columnas por defecto | 201, 400 |
| GET | `/api/boards/{id}` | Devuelve el tablero completo con columnas y tarjetas | 200, 403, 404 |
| PATCH | `/api/boards/{id}` | Renombra el tablero (solo propietario) | 200, 403 |
| DELETE | `/api/boards/{id}` | Elimina el tablero (solo propietario) | 204, 403 |
| POST | `/api/boards/{id}/members` | Invita a un miembro por email | 201, 403, 404, 409 |
| POST | `/api/boards/{id}/columns` | Crea una columna | 201, 400, 403 |
| PATCH | `/api/columns/{id}` | Renombra o reordena una columna | 200, 403, 409 |
| DELETE | `/api/columns/{id}` | Elimina una columna y sus tarjetas | 204, 403 |
| POST | `/api/columns/{id}/cards` | Crea una tarjeta al final de la columna | 201, 400, 403 |
| PATCH | `/api/cards/{id}` | Edita título, descripción, fecha o prioridad | 200, 400, 403, 409 |
| PUT | `/api/cards/{id}/position` | Mueve la tarjeta: `{ targetColumnId, beforeCardId, afterCardId, version }` | 200, 403, 409 |
| DELETE | `/api/cards/{id}` | Elimina la tarjeta | 204, 403 |
| GET | `/health` | Estado de la API y de la conexión a la base de datos | 200, 503 |

El 409 de las operaciones sobre tarjetas y columnas indica un conflicto de versión: otra persona cambió el mismo elemento primero. El cliente recarga el tablero y muestra un aviso.

### Hub de SignalR: `/hubs/board`

El cliente se conecta enviando el JWT en `access_token`, porque los WebSockets del navegador no permiten cabeceras personalizadas. Cada tablero es un grupo de SignalR (`board:{id}`).

| Dirección | Mensaje | Contenido |
| --- | --- | --- |
| Cliente → servidor | `JoinBoard` | `boardId`. El servidor verifica que el usuario sea miembro antes de unirlo al grupo |
| Cliente → servidor | `LeaveBoard` | `boardId` |
| Servidor → clientes | `CardCreated`, `CardUpdated`, `CardDeleted` | La tarjeta como DTO, o su id si se eliminó |
| Servidor → clientes | `CardMoved` | `cardId`, `columnId`, `position`, `version` |
| Servidor → clientes | `ColumnCreated`, `ColumnUpdated`, `ColumnDeleted` | La columna como DTO, o su id si se eliminó |
| Servidor → clientes | `PresenceChanged` | Lista de usuarios conectados al tablero |
| Servidor → clientes | `BoardDeleted` | `boardId`. El cliente vuelve a la lista de tableros |

Los eventos se envían con `Clients.GroupExcept(...)` para excluir la conexión que hizo el cambio: ella ya lo aplicó de forma optimista.

## Secuencia: mover una tarjeta en tiempo real

Este es el flujo que se ve en la demo. El evento sale hacia los demás clientes solo después de que PostgreSQL confirma el cambio, así que nadie ve un movimiento que luego se deshaga.

> **Diagrama:** El celular ve el cambio solo después de que la base lo confirma. Versión Mermaid en [diagramas.md](diagramas.md).

Los pasos 7 a 9 (en azul) son la ruta de tiempo real: `MoveCardHandler` llama a `IRealtimeNotifier`, y `SignalRNotifier` envía `CardMoved` al grupo del tablero, sin incluir la conexión del portátil. Si la versión no coincide, la base no cambia ninguna fila y el resto del flujo no ocurre.

## Despliegue, Docker y CI/CD

La API se empaqueta en una sola imagen Docker que corre igual en local y en Render. Cada push a `main` que pasa las pruebas se despliega solo. El frontend se despliega en Vercel con su integración de Git, y cada pull request recibe una URL de vista previa.

### Imagen Docker de la API

- **Multi-stage:** una etapa compila y publica con la imagen del SDK de .NET 10, y la etapa final copia solo lo publicado sobre la imagen de runtime de ASP.NET, que es mucho más liviana.
- **Usuario sin privilegios:** el contenedor no corre como root.
- **Puerto desde el entorno:** la API escucha en el puerto que define Render en la variable `PORT`.
- **`.dockerignore`:** deja fuera `bin/`, `obj/`, los tests y los secretos.

### Entorno local

`docker compose up` levanta la API y un PostgreSQL local con datos de ejemplo. El frontend corre con `npm run dev` y apunta a `http://localhost:8080`. Así cualquier persona puede clonar el repositorio y tener todo funcionando con dos comandos.

### Pipeline (GitHub Actions)

1. Push o pull request a `main`.
2. Restaurar, compilar y verificar el formato (`dotnet format --verify-no-changes`).
3. Pruebas unitarias y de integración (la integración levanta PostgreSQL con Testcontainers).
4. Construir la imagen Docker para confirmar que el Dockerfile funciona.
5. Solo en `main`: aplicar migraciones a Supabase con un *migration bundle* de EF Core.
6. Solo en `main`: llamar al *deploy hook* de Render, que construye y publica la nueva versión.
7. Render espera a que `/health` responda 200 antes de enviar tráfico a la nueva versión.

El frontend tiene su propio workflow con lint, verificación de tipos y pruebas con Vitest. Vercel despliega solo si ese workflow pasa.

### Variables de entorno

| Variable | Dónde | Para qué |
| --- | --- | --- |
| `ConnectionStrings__Default` | Render, GitHub Actions | Cadena de conexión al Session pooler de Supabase |
| `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience` | Render | Firma y validación de los tokens |
| `Cors__AllowedOrigins` | Render | Dominio de producción de Vercel y `http://localhost:3000` |
| `RENDER_DEPLOY_HOOK` | GitHub Actions (secret) | Disparar el despliegue |
| `API_URL` | Vercel | URL de la API para el proxy de Next.js |
| `NEXT_PUBLIC_HUB_URL` | Vercel | URL pública del hub de SignalR |

### Flujo de trabajo en Git

GitHub Flow: una rama por historia (`feat/hu-11-mover-tarjeta`), un pull request con el pipeline en verde y merge a `main`. Los commits siguen Conventional Commits (`feat:`, `fix:`, `test:`, `chore:`). La rama `main` está protegida y no acepta push directo.

## Estrategia de pruebas y calidad

Las pruebas siguen la pirámide: muchas unitarias rápidas, menos de integración y un solo flujo de punta a punta, que es justo el de la demo. La meta es una cobertura de al menos 70 % en la capa Application.

| Nivel | Qué se prueba | Herramientas | Ejemplo |
| --- | --- | --- | --- |
| Unitarias de dominio | Reglas de las entidades, sin infraestructura | xUnit, FluentAssertions | Al mover una tarjeta entre otras dos, su posición queda entre las de ellas |
| Unitarias de aplicación | Casos de uso con dependencias simuladas | xUnit, Moq | Un usuario que no es miembro recibe Forbidden al mover una tarjeta, y no se envía ningún evento |
| Integración de API | Endpoints reales contra PostgreSQL real | WebApplicationFactory, Testcontainers | PUT con una versión vieja devuelve 409 |
| Integración de tiempo real | Que el evento llegue a otro cliente | Cliente de SignalR para .NET | Dos conexiones en el mismo tablero: una mueve la tarjeta y la otra recibe `CardMoved` |
| Componentes del frontend | Renderizado e interacción | Vitest, Testing Library | La tarjeta muestra la fecha vencida en rojo |
| Punta a punta | El flujo de la demo | Playwright | Dos navegadores en el mismo tablero: se mueve una tarjeta en uno y aparece en el otro |

### Calidad del código

- Backend: tipos que aceptan null activados, advertencias tratadas como errores y `dotnet format` en el pipeline.
- Frontend: TypeScript en modo estricto, ESLint y Prettier.
- Revisión con un pull request por historia, aunque el equipo sea de una persona: deja un historial que se puede mostrar.

### Definición de terminado

Una historia está terminada cuando:

- [ ] Cumple todos sus criterios de aceptación.
- [ ] Tiene pruebas y el pipeline está en verde.
- [ ] Funciona en el portátil y en el celular.
- [ ] Está desplegada en producción (Render y Vercel).
- [ ] El README está actualizado si cambió algo de la configuración.

## Plan de trabajo y guion de la demo

El backend va primero y queda desplegado el lunes, para que cualquier problema con Render o Supabase aparezca con tiempo. Si el martes en la noche vas atrasado, se recortan las historias Should y se entrega solo el MVP (las 10 Must).

> **Diagrama:** Cinco días: backend primero y todo en producción desde el lunes. Versión Mermaid en [diagramas.md](diagramas.md).

### Guion de la demo (unos 2 minutos)

1. **Presentación (15 s):** "Soy Juan Sebastián, desarrollador full stack con experiencia en .NET en banca, seguros y comercio exterior. Construí un Kanban en tiempo real de punta a punta."
2. **El efecto (30 s):** con el tablero abierto en el portátil y en el celular, mueve una tarjeta en el portátil y muestra cómo aparece en el celular. Luego crea una tarjeta desde el celular.
3. **El conflicto (20 s):** edita la misma tarjeta en los dos dispositivos y muestra el aviso del 409. Demuestra que pensaste en la concurrencia.
4. **La arquitectura (30 s):** muestra el diagrama de contenedores y el de Clean Architecture. Menciona `IRealtimeNotifier` como ejemplo de inversión de dependencias.
5. **La ingeniería (15 s):** muestra el pipeline de GitHub Actions en verde, las pruebas y la imagen Docker.
6. **Cierre (10 s):** entrega el QR, que lleva al portafolio con la demo, el repositorio y tu CV.

### Checklist del jueves

- [ ] Abrir la API 5 minutos antes de llegar y cada cierto tiempo durante la feria.
- [ ] Entrar a Supabase y confirmar que el proyecto está activo.
- [ ] Sesión de la cuenta demo abierta en el portátil y en el celular.
- [ ] Restablecer el tablero demo a su estado inicial.
- [ ] Plan B sin internet: un video de 30 segundos de la demo guardado en los dos dispositivos.
- [ ] Portátil y celular cargados, con cargador y datos móviles.
- [ ] QR impreso o en tarjetas.
