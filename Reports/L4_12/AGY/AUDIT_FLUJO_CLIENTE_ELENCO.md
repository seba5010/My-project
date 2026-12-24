# AUDIT_FLUJO_CLIENTE_ELENCO - Informe de Auditoría del Flujo de Clientes y Animaciones Extended

## Contexto
- Proyecto: Villa del Chef (Unity 2022.3+, 2D Pixel Art)
- Escena objetivo: `02_Restaurant.unity`
- Enfoque: ciclo de vida del comensal — `CustomerManager` elige personaje del pool → `CustomerController`, `Table`, `Chair`, animaciones sentar/comer/hablar → paga y se va.
- Riesgos auditados: personaje recién agregado sin hoja Extended o sin clip (sentarse, comer, hablar) que cause NullReferenceException, cliente invisible, cliente atascado o animación congelada.
- Contrato Extended: hoja `Generated/CharacterSprites/{character}/Extended/movimientos_extended_reconstructed.png`, grid 4×16 (128×128 celdas), pivot BottomCenter, 64 sprites.
- `CharacterSO` = apariencia/identidad; `CustomerSO` = comportamiento. Player y Helper activo excluidos del pool de clientes.
- Método: revisión estática de código solamente. **No se ejecutó Unity, no se modificó ningún script, escena, SaveData, fórmula ni `QuestSO` original.** Este informe es el único archivo escrito.
- Archivos leídos:
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs` (898 l.)
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs` (3271 l.)
  - `Assets/_Projet/Scripts/Characters/CharacterExtendedAnimationPlayer.cs` (136 l.)
  - `Assets/_Projet/Scripts/ScriptableObjects/CharacterExtendedAnimationSetSO.cs` (36 l.)
  - `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs` (732 l.)
  - `Assets/_Projet/Scripts/Restaurant/Table.cs` (2230 l., parcial hasta 1481 + final 2229)

---

## Resumen de Hallazgos

| ID | Severidad | Archivo | Síntoma |
| :-- | :--- | :--- | :--- |
| FLUJO-01 | **GRAVE** | `CharacterExtendedAnimationPlayer.cs` / `CustomerController.cs` | Personaje sin hoja Extended → `animationSet = null`, `IsAvailable = false`; animaciones de sentar/comer/hablar silenciadas, cliente congelado en sprite default. Sin NRE. |
| FLUJO-02 | **GRAVE** | `CharacterExtendedAnimationSetSO.cs` | Hoja Extended con frames incompletos (≠64) → `GetFrames` devuelve `new Sprite[0]`; la acción no muestra nada y no hay error ni log. |
| FLUJO-03 | **GRAVE** | `CustomerController.cs` | En el camino fallback `characterAppearance == null` (Setup), `extendedAnimationPlayer` se crea con `AddComponent` pero nunca se le llama `Bind` → `IsAvailable = false` permanente para ese cliente. |
| FLUJO-04 | **MENOR** | `CustomerController.cs` | `PlaySitAnimationForAssignedChair` hace `yield break` si `extendedAnimationPlayer == null || !IsAvailable` (línea 2936): el cliente no ejecuta animación de sentado, pero no hay NRE (mitigación defensiva intencional). |
| FLUJO-05 | **MENOR** | `CustomerManager.cs` | Pool puede retornar null; `InstantiateCustomer` cae a `Instantiate` y luego a `new GameObject` + `SpriteRenderer` + `CircleCollider2D` (F02) + `CustomerController`; `Setup` en try/catch. Sin NRE. |
| FLUJO-06 | **MENOR** | `CustomerManager.cs` | `SelectEligibleFriendAppearance` puede retornar null; `CreateSingleCustomerInstance` retorna null temprano (línea 578). Sin NRE. |

**No se encontró ningún BLOQUEANTE:** todos los puntos críticos del flujo están null-chequeados; no se detectó `NullReferenceException` en el camino del cliente.

---

## Bugs Identificados

### FLUJO-01: Personaje sin hoja Extended → animaciones de sentado/comer/hablar silenciadas, cliente congelado — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Characters/CharacterExtendedAnimationPlayer.cs` líneas 22-38: `Bind` carga `CharacterExtendedAnimations/{characterId}` vía `Resources.Load`; si el asset falta o `characterId` está vacío, `animationSet = null`. `IsAvailable` (línea 22) = `animationSet != null && targetRenderer != null`.
- `CharacterExtendedAnimationPlayer.cs` líneas 35-51 (`PlayOneShot`), 53-59 (`PlayLoop`), 61-69 (`ShowFinalFrame`), 91-104 (`LoopRoutine`): todos chequean `IsAvailable` y salen temprano (`yield break` / `return`) → **no hay NRE**, pero las animaciones no se reproducen.
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` líneas 2930-2942: `PlaySitAnimationForAssignedChair` verifica `extendedAnimationPlayer == null || !extendedAnimationPlayer.IsAvailable` → `yield break` (línea 2936); `ShowFinalFrame(Sit, ...)` solo si pasa el filtro (2942).
- `CustomerController.cs` líneas 2950-2987: `EnterSeatedPose`, `ExitSeatedPose`, `EnsureSeatedIdlePose` — todos null-checkean `appearanceController` y `extendedAnimationPlayer` antes de usar el reproductor.

**Descripción:**
Cuando un cliente se instancia con un `CharacterSO` que no tiene hoja Extended generada en `Assets/_Projet/Generated/CharacterSprites/{character}/Extended/movimientos_extended_reconstructed.png`, `Bind` deja `animationSet = null`. Como `IsAvailable` devuelve `false`, cada llamada a reproducir animación (sentarse, comer, hablar) sale temprano sin hacer nada. El cliente puede quedar congelado en su sprite de reposo/default, sin la animación de sentarse en la silla ni las de comer/hablar. No hay excepción: el fallo es silencioso.

**Impacto:**
- El comensal no ejecuta la animación de sentarse: puede parecer que "flota" o aparece directamente ya sentado.
- No ejecuta animaciones de comer ni hablar: el cliente se ve estático mientras está en la mesa.
- No hay crash, pero la experiencia visual del flujo de cliente queda rota para ese personaje.

**Cómo reproducirlo (por lectura de código):**
1. Agregar un `CharacterSO` nuevo al pool de clientes sin generar su hoja Extended en `Generated/CharacterSprites/{id}/Extended/`.
2. Que ese personaje sea seleccionado por `SelectEligibleFriendAppearance` y spawnado por `CustomerManager.CreateSingleCustomerInstance`.
3. En `CustomerController.Setup`, `Bind` se llama con `characterID` válido pero el `Resources.Load` no encuentra el asset → `animationSet = null`.
4. Al llegar a la mesa, `PlaySitAnimationForAssignedChair` hace `yield break` por `!IsAvailable`; el cliente nunca anima el sentado.

**Corrección propuesta:**
1. Garantizar que todo `CharacterSO` elegible como cliente tenga su hoja Extended generada y asignada en `CharacterExtendedAnimations/{characterId}` (contrato: 4×16, 64 celdas 128×128, pivot BottomCenter, ver AGENTS.md sección 4).
2. Defensa en profundidad en `CharacterExtendedAnimationPlayer.Bind`: si `animationSet == null`, registrar `Debug.LogWarning` con el `characterId` para que sea detectable en consola (hoy falla en silencio).
3. Considerar un fallback de animación básica (fade o idle extendido) cuando falte Extended, en lugar de silenciar totalmente.

---

### FLUJO-02: Hoja Extended con frames incompletos (≠64) → `GetFrames` devuelve array vacío sin error — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/ScriptableObjects/CharacterExtendedAnimationSetSO.cs` líneas 21-28: `GetFrames` retorna `new Sprite[0]` cuando `frames == null || frames.Length != TotalFrames` (64). No lanza excepción ni escribe log.
- `CharacterExtendedAnimationPlayer.cs` líneas 35-51: `PlayOneShot` itera sobre los frames; con array vacío no ejecuta ninguna iteración y no avisa.
- `CharacterExtendedAnimationPlayer.cs` líneas 61-69: `ShowFinalFrame` chequea `frames.Length > 0 && frames[last] != null`; con 0 frames no hace nada.

**Descripción:**
Si la hoja Extended existe pero fue importada/segmentada incorrectamente (menos de 64 sprites, celdas nulas, grid distinto a 4×16), `GetFrames` devuelve un array vacío. Toda acción que pida frames de esa hoja (sentarse, comer, hablar) no muestra nada, silenciosamente. El síntoma es indistinguible de FLUJO-01 para el jugador: cliente congelado/sin animación.

**Impacto:** idéntico a FLUJO-01 para el cliente afectado (sin animaciones de sentado/comer/hablar), pero el origen es un asset de arte mal construido, no ausencia del archivo.

**Cómo reproducirlo (por lectura de código):**
1. Tener una hoja Extended con, por ejemplo, 40 sprites en lugar de 64, o con celdas nulas.
2. `GetFrames` compara `frames.Length != TotalFrames (64)` → retorna `new Sprite[0]`.
3. Cualquier `PlayOneShot`/`ShowFinalFrame` sobre esa hoja no ejecuta nada.

**Corrección propuesta:**
1. Validar al importar/construir la hoja Extended que tenga exactamente 64 sprites segmentados (4×16, 128×128, pivot BottomCenter) — contrato canónico en AGENTS.md.
2. Añadir un `Debug.LogWarning` en `GetFrames` cuando `frames.Length != TotalFrames`, identificando el `characterId`, para detectar hojas mal construidas en QA.

---

### FLUJO-03: `extendedAnimationPlayer` nunca vinculado en el camino fallback `characterAppearance == null` — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` líneas 1370-1397 (`Setup`): el bloque `if (characterAppearance != null)` (línea 1370) contiene `extendedAnimationPlayer = GetComponent<...>(); if (null) AddComponent<...>(); extendedAnimationPlayer.Bind(characterAppearance.characterID, characterRenderer, animator);` (líneas 1382-1388).
- Línea 1389+: rama `else` (fallback procedural) — `extendedAnimationPlayer` **nunca recibe `Bind`**; queda con `animationSet = null` y `IsAvailable = false`.
- `CustomerController.cs` líneas 2930-2942: `PlaySitAnimationForAssignedChair` hace `yield break` por `!IsAvailable` → animación de sentado silenciada para este cliente.

**Descripción:**
Cuando `Setup` recibe `characterAppearance == null` (fallback procedural legacy), el `CharacterExtendedAnimationPlayer` se añade al GameObject si faltaba, pero nunca se le asigna el `characterID` mediante `Bind`. Como `animationSet` sigue siendo `null`, `IsAvailable` es `false` permanentemente para esa instancia. Todas sus animaciones de Extended quedan silenciadas. No hay NRE porque cada punto de uso null-chequea antes de tocar el reproductor.

**Impacto:**
- Cliente del camino fallback sin animación de sentarse, comer ni hablar (congelado visualmente durante su estancia en la mesa).
- No hay crash; es un defecto visual silencioso.

**Cómo reproducirlo (por lectura de código):**
1. Forzar que `CustomerController.Setup` sea llamado con `characterAppearance == null` (camino procedural fallback).
2. El `else` de Setup no vincula `extendedAnimationPlayer`.
3. Al sentarse, `PlaySitAnimationForAssignedChair` aborta por `!IsAvailable`.

**Corrección propuesta:**
1. En `Setup`, llamar `extendedAnimationPlayer.Bind(...)` también en la rama `else` con un `characterID` válido (o `string.Empty` para que `Bind` deje `animationSet = null` de forma explícita y registrada).
2. O, alternativamente, validar al inicio de `Setup` que `characterAppearance != null` y, si no, descartar la instanciación con `Debug.LogError` en lugar de seguir con un cliente sin animaciones.

---

### FLUJO-04: `PlaySitAnimationForAssignedChair` silencia la animación de sentado si Extended no está disponible — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` líneas 2930-2942: `PlaySitAnimationForAssignedChair` línea 2936 `if (extendedAnimationPlayer == null || !extendedAnimationPlayer.IsAvailable) yield break;`; línea 2942 `ShowFinalFrame(Sit, ...)` solo si pasa el filtro.

**Descripción:**
Es una mitigación defensiva intencional: si el reproductor Extended no está disponible, la corutina de sentado sale temprano sin lanzar NRE. El cliente llega a la silla y se queda en su sprite actual sin la animación de sentado. Para el jugador es indistinguible de FLUJO-01/FLUJO-03 (cliente sin animación de sentado), pero el código cumple su contrato de no romper el flujo.

**Impacto:** visual solamente; el cliente sigue su ciclo normal (come, paga, se va), solo que sin la animación de sentado.

**Cómo reproducirlo (por lectura de código):**
1. Cliente con `extendedAnimationPlayer == null` o `IsAvailable == false`.
2. Al asignarse una silla, `PlaySitAnimationForAssignedChair` hace `yield break` en la línea 2936.

**Corrección propuesta:**
1. Documentar este comportamiento como mitigación esperada, no como bug.
2. Si se desea que el cliente siempre anime el sentado, añadir un fallback de animación base (idle/estático extendido) cuando falte Extended.

---

### FLUJO-05: Pool retorna null → mitigado con fallbacks (sin NRE) — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` líneas 615-664 (`InstantiateCustomer`): `CanSpawn` check (622-623), fallback `Instantiate(prefab)` (629-631), fallback dinámico `new GameObject` + `SpriteRenderer` + `CircleCollider2D` (634-643, "F02").
- Líneas 645-649: se agrega `CustomerController` si falta.
- Líneas 653-662: `controller.Setup(...)` dentro de `try/catch`; en `catch` se remueve de `activeCustomers`, se llama `DespawnCustomer()` y se relanza.

**Descripción:**
Incluso si el objeto pool retornara null, `InstantiateCustomer` no devuelve null al llamante: cae en cascada a `Instantiate` y, finalmente, a un `GameObject` construido dinámicamente con los componentes mínimos. `Setup` está protegido por try/catch. No hay punto en el flujo donde un null del pool provoque NRE.

**Impacto:** ninguno en el flujo actual; el riesgo está mitigado por defensa en profundidad (F02).

**Cómo reproducirlo (por lectura de código):** no aplicable (mitigado).

**Corrección propuesta:** mantener las defensas existentes; opcional, añadir `Debug.LogWarning` cuando se use el fallback dinámico F02 para detectarlo en QA.

---

### FLUJO-06: `SelectEligibleFriendAppearance` puede retornar null → manejado sin NRE — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` líneas 510-514: `SelectEligibleFriendAppearance` retorna `null` si `GetEligibleFriends()` está vacío.
- Líneas 539-546 (`IsEligibleCustomerAppearance`): exige `character != null`, `characterID` no vacío, `canAppearAsCustomer`, `HasValidWalkAndIdle()`, y `GetAnimator(Normal, false) != null`.
- Líneas 572-588 (`CreateSingleCustomerInstance`): si `SelectEligibleFriendAppearance()` o `SelectCustomerType()` son null, retorna null en la línea 578.

**Descripción:**
Cuando no hay Friends elegibles como clientes (todos excluidos por ser Player/Helper, sin animación de caminar/idle, o sin `canAppearAsCustomer`), `SelectEligibleFriendAppearance` retorna null. `CreateSingleCustomerInstance` lo detecta y retorna null sin instanciar nada. No hay NRE; simplemente no entra ese cliente.

**Impacto:** el restaurante puede recibir menos clientes de los esperados en un frame de spawn, pero no hay error ni cliente atascado.

**Cómo reproducirlo (por lectura de código):**
1. Configurar el save de modo que no quede ningún Friend elegible (Player y Helper excluidos, resto sin `canAppearAsCustomer` o sin animaciones válidas).
2. `SelectEligibleFriendAppearance` retorna null; `CreateSingleCustomerInstance` retorna null en la línea 578.

**Corrección propuesta:** mantener el manejo actual; opcional, registrar `Debug.LogWarning` cuando no haya friends elegibles para visibilizar en QA por qué no entra un cliente.

---

## Puntos verificados SIN hallazgo (descartados)

1. **NullReferenceException por falta de Extended**: descartado. `CharacterExtendedAnimationPlayer.IsAvailable` (línea 22) y todos los métodos de reproducción chequean `animationSet != null` y `targetRenderer != null` antes de tocar frames; `PlayOneShot` chequea frames individuales (línea 45); `ShowFinalFrame` chequea `frames.Length > 0 && frames[last] != null`; `LoopRoutine` chequea `frames.Length == 0`. `DirectionFromChairRotation` default Down (sin NRE). `StopAndRestoreAnimator` es null-safe en `targetAnimator`.
2. **NRE en `PlaySitAnimationForAssignedChair` / `DespawnCustomer` / `EnterSeatedPose` / `ExitSeatedPose` / `EnsureSeatedIdlePose`**: descartado. Todos null-checkean `extendedAnimationPlayer` y `appearanceController` antes de usarlos (CustomerController.cs 2936, 2918, 2950-2987).
3. **`extendedAnimationPlayer == null` en uso directo**: descartado. `CustomerController` lo resuelve con `GetComponent` y `AddComponent` en `Setup` (líneas 1370-1388), por lo que el campo nunca es null tras `Setup`; solo puede tener `animationSet = null` (IsAvailable = false).
4. **NRE en `CharacterSO.GetIdleSprite` / `GetAnimator`**: descartado. Ambos son null-safe: `GetIdleSprite` chequea `normalMovementSprites != null && Length > 0` y `controller == null` (líneas 567-579); `GetAnimator` retorna null o aplica fallback cross-outfit sin lanzar (líneas 716-726).
5. **Pool de clientes vacío sin fallback**: descartado. `InstantiateCustomer` tiene fallback en cascada (`CanSpawn` → `Instantiate` → `new GameObject` F02) y `Setup` en try/catch (CustomerManager.cs 615-664).
6. **Cliente "invisible" por sprite nulo**: no confirmado. El fallback F02 crea un `SpriteRenderer` pero `Setup` asigna la apariencia en la rama `if (characterAppearance != null)`; en la rama `else` no se evidenció asignación de sprite, pero tampoco se confirmó como bug reproducible. Clasificado como teoría sin evidencia de código que la active.
7. **Cliente atascado en la mesa / salida bloqueada**: descartado por lectura. `ResumeWaiting` (1732-1766), flujo de salida (2820-2914) y `DespawnCustomer` (2916-2928) están null-chequeados; `StopAndRestoreAnimator` (2825, 2918) es null-safe.

---

## Sospechas consolidadas (NO verificadas en runtime)

1. **Toda la severidad se dedujo por lectura estática**: no se ejecutó Unity ni se reprodujo ningún caso en partida. Los tiempos de caminata, probabilidades de spawn y comportamientos en runtime son estimaciones de código.
2. **Cliente invisible en camino fallback**: la rama `else` de `Setup` (línea 1389+) no se evidenció que asigne sprite al `SpriteRenderer` del GameObject dinámico (F02, líneas 634-643 de CustomerManager). Es posible que un cliente fallback quede sin sprite visible, pero no se encontró la línea que lo active ni se verificó en runtime.
3. **Gravedad BLOQUEANTE vs GRAVE**: no se encontró NRE que muera el `SpawnLoop` ni que deje al cliente atascado permanentemente bloqueando mesas; por eso no hay hallazgo BLOQUEANTE. Si en runtime se confirma que un cliente sin Extended queda "pegado" a la silla bloqueando la mesa para nuevos comensales, FLUJO-01/FLUJO-03 pasarían a BLOQUEANTE.

---

## Prioridad sugerida de arreglo

1. **FLUJO-01** (GRAVE) — garantizar hoja Extended para todo CharacterSO elegible como cliente + `Debug.LogWarning` en `Bind` cuando `animationSet == null`. Es el defecto más visible del flujo (cliente congelado sin animaciones).
2. **FLUJO-02** (GRAVE) — validar al importar/construir la hoja Extended (64 sprites, 4×16, 128×128, pivot BottomCenter) y `Debug.LogWarning` en `GetFrames` cuando `frames.Length != 64`.
3. **FLUJO-03** (GRAVE) — vincular `extendedAnimationPlayer.Bind(...)` también en la rama `else` de `Setup` o descartar la instanciación con log cuando `characterAppearance == null`.
4. **FLUJO-04** (MENOR) — documentar la mitigación de `yield break` en `PlaySitAnimationForAssignedChair`; opcional añadir fallback de animación base.
5. **FLUJO-05** (MENOR) — mantener fallbacks del pool; opcional `Debug.LogWarning` cuando se use F02.
6. **FLUJO-06** (MENOR) — mantener retorno null temprano; opcional `Debug.LogWarning` cuando no haya friends elegibles.
