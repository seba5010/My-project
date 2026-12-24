# Auditoría de Solo Lectura — Contactos del Teléfono / Mensajes / Afinidad

**Proyecto:** Villa del Chef  
**Tarea:** `AUDIT_CONTACTOS_TELEFONO` (solo lectura; no se ejecutó Unity ni se modificó código/assets/escenas/SaveData)  
**Fecha:** 2026-12-23  
**Alcance revisado:** `PhoneUIController.cs`, `PhoneMessageUI.cs`, `V8RuntimeSupport.cs` (`V8IdentityResolver`), `VillageMessageService.cs`, `CharacterAffinityService.cs`, `PersonalityDatabase.cs`, `Resources/Characters/*.asset`  
**Contexto previo:** `Reports/L4_12/AGY/AUDIT_SELECTOR_ELENCO.md` riesgo Media 4.

## Resumen ejecutivo

- **Contactos/chat del teléfono (UI):** hay listas fijas hardcodeadas en `PhoneUIController`. Los 13 personajes nuevos **no aparecen** como contactos seleccionables ni en el directorio de amigos.
- **Mensajes (bandeja del pueblo):** `PhoneMessageUI` es genérico (renderiza lo que entrega `VillageMessageService` y resuelve retrato por `V8IdentityResolver`), pero `VillageMessageService` genera remitentes con pools fijos hardcodeados. Los 13 personajes nuevos **nunca aparecen como remitentes** de mensajes automáticos.
- **Afinidad/romance:** `CharacterAffinityService` es genérico (clave por par normalizado con `V8IdentityResolver.NormalizeId`, sin lista fija de personajes). **Sí soporta mecánicamente** a los 13 personajes nuevos para cálculo/persistencia de afinidad. No existe UI de romance/afinidad en `PhoneUIController`/`PhoneMessageUI`; la afinidad se muestra por burbujas/HUD en gameplay (`ShowAffinityBubble` / `NotifyStageUpIfChanged`).
- **Resolución de identidad/avatar:** `V8IdentityResolver` ya resuelve nombre/retrato por `CharacterSO` en `Resources/Characters/<id>` y normaliza IDs (incluye alias conocidos). Esto **no bloquea** a los 13; el bloqueo real son las listas fijas de UI/generación de mensajes.

## Personajes nuevos verificados (existen en Resources)

Confirmados como assets en `Assets/_Projet/Resources/Characters/`: `camilo.asset`, `seba.asset`, `sebas.asset`, `gabriel.asset`, `jerry.asset`, `luis.asset`, `luis_oscar.asset`, `reinaldo.asset`, `nico.asset`, `nikol.asset`, `rafa.asset`, `tori.asset`, `millaray.asset` (13/13 presentes).

## Hallazgos (evidencia con archivo:línea)

### 1) PhoneUIController — contactos de chat hardcodeados (ALTA para esta tarea)

| Archivo:línea | Lista fija / comportamiento | Impacto sobre los 13 nuevos |
|---|---|---|
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:103` | `private string activeChatContact = "Sofía";` | Contacto por defecto fijo; no impide a los 13, pero evidencia modelo hardcodeado. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2827-2831` | Píldoras fijas de chat: `"Sofía"`, `"Diego Serena"`, `"Elena"`, `"Lucas"`; solo agrega `activeChatContact` si no es uno de esos 4. | **Faltan los 13**: camilo, seba, sebas, gabriel, jerry, luis, luis_oscar, reinaldo, nico, nikol, rafa, tori, millaray no tienen píldora ni forma de seleccionarse. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2969-2976` | Directorio "Amigos y Comerciantes Reales de la Villa" hardcodeado a 8 entradas (Sofía, Diego Serena, Elena, Lucas, Bruno, Amelia, Marina, Tomás) con rol/ubicación/avatar literales. | **Faltan los 13** en el directorio de amigos. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3006-3025` | `GetContactAvatar`: primero intenta `V8IdentityResolver.GetPortrait(contact)` (genérico) y luego fallback fijo por nombre para 8 contactos + default `avatarSofia`. | No bloquea a los 13 si llegaran al chat (el resolver genérico los cubriría); el fallback fijo solo cubre los 8 antiguos y devuelve Sofía como último recurso. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3027-3093` | `ResolveContactDefaultGreeting` usa `PersonalityDatabase.GetLine(norm, TelefonoChat, fallback)` y luego switch fijo para sofia/diego_serena/elena/lucas/bruno/amelia/marina/tomas; resto cae a saludo genérico. | Los 13 **no tienen saludo personalizado hardcodeado**; caerían al greeting genérico (o al de PersonalityDatabase si existiera). No rompe, pero los deja sin contenido específico. |

**Conclusión UI chat:** los 13 no aparecen en contactos/conversaciones/directorio por listas fijas de UI, no por falta de asset/retrato.

### 2) PhoneMessageUI — render genérico (SIN lista fija de personajes)

| Archivo:línea | Comportamiento | Impacto sobre los 13 nuevos |
|---|---|---|
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:516-523` | Carga mensajes desde `VillageMessageService.Instance.GetMessagesForPhone()` (o lista vacía). | Genérico; muestra lo que exista. |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:610-621` | Avatar de remitente por `V8IdentityResolver.GetPortrait(msg.senderFictionalName)`; si no hay retrato, oculta la imagen (R27). | Genérico; si un mensaje tuviera un nombre/ID resoluble de los 13, podría mostrar retrato. |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:689-703` | Detalle del mensaje también resuelve retrato por `V8IdentityResolver.GetPortrait`. | Genérico. |

**Conclusión PhoneMessageUI:** no contiene lista fija de personajes; no es el bloqueador.

### 3) VillageMessageService — generación de mensajes con pools fijos (MEDIA/ALTA para esta tarea)

| Archivo:línea | Lista fija / comportamiento | Impacto sobre los 13 nuevos |
|---|---|---|
| `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs:123-188` | Plantillas authored con nombres/firmas fijas en texto (p. ej. Elena/Bruno/Marina/Tomás/Amelia; Doña Rosa/Don Arturo/Doña Carmen/Don Luis/Doña Marta; `{friendName}` variable). | Los nombres incrustados en plantillas son contenido narrativo fijo; no incluyen a los 13. Las plantillas de amigo usan `{friendName}` pero el valor proviene de pool/fallback fijo. |
| `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs:479-483,648-650,671-673,698-700` | `friendName` sale de `events.helperName`; si falta, fallback literal `"Tu ayudante"`. | Los amigos no-helper (incluidos los 13) no son elegidos como remitentes "Friend" por este camino. |
| `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs:753-759` | Selección de remitente por rol: Merchant/Neighbor/Friend usan pools aleatorios fijos. | La fuente de remitentes es cerrada. |
| `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs:789-805` | Pools fijos: comerciantes `{Elena (Mercader del Valle), Bruno (Proveedor Elqui), Marina (Pescadería Costa), Tomás (Carnicería Tradicional), Amelia (Panadería Mistral)}`; vecinos `{Doña Rosa..., Don Arturo..., Doña Carmen..., Don Luis..., Doña Marta...}`; amigos `{Alex, Conny, Marco, Sofía, Lucas, Elena}`. | **Faltan los 13** en el pool de amigos. Además "Marco" aparece en pool pero no está en `Resources/Characters` (posible nombre huérfano/legacy; no cambiado). |

**Conclusión mensajes:** los 13 no pueden aparecer como remitentes automáticos de mensajes porque la generación usa pools cerrados.

### 4) PersonalityDatabase — sin entradas de chat para los 13 (contenido, no bloqueador técnico)

| Archivo:línea | Comportamiento | Impacto sobre los 13 nuevos |
|---|---|---|
| `Assets/_Projet/Scripts/Characters/PersonalityDatabase.cs:37` | `public static class PersonalityDatabase` (base de líneas autorales por personaje/contexto). | Búsqueda de IDs de los 13 (`camilo/seba/sebas/gabriel/jerry/luis/luis_oscar/reinaldo/nico/nikol/rafa/tori/millaray`) no arrojó coincidencias en este archivo. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3027-3032` | `ResolveContactDefaultGreeting` consulta `PersonalityDatabase.GetLine(norm, PersonalityDatabase.TelefonoChat, fallbackGreeting)`. | Sin línea de `TelefonoChat`, los 13 caerían al fallback/greeting genérico (no crash). |

### 5) Afinidad/romance — sistema genérico, sin lista fija (OK para los 13)

| Archivo:línea | Comportamiento | Impacto sobre los 13 nuevos |
|---|---|---|
| `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs:25-27,105-166` | Servicio singleton; claves de par normalizadas (`NormalizePairKey` usa `V8IdentityResolver.NormalizeId`); `Get/Modify/Set/HasAffinity` no tienen allowlist de personajes. | **Soporta a cualquier personaje** con ID válido, incluidos los 13. |
| `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs:30-38,123-135` | Etapas: Rivales, Conocidos, Amigos, MejoresAmigos, Enamorados, Pareja (sistema de afinidad/romance por score). | Genérico; no excluye a los 13. |
| `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs:219-246` | `ComputeBaseAffinity` recibe `CharacterSO/CustomerSO` y calcula por gustos musicales, comida preferida y arquetipo. | Genérico para cualquier `CharacterSO`; los 13 participan si entran al flujo de clientes/partidas. |
| `Assets/_Projet/Scripts/Narrative/V8/V8RuntimeSupport.cs:45-147` | `V8IdentityResolver.NormalizeId/GetDisplayName/GetPortrait` resuelve IDs y retratos desde `Resources/Characters`/NPC/Portraits. | Genérico; compatible con los 13 (assets presentes). |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (búsqueda `Affinity/Afinidad/romance/Romance/Enamorados/Pareja/relationship`) | Sin coincidencias. | No hay pantalla de romance/afinidad en el teléfono; no hay lista fija telefónica que excluir, pero tampoco visualización de afinidad en teléfono. |

## Respuesta directa a la pregunta

> ¿Los 13 personajes nuevos (camilo, seba, sebas, gabriel, jerry, luis, luis_oscar, reinaldo, nico, nikol, rafa, tori, millaray) aparecen como contactos, en mensajes y en afinidad, o hay listas fijas de nombres que los dejan fuera?

- **Contactos del teléfono:** **NO aparecen**. Los dejan fuera listas fijas en `PhoneUIController.cs:2827-2831` (selector de chat, 4) y `2969-2976` (directorio, 8).
- **Mensajes:** **NO aparecen como remitentes automáticos**. `VillageMessageService.cs` usa pools fijos (`789-805`) y plantillas/remitentes cerrados; `PhoneMessageUI` solo renderiza.
- **Afinidad/romance:** **SÍ están soportados por el sistema de afinidad** (no hay lista fija en `CharacterAffinityService` ni en `V8IdentityResolver`), pero **no hay UI de afinidad/romance en el teléfono** que los exponga como contactos/relaciones. Su participación real dependerá de que entren al gameplay social/partidas y de que la UI de contactos/mensajes los incluya.

## Qué personajes faltan (por lista fija)

Los 13 faltan en **todas** estas listas cerradas:

- Chat selector (`PhoneUIController:2827-2831`): faltan `camilo, seba, sebas, gabriel, jerry, luis, luis_oscar, reinaldo, nico, nikol, rafa, tori, millaray`.
- Directorio de amigos (`PhoneUIController:2969-2976`): faltan los mismos 13.
- Pool de remitentes amigos de mensajes (`VillageMessageService:801-805`): faltan los mismos 13 (el pool actual solo tiene Alex, Conny, Marco, Sofía, Lucas, Elena).
- Saludo personalizado de chat por switch (`PhoneUIController:3044-3093`): faltan los mismos 13 (caen a greeting genérico / fallback).
- `PersonalityDatabase` (`TelefonoChat`): no se encontraron entradas para los 13 (gap de contenido; no bloquea ejecución).

No faltan por afinidad: `CharacterAffinityService` no filtra por nombre fijo.

## Cambio mínimo sugerido (sin romper saves ni historias existentes)

> Sugerencia de diseño mínimo; **no aplicada** (auditoría de solo lectura).

1. **`PhoneUIController` (contactos/directorio):** extraer la construcción de contactos a una fuente única basada en datos.
   - Cargar candidatos con `Resources.LoadAll<CharacterSO>("Characters")` (o un provider ya existente) y filtrar por `characterID` no vacío, excluyendo player/helper activo (`SaveManager.CurrentSave.selectedPlayerCharacterID/selectedHelperCharacterID`) y excluyendo el contacto activo duplicado.
   - Mantener los 8 contactos actuales como *pinned* en su orden actual para no cambiar la UX/historia ya conocida, y **anexar** el resto de personajes del elenco (incluidos los 13) ordenados por `displayName/characterID`.
   - Usar `character.displayName` para la píldora/tarjeta y `character.characterID` (o displayName estable) como clave de hilo; **no renombrar** claves existentes de Sofía/Diego Serena/Elena/Lucas/Bruno/Amelia/Marina/Tomás para no huérfanos de hilos guardados.
   - Para el directorio, si no hay rol/ubicación authored por personaje, mostrar fallback neutro (`"Amigo de la Villa"`, ubicación según `CityAccessConfig`) en vez de hardcodear. Esto evita inventar lore y no toca saves.
   - Riesgo bajo: `GetContactAvatar` ya usa `V8IdentityResolver.GetPortrait` antes del fallback fijo (`3009-3024`).

2. **`VillageMessageService` (remitentes Friend):** reemplazar el pool fijo de amigos por un pool derivado de personajes válidos.
   - Construir `friendsPool` desde `Resources.LoadAll<CharacterSO>("Characters")`, excluyendo player/helper activo y opcionalmente personajes con rol comercial ya representado por merchants (si se desea mantener separación narrativa).
   - Si se quiere mínima intrusión narrativa, mantener los merchants/neighbors authored actuales y solo ampliar `GetRandomFriendName()` para incluir los 13 (y el resto del elenco) con `displayName`.
   - No cambiar `messageId`, formato de save (`villageMessages`), ni plantillas existentes; solo cambia la selección de `senderFictionalName` para mensajes nuevos.

3. **Afinidad/romance:** no requiere cambio de código para soportar los 13; ya es genérica. Solo sería necesario trabajo de UI/contenido si se quisiera mostrar relaciones en el teléfono.

4. **Contenido opcional (no código de save):** añadir líneas `TelefonoChat` en `PersonalityDatabase` para los 13 para evitar fallback genérico; esto no toca SaveData ni fórmulas.

## Validación realizada

- Lectura estática de código y recursos listados.
- Confirmación de existencia de los 13 `.asset` en `Resources/Characters`.
- No se ejecutaron tests de Unity, no se compiló, no se modificaron archivos de código/assets/escenas.

## Nota de alcance

Esta auditoría no corrige el problema; solo documenta evidencia y cambio mínimo sugerido. Cualquier fix posterior debe tocar únicamente archivos autorizados por la tarea correspondiente y respetar la regla de no modificar SaveData/fórmulas y de no romper hilos/historias existentes.
