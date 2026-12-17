---
description: Implementa una historia de usuario de docs/ingenieria.md de punta a punta
argument-hint: HU-XX
---

Implementa la historia $ARGUMENTS.

1. Busca $ARGUMENTS en la tabla "Historias de usuario" de `docs/ingenieria.md` y lee su historia, sus criterios de aceptación y su épica. Revisa también los requisitos, los casos de uso de la tabla "Trazabilidad" y los endpoints o eventos de SignalR relacionados.
2. Antes de escribir código, lista en 5 líneas o menos qué vas a cambiar en cada capa (Domain, Application, Infrastructure, Api, web) y qué pruebas vas a escribir.
3. Implementa respetando las reglas de arquitectura de `CLAUDE.md`. Si la historia necesita una migración, créala.
4. Escribe las pruebas: unitarias para las reglas y los handlers, y de integración si se agrega o cambia un endpoint.
5. Ejecuta `dotnet build`, `dotnet test` y, si tocaste `web`, `npm run lint`, `npm run typecheck` y `npm test`. Corrige hasta que todo pase.
6. Comprueba cada criterio de aceptación uno por uno y marca ✅ o ❌ con la evidencia (prueba, comando o captura).
7. Termina con un resumen de 3 o 4 líneas y el mensaje de commit propuesto en Conventional Commits con la historia entre paréntesis.
