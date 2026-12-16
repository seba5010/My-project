# Datasets de personalidades (D19)

Coloca aquí únicamente los archivos `.json` preparados manualmente por el propietario, uno por personaje. El campo `id` debe coincidir con `CharacterSO.characterID`.

El formato completo y un ejemplo ficticio están en `Assets/_Projet/Documentation/PlanLanzamiento/FORMATO_PERSONALIDADES.md`.

Reglas:

- No inventar frases, gustos ni personalidades de personas reales.
- Incorporar solo material filtrado de amigos que aceptaron participar; no copiar chats completos ni datos privados.
- UTF-8, un objeto JSON por archivo. Los contextos ausentes usan la frase genérica actual del juego.
- Esta carpeta no incluye datasets de ejemplo: el ejemplo documental no se carga en runtime.
- `PersonalityDatabase` lee los JSON, no los modifica. Un archivo inválido se omite con un warning.
