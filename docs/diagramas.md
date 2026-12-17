# Diagramas de FlowBoard

Versiones en Mermaid de los diagramas de `ingenieria.md`. GitHub las muestra como imágenes y Claude Code las puede leer como texto.

## 1. Casos de uso

```mermaid
flowchart LR
    Visitante(["👤 Visitante"])
    Usuario(["👤 Usuario registrado"])
    Propietario(["👤 Propietario"])
    Hub[["Hub SignalR<br/>(actor secundario)"]]

    subgraph FlowBoard["Sistema FlowBoard"]
        CU01(["CU-01 Registrarse"])
        CU02(["CU-02 Iniciar sesión"])
        CU03(["CU-03 Probar demo"])
        CU04(["CU-04 Crear tablero"])
        CU05(["CU-05 Ver tableros"])
        CU06(["CU-06 Gestionar columnas"])
        CU07(["CU-07 Gestionar tarjetas"])
        CU08(["CU-08 Mover tarjeta"])
        CU09(["CU-09 Difundir cambio en tiempo real"])
        CU10(["CU-10 Ver quién está conectado"])
        CU11(["CU-11 Invitar miembro"])
        CU12(["CU-12 Renombrar o eliminar tablero"])
    end

    Visitante --- CU01 & CU02 & CU03
    Usuario --- CU04 & CU05 & CU06 & CU07 & CU08 & CU10
    Propietario --- CU11 & CU12
    Propietario -. hereda de .-> Usuario
    CU06 & CU07 & CU08 -. «include» .-> CU09
    CU09 --- Hub
    CU10 --- Hub
```

## 2. Arquitectura del sistema

Un solo contenedor en Render atiende REST y tiempo real.

```mermaid
flowchart LR
    B["Navegador<br/>portátil y celular<br/>React + dnd-kit + Motion"]
    V["Vercel<br/>Next.js App Router<br/>render en el cliente<br/>proxy REST en /api"]
    R["Render · Docker<br/>API REST .NET 10<br/>Hub SignalR<br/>EF Core + Npgsql"]
    S[("Supabase<br/>PostgreSQL<br/>Session pooler")]
    G["GitHub Actions<br/>compila, prueba, imagen Docker<br/>en main: migra y despliega"]

    B -- HTTPS --> V
    V -- REST --> R
    R -- SQL --> S
    B <-. "WebSocket (SignalR) directo, JWT en access_token" .-> R
    G -- integración con Git --> V
    G -- deploy hook --> R
    G -- migraciones --> S
```

## 3. Arquitectura .NET (Clean Architecture)

Todas las dependencias apuntan hacia el dominio. Cada flecha se lee "depende de".

```mermaid
flowchart TB
    Api["<b>FlowBoard.Api</b> · presentación y composición<br/>Endpoints REST y BoardHub · middleware ProblemDetails, JWT, CORS, /health<br/>SignalRNotifier implementa IRealtimeNotifier<br/>Program.cs registra las dependencias"]
    App["<b>FlowBoard.Application</b> · casos de uso<br/>Handlers: CreateBoard, MoveCard, InviteMember…<br/>Interfaces: IBoardRepository, IUnitOfWork,<br/>IRealtimeNotifier, ITokenService, IPasswordHasher<br/>DTOs, FluentValidation, Result"]
    Infra["<b>FlowBoard.Infrastructure</b> · detalles<br/>AppDbContext (EF Core + Npgsql)<br/>Repositorios, Unit of Work, migraciones<br/>BcryptPasswordHasher, JwtTokenService<br/>Datos semilla de la cuenta demo"]
    Dom["<b>FlowBoard.Domain</b> · núcleo sin dependencias<br/>User, Board, BoardMember, Column, Card<br/>BoardRole, CardPriority<br/>Reglas: posición, títulos, permisos por rol"]

    Api --> App
    Api --> Infra
    Infra -- implementa sus interfaces --> App
    App --> Dom
    Infra --> Dom
```

## 4. Modelo de datos

```mermaid
erDiagram
    USER ||--o{ BOARD_MEMBER : "pertenece"
    BOARD ||--o{ BOARD_MEMBER : "tiene"
    USER ||--o{ BOARD : "es propietario de"
    BOARD ||--o{ COLUMN : "contiene"
    COLUMN ||--o{ CARD : "contiene"
    USER |o--o{ CARD : "creó"

    USER {
        uuid Id PK
        varchar Name "80"
        varchar Email UK "254"
        text PasswordHash
        timestamptz CreatedAt
    }
    BOARD_MEMBER {
        uuid BoardId PK,FK
        uuid UserId PK,FK
        smallint Role "Owner, Member"
        timestamptz JoinedAt
    }
    BOARD {
        uuid Id PK
        varchar Name "80"
        uuid OwnerId FK
        timestamptz CreatedAt
    }
    COLUMN {
        uuid Id PK
        uuid BoardId FK
        varchar Name "50"
        double Position
        xid xmin "versión de la fila"
    }
    CARD {
        uuid Id PK
        uuid ColumnId FK
        varchar Title "120"
        text Description "nullable"
        date DueDate "nullable"
        smallint Priority
        double Position
        uuid CreatedById FK "nullable"
        timestamptz UpdatedAt
        xid xmin "versión de la fila"
    }
```

## 5. Secuencia: mover una tarjeta en tiempo real

El celular ve el cambio solo después de que la base lo confirma.

```mermaid
sequenceDiagram
    participant P as Portátil (Next.js)
    participant A as API REST (Render)
    participant D as PostgreSQL (Supabase)
    participant H as BoardHub (Render)
    participant C as Celular (Next.js)

    P->>P: 1. Mueve la tarjeta (optimista)
    P->>A: 2. PUT /api/cards/{id}/position + versión
    A->>A: 3. Valida JWT, membresía y posición
    A->>D: 4. UPDATE ... WHERE xmin = versión
    alt la versión coincide
        D-->>A: 5. 1 fila actualizada
        A-->>P: 6. 200 OK + nueva versión
        A->>H: 7. CardMoved al grupo board:{id} (sin la conexión del portátil)
        H->>C: 8. CardMoved
        C->>C: 9. Anima la tarjeta
    else la versión no coincide
        D-->>A: 0 filas
        A-->>P: 409 Conflict
        P->>P: Recarga el tablero; no se emite evento
    end
```

## 6. Plan de trabajo

```mermaid
gantt
    title Plan hasta la feria
    dateFormat YYYY-MM-DD
    axisFormat %a %d
    section Backend
    Backend y API REST           :b1, 2026-12-12, 2d
    Tiempo real y nube           :b2, after b1, 1d
    Gate API en producción       :milestone, after b2, 0d
    section Frontend
    Frontend                     :f1, after b2, 1d
    Pulido y material de feria   :f2, after f1, 1d
    Gate código congelado        :milestone, after f2, 0d
    section Feria
    Feria de empleo              :crit, 2026-12-17, 1d
```
