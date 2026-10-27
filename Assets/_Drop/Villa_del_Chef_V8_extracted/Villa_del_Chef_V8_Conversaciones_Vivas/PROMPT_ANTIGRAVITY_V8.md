# PROMPT PARA ANTIGRAVITY / OPENCODE — Villa del Chef V8

Trabaja sobre `https://github.com/seba5010/My-project`, rama de trabajo `feature/npc-voice-v8`, sin push automático. Lee primero el commit actual y compara el plan con el proyecto vigente. Usa `PLAN_V8_INTEGRACION.md`, `02_CONVERSACIONES_NUEVAS/V8_ESCENAS_MULTITURNO.json` y el prototipo en `04_UNITY`. Fuente de identidad y frases V7: catálogo completo 7.590; NO reescribas sus 6.900 entradas iniciales.

OBJETIVO: conversaciones con personalidad auténtica de 23 NPC, clientes que vienen solos, de a dos o en grupos 3/4, y NPC ambientados en la plaza. Toda acción del juego debe venir de eventos reales, no de frases; ningún diálogo acepta misiones, compra cosas, manipula XP o libera recetas por sí mismo.

PLAN DE EJECUCIÓN POR COMMITS:
1. Instalar solo `V8ConversationBank.cs` y 23 JSON de importación pequeños bajo `Resources/NarrativeV8/Profiles`, sin sobrescribir `CharacterSO`, `NPCSO`, `DialogueManager`, `CustomerOrderDialoguePresenter` ni assets `.meta` existentes. Verificar Unity 6000.6.2f1. Agregar tests de gate y validación.
2. Implementar `V8ConversationCoordinator` desacoplado con cola UI, cooldown, exclusión de protagonista/ayudante, cancela por desaparición/pausa/diálogo de misión, y fallback al texto existente cuando `TryCompose` retorna false. Una burbuja a la vez, ~0.5–1 segundo entre turnos, sin Update() por línea.
3. Clientes solos: usar `CustomerController.characterAppearance.characterID`, eventos reales Arrival/Order/WaitingSoft/Served/Farewell/Idle, sin generar pedido extra. `solo_wait` es razón de paciencia 0.6, NO 60 segundos.
4. Parejas/grupos: enlazar `CustomerPartyController.members`, `targetTable`, `isSeated`, `dishesServedCount` y `Table.currentParty`; respetar reserva física y `partyController`. Para grupo servido, verificar de verdad el estado de cada invitado que habla o posponer hasta que todos hayan sido servidos. No tocar propina +25% ni cobro, mesas, limpieza, tickets y colas.
5. Plaza/feriados: solo NPC próximos y visibles; no inventar eventos activos. No mezclar `seba`/`sebas`, `diego_serena`/`diego_vallenar`. Alias confirmados: Diego Rojas = diego_serena, Benja Inacap T = benja_bacaba. Las escenas ejemplos son ficticias, no relaciones entre personas reales.
6. Amistad/memoria opcional tras QA: esquema separado de relación 0–10 de comerciantes; solo guardar flags/eventos, con serialización segura y migración. No sobreescribir diálogos con saludos de actitud; conservar muletillas por remitente. Nico: misión de fragmentos requiere nivel 12 y quest aceptada.
7. QA: `python 05_QA/validar_v8.py`, Unity Test Runner EditMode + PlayMode, regresiones de clientes grupales, pedidos, QuestManager/DialogueManager/SaveManager, android Development APK en dispositivo. UI contraste alto, **texto oscuro**, panel móvil responsivo, animaciones sin oclusión. Marcar revisión editorial requerida, solicitar consentimiento antes de publicación de personajes basados en personas reales.

CRITERIO DE ACEPTACIÓN: 0 errores de compilación; ninguna regresión en economía, misiones, restaurante, tablas, grupos, memoria o identidades. Los diálogos solo aparecen si el sistema propietario valida evento/contexto. Cuando no existe perfil o hay fallo, se mantiene el comportamiento antiguo. Cada commit debe listar scripts afectados, resultados de tests, riesgos y rollback.

NO DECLARAR ÉXITO DEL BUILD SIN EJECUTAR UNITY REALMENTE; no afirmar push, instalación ni pruebas no realizadas.
