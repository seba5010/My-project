# Plan narrativo y técnico V8 — Conversaciones vivas para Villa del Chef

## Estado y procedencia

Esta edición **NO modifica GitHub ni compila el proyecto**. Basada en el ZIP V7 corregido por remitente (no en la versión antigua de identidades) y en el código del commit `bb08a0acac0396021afa482e974d2dbd60b8f2a1`. Se conserva sin modificaciones el V7 original en `06_REFERENCIAS/`.

- 23 personajes con perfil V7; 36 `CharacterSO` existentes, los otros 13 deben usar fallback.
- 6.900 diálogos V7 inalterados + 690 líneas V8 nuevas (30 por personaje) = **7.590 líneas**.
- 14 escenarios nuevos por perfil: 6 momentos de cliente solo; 8 temas con turnos de varios actores, tres variantes por tema (apertura/respuesta/cierre).
- 16 plantillas parametrizadas: 2 o 3 participantes por tema; grupo 3 o 4; hasta 3 turnos por escena.
- 186 escenas **de muestra** (48 multiactor + 138 solitarias), 282 turnos referenciados a las líneas V8; no son eventos que se deban instanciar todos en runtime.
- Todos los diálogos V8 son **nuevas líneas ficticias inspiradas en rasgos estilísticos**. No son transcripciones literales de WhatsApp. Revisar editoralmente antes de publicar.

## Integración con Unity 6000.6.2f1

### 1. Catalogación y separación de responsabilidades

`CharacterSO` es identidad/cosmética; **nunca** duplicar `CharacterSO`, sprites, ni su GUID. Añadir un banco narrativo independiente (prototipo `04_UNITY/V8ConversationBank.cs`) en `Assets/_Projet/Scripts/Narrative/V8/`. Importar solamente el contenido de `04_UNITY/Assets/_Projet/` a la ruta equivalente del juego. El runtime usa **30 líneas nuevas por personaje**, no copia 7.590 frases completas en cada escena: las 6.900 originales quedan en el catálogo maestro para futura adaptación controlada.

`V8DialogueContext` debe construirse usando datos verificados desde los sistemas existentes: ID del personaje real, quién es protagonista, ayudante actual, `EventKey`, `Topic`, `Location`, `PartySize`, sesión del pedido o grupo, proximidad y desbloqueos. **No** derivar estos campos de un texto generado ni asignarlos a true por defecto. El motor devuelve `false` ante errores; usar el sistema actual como alternativa.

### 2. Cliente solo

En `CustomerController.Setup(behaviorData, friendAppearance, ..., asParty: false)` y la rutina individual, usar `characterAppearance.characterID` para identidad real. Para los seis momentos V8 (`solo_arrival`, `solo_order`, `solo_wait`, `solo_served`, `solo_farewell`, `solo_idle`), disparar solo tras **evento realmente confirmado**.

`solo_wait` usa el cruce de razón de paciencia `<= 0.60f`, nunca un cronómetro de 60 segundos. Evitar repetir el evento de forma permanente. Preservar `CustomerOrderDialoguePresenter` y sus prioridades: episodio/historia > línea V8 eligible > arquetipo/genérica de respaldo. Prohibido interrumpir diálogo de misión o mostrar burbuja de orden falso.

### 3. Parejas y grupos de comensales

El repositorio **ya contiene** `CustomerPartyController` con `members`, `targetTable`, `assignedChairs`, `isSeated`, `dishesServedCount`, `hasFinishedEating`, `NotifyMemberServed()`; `CustomerController` expone `isParty` y `partyController`. `Table` mantiene `currentParty` y reserva de sillas.

**No hacer una segunda reserva de mesa.** El coordinador narrativo se activa cuando `targetTable.currentParty == party`, todos los hablantes siguen en `party.members`, existen sillas suficientes, no se abandonó la escena y se cumple el estado del evento. Para `party_served` confirmar `NotifyMemberServed` / `dishesServedCount` y la comida del hablante; si aún no todos fueron servidos, hablar solo los que fueron servidos o posponer diálogo grupal completo. Grupo de cuatro: cuatro sentados, **máximo tres voces por secuencia**.

Observación crítica: `CustomerController` actualmente suprime `TryPresentContextualDialogue` de clientes del grupo con `!isParty` en varios momentos. Integrar V8 por un puente de `CustomerPartyController` hacia un `ConversationCoordinator`, **no** activar indiscriminadamente la ruta individual para todas las personas del grupo. Mantener intacto el cobro consolidado y la propina grupal existente.

### 4. Conversaciones ambientales de plaza

Los temas `plaza`, `ambient`, `festival` requieren 2 o 3 NPC físicamente próximos (máximo 3 turnos), visibles y sin diálogo de misión activo. Revisar distancia, cámara, reloj, pausas, cooldown, build mode y estado de evento estacional. Las conversaciones ficticias no implican que las personas reales sean amigas; elegir combinaciones por estado del juego, sin declarar vínculos fuera del juego.

No instanciar un NPC nuevo si el personaje es el jugador activo o ayudante ya representado en escena. Si un actor se aleja o se abre misión, cancelar la secuencia y no dejar una burbuja flotante.

### 5. Misiones, progresión, actitud y personalidad

`NPCConversationDialogueUI.OpenForNPC` da prioridad a misión activa y oferta de misión; **preservar ese orden**. `DialogueManager.GetDialogueForCharacter` puede sustituir el saludo por `GetAttitudeLine`, por lo que V8 debe usar su propia línea contextual **sin reescribirla** mediante modificadores; la actitud/relación se usa para filtrar qué línea elegir, no para borrar sus modismos.

`QuestManager` gestiona relación de comerciantes 0–10, no convertir automáticamente ese diccionario en amistad de todo NPC. Si se añade amistad universal, crear esquema separado, migración de guardado y UI de relación, con límites de cambios por día. En Nico conservar `quest_nico_tres_fragmentos` y puerta de nivel 12; **ningún diálogo da fragmentos, XP, monedas o aceptación de misión.**

### 6. Turnos, repetición y móviles

El coordinador controla cola y prioridad `historia/misión > servicio crítico > grupo sentado > ambiente`. Una sola conversación activa por mesa; una burbuja a la vez. Intervalo 0.5–1 s entre turnos, duración proporcional a texto; máximo ~2 líneas visibles por burbuja, opción de acelerar/pasar. Detener en escena descargada, cliente ausente, menú, teléfono o build mode. Repetición: impedir misma combinación sesión/tema/hablantes; enfriar ambiente por personaje y por pareja; reset por día o sesión según evento. Evitar Update() por 7.590 frases.

UI: usar textos **oscuros sobre fondos claros**, evitar letras blancas o pálidas, escala para teléfonos y notches, nunca mostrar textos fuera del recuadro; botones de avanzar, omitir y salir accesibles por toque. Retratos de `CharacterSO.GetPreviewSprite` si existe y fallback de `NPCSO` para comerciantes. No permitir el panel de diálogo sobre interfaces de construcción.

### 7. Guardado/migraciones

`SaveData` existe como clase parcial con `ISerializationCallbackReceiver` y el juego ya serializa diccionarios mediante listas porque `JsonUtility` ignora `Dictionary<,>`. Guardar solo estados breves (`socialRelationshipStates`, `dialogueSessionMarkers`, `lastTalkDay`), NO persistir 7.590 frases ni ScriptableObjects. Incrementar `saveVersion` mediante migración explícita tras verificar todas las rutas existentes en `SaveManager`; guardado antiguo debe cargar con valores por defecto, preservar quests/relaciones existentes y crear backups.

`V8ConversationBank` conserva tokens recientes **solo en memoria**, de manera acotada. Para eventos permanentes guardar un conjunto pequeño de IDs narrativos seguros o flags; no guardar cada burbuja. No mezclar identidades `seba`/`sebas`, `diego_serena`/`diego_vallenar`.

### 8. Carga / empaquetado

Importar únicamente el prototipo y las 23 fichas JSON pequeñas desde `04_UNITY/Assets/_Projet/Resources/NarrativeV8/Profiles/`. Mantener el catálogo histórico en carpeta externa o Editor, no copiar por error las 6.900 frases de golpe a `Resources`. `Resources.Load<TextAsset>("NarrativeV8/Profiles/<id>")` carga perezosamente. Más adelante considerar Addressables cuando escalen los NPC, **sin añadir paquetes ahora**.

### 9. QA bloqueante

- Comparación exacta de V7 (300 originales por perfil) y 690 textos nuevos; IDs únicos.
- Separación total de personajes, especialmente cuatro alias confirmados y NPC `seba` si no es personaje controlado.
- Bastián dice «señor» solamente a Seba; en escenas con desconocidos conserva risas pero evita atribución de tratamiento.
- Camilo sin «uwu» nuevo; preservar voces V7 de Jorge, Belial y Zack.
- No mostrar `served` antes de entrega, `party_waiting` sin pedido, `festival` fuera de fecha, `party_seated` sin mesa/sillas, plaza sin proximidad, ni Nico antes de requisitos.
- Probar 1/2/3/4 comensales, mesa llena, grupo que abandona, uno servido y otros no, cancelación, cambio de escena, pausa, reentrada, guardado/carga y móvil.
- Regresión: `RestaurantServicePartyEditModeTests`, `CustomerOrderDialoguePresenterEditModeTests`, `QuestAndDialogueEditModeTests`, `SaveDictionarySerializationTests`, `SocialCastIntegrationTest`, y tests nuevos.
- Build de editor sin errores; `BuildAndroid.BuildDevelopmentFromBatch`, verificar APK instalado en dispositivo, logs, FPS, RAM y UI.

**Sin Unity instalado aquí, este ZIP está validado a nivel de datos y diseñado como prototipo, NO certificado como compilado.** Si aparece error en editor, hacer rollback del parche, no tocar scripts de compras ni misiones durante solución.
