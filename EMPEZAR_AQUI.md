# Empezar aquí

Guía para arrancar FlowBoard con Claude Code. Puedes borrar este archivo cuando el proyecto esté andando.

## 1. Instala lo necesario (una sola vez)

| Herramienta | Para qué | Verificar |
| --- | --- | --- |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | Backend | `dotnet --version` |
| [Node.js LTS](https://nodejs.org) | Frontend | `node -v` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | PostgreSQL local e imagen de la API | `docker --version` |
| [Git](https://git-scm.com) | Control de versiones | `git --version` |
| [Claude Code](https://docs.claude.com/en/docs/claude-code/overview) | El agente que escribe el código | `claude --version` |

Para instalar Claude Code, sigue la página oficial de arriba. Al ejecutar `claude` por primera vez, inicia sesión con tu cuenta de Claude.

## 2. Crea el repositorio

1. En GitHub, crea un repositorio vacío llamado `flowboard`, sin README.
2. Descomprime este kit, abre una terminal en la carpeta `flowboard` y ejecuta:

```bash
git init
git add .
git commit -m "docs: engineering kit for FlowBoard"
git branch -M main
git remote add origin https://github.com/TU-USUARIO/flowboard.git
git push -u origin main
```

## 3. Abre Claude Code

```bash
claude
```

Claude Code lee `CLAUDE.md` automáticamente. Para confirmar que tiene el contexto, pregúntale:

```
Resume en 5 líneas qué es este proyecto, su arquitectura y qué historias son Must.
```

## 4. Sigue los prompts

Abre `docs/PROMPTS.md`:

- **Si la feria es mañana:** usa el "Modo exprés" (E1 → E2 → E3) y ten listo el "Plan B sin despliegue".
- **Si hay tiempo:** sigue el "Plan completo" por fases.

Comandos incluidos en `.claude/commands/`:

| Comando | Qué hace |
| --- | --- |
| `/historia HU-11` | Implementa una historia con sus pruebas y verifica cada criterio de aceptación |
| `/verificar` | Compila, prueba y revisa todo el backend y el frontend |
| `/demo-lista <url-web> <url-api>` | Revisa que la demo esté lista para mostrarla |

## 5. Cuentas en la nube (para el despliegue)

Crea las cuentas antes de la fase de despliegue (E3 o Fase 4). Todas tienen plan gratuito:

- **Supabase:** crea un proyecto y copia la cadena de conexión del **Session pooler** (Connect → Session pooler).
- **Render:** New → Web Service → conecta el repositorio, Runtime **Docker**, Root Directory `api`, Health Check Path `/health`.
- **Vercel:** Add New → Project → importa el repositorio, Root Directory `web`.

Las variables de entorno de cada servicio están en `docs/ingenieria.md`, en la sección "Variables de entorno". Claude Code las deja también en el README durante el despliegue.

## Antes de la feria

- Entra a la API unos minutos antes para despertarla (el plan gratuito de Render se duerme).
- Entra a Supabase y confirma que el proyecto no esté pausado.
- Ten un video corto de la demo en el portátil y en el celular, por si no hay internet.

## Qué hay en este kit

```
CLAUDE.md                     Contexto y reglas que Claude Code lee en cada sesión
README.md                     README público del repositorio
EMPEZAR_AQUI.md               Esta guía
docs/ingenieria.md            Documento de ingeniería completo
docs/diagramas.md             Los 6 diagramas en Mermaid
docs/PROMPTS.md               Prompts en orden: modo exprés y plan completo
.claude/commands/             Comandos /historia, /verificar y /demo-lista
.claude/settings.json         Permisos para dotnet, npm, docker y git
.gitignore                    Ignora builds, dependencias y secretos
```
