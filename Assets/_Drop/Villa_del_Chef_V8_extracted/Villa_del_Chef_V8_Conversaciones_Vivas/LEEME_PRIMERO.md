# Villa del Chef V8 — Conversaciones Vivas

Paquete complementario del archivo **V7 Labia propia por remitente**: mantiene sus 6.900 diálogos exactamente; agrega **690 diálogos nuevos** (23 personajes × 30), **16 plantillas para conversaciones 2–4 personas** y **186 escenas de referencia** (48 multiactor, 138 clientes solos). El universo tiene 36 `CharacterSO`, pero solo 23 tienen perfil V8: los demás conservan fallback del juego.

## ¿Dónde está cada cosa?

- `01_CATALOGO_COMPLETO/`: base V8 completa en JSON/CSV, perfiles originales+líneas añadidas.
- `02_CONVERSACIONES_NUEVAS/`: CSV/JSON de las 690 líneas nuevas; plantillas y escenas referenciadas por `dialogue_id`; escenas legibles en CSV y ejemplos MD.
- `03_PERFILES_AMPLIADOS/`: 23 perfiles independientes con 330 diálogos cada uno + biblia de voces.
- `04_UNITY/`: prototipo `V8ConversationBank.cs`, tests NUnit **sin modificar el repo** y carpeta lista para copiar en Unity con 23 fichas reducidas de 30 líneas nuevas.
- `05_QA/`: auditoría y ejecutable `python validar_v8.py`.
- `06_REFERENCIAS/`: copia íntegra y sin alteración del ZIP V7 y confirmaciones de identidad.
- `PLAN_V8_INTEGRACION.md`: integración, áreas grises, prioridades, guardado, mesas, eventos y pruebas.
- `PROMPT_ANTIGRAVITY_V8.md`: instrucciones de implementación incremental.

## Advertencias

- **No es un parche automático**: el código C# es un selector prototipo que compone turnos después de que el sistema original confirme el evento. Aún faltan conectar el coordinador/UI, hooks reales, save y pruebas dentro del editor.
- Nunca copiar por error el catálogo 7.590 completo y también las 23 fichas completas a `Resources`; usar **solamente** la subcarpeta `04_UNITY/Assets/` para el runtime inicial.
- Las escenas tienen protagonistas ficticios mezclados para probar el motor. No afirman relaciones reales entre las personas de los chats.
- Los mensajes originales de WhatsApp **NO** están dentro del ZIP V8. Las líneas nuevas son ficción redactada para el videojuego, marcadas `editorial_review_required = true`.
- Ninguna frase entrega monedas, acepta quests, marca recetas ni reserva mesas: `narrative_effect = flavor_only`.
- La protección de Bastián «señor» referida a Seba se aplica por controlador; Camilo no recibe `uwu`; mantener la voz de Belial, Jorge y Zack.
- **Sin certificación Unity/Android**. Validar datos en Python, compilar en Unity 6000.6.2f1 y probar APK Android antes de producción. No subir a GitHub sin revisión.
