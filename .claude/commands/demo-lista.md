---
description: Revisa que todo esté listo para mostrar la demo en la feria
argument-hint: "[URL de la web en Vercel] [URL de la API en Render]"
---

Prepárame para la demo. URLs de producción (si las di): $ARGUMENTS

1. Si hay URLs, llama a `<API>/health` y a la página de login de la web, y reporta el estado y el tiempo de respuesta. Si la API tarda, avísame que está en arranque en frío y vuelve a intentar.
2. Verifica que el usuario demo y el tablero de ejemplo existan y tengan tarjetas. Si no, dime cómo restablecerlos.
3. Revisa que el tablero se vea bien en 390 × 844 (celular) y 1440 × 900 (portátil). Si Playwright está disponible, toma capturas de ambos y guárdalas en `docs/capturas/`.
4. Crea o actualiza `scripts/reset-demo` (sh y ps1) para dejar el tablero demo en su estado inicial.
5. Repasa el "Guion de la demo" y el "Checklist del jueves" de `docs/ingenieria.md` y dime qué puntos están cubiertos y cuáles me tocan a mí.
