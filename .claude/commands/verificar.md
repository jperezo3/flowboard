---
description: Ejecuta todas las verificaciones del backend y del frontend y reporta el estado
---

Verifica el estado completo del proyecto sin cambiar el diseño:

1. Backend (`api/`): `dotnet build`, `dotnet format --verify-no-changes` y `dotnet test`.
2. Frontend (`web/`): `npm run lint`, `npm run typecheck`, `npm test` y `npm run build`.
3. Docker: `docker build ./api` para confirmar que la imagen se construye.
4. Revisa que no haya secretos en archivos versionados (cadenas de conexión, claves JWT, tokens).

Corrige los errores que encuentres. Si un arreglo exige cambiar la arquitectura o un contrato de la API, detente y pregúntame.

Termina con una tabla: verificación, resultado y qué se corrigió.
