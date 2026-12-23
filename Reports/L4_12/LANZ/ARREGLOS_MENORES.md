# Arreglos Menores L4_12 - LANZ

## Hallazgo 4 - Mensaje de pestaña Comerciantes según acceso a ciudad
**Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs` (línea 309-312)

**Antes:**
```
Visita a los comerciantes en la plaza para desbloquear sus arcos del Valle de Elqui.
```

**Después:**
```
IsCityAccessLockedForPhone()
    ? "Los comerciantes te enviarán encargos por teléfono."
    : "Visita a los comerciantes en la plaza para desbloquear sus arcos del Valle de Elqui."
```

**Razón:** Con la ciudad bloqueada (IsCityAccessLockedForPhone()), el mensaje anterior invitaba erróneamente a visitar la plaza. Ahora muestra un texto alternativo indicando que los comerciantes enviarán encargos por teléfono.

## Hallazgo 6 - Reemplazo de `X.Instance?.Metodo()` sobre UnityEngine.Object
**Archivos afectados:**

1. `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs` (líneas 582, 715-716)
   - `AudioManager.Instance?.PlayButtonClick()` → `var audio = AudioManager.Instance; if (audio != null) audio.PlayButtonClick();`
   - `AudioManager.Instance?.PlayCoin()` + `FloatingTextManager.Instance?.ShowGold()` → comprobaciones explícitas

2. `Assets/_projet/Scripts/NPC/RestaurantExitDoorTrigger.cs` (líneas 130, 131, 148)
   - `SaveManager.ExistingInstance?.SaveGame()` → `var save = SaveManager.ExistingInstance; if (save != null) save.SaveGame();`
   - `CustomerManager.Instance?.ReleaseAllActiveCustomersToPool()` → `var customer = CustomerManager.Instance; if (customer != null) customer.ReleaseAllActiveCustomersToPool();`
   - `AudioManager.Instance?.PlayButtonClick()` → `var audio = AudioManager.Instance; if (audio != null) audio.PlayButtonClick();`

3. `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` (líneas 510, 511, 521, 522)
   - `SaveManager.Instance?.MarkDirty()/SaveGame()` → `var save1 = SaveManager.Instance; if (save1 != null) save1.MarkDirty();`

4. `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (líneas 236, 237, 238, 240)
   - `EconomyManager.Instance?.AddCoins()` → `var eco = EconomyManager.Instance; if (eco != null) eco.AddCoins()`
   - `ProgressionManager.Instance?.AddExperience()` → `var prog = ProgressionManager.Instance; if (prog != null) prog.AddExperience()`
   - `AudioManager.Instance?.PlayLevelUp()` → `var audio = AudioManager.Instance; if (audio != null) audio.PlayLevelUp()`
   - `QuestManager.Instance?.ReloadQuests()` → `var qm = QuestManager.Instance; if (qm != null) qm.ReloadQuests()`

**Razón:** Prevenir `MissingReferenceException` cuando un objeto Unity es destruido pero el singleton estático aún apunta al objeto destruido (falso null de Unity). El patrón `?.` evalúa el null de C# y no el operador de Unity.

## Hallazgo 7 - FindOrCreateContainer con soporte para objetos inactivos
**Archivo:** `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryWorldBootstrap.cs` (método `FindOrCreateContainer`)

**Antes:** Usaba solo `GameObject.Find(ContainerName)` que solo encuentra objetos activos, creando un duplicado si el contenedor existiera inactivo.

**Después:** Primero busca con `GameObject.Find`, luego recorre los root objects de la escena actual (`SceneManager.GetActiveScene().GetRootGameObjects()`) para encontrar el contenedor incluso si está inactivo, antes de crear uno nuevo.

## Hallazgo 4 (observación) - Orden natural de questIDs
**Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs`

**Antes:** `string.CompareOrdinal(a.questID, b.questID)` - orden puramente lexicográfico, incorrecto para IDs como `quest_elena_2` vs `quest_elena_10`.

**Después:** Implementado `GetQuestSortNumber()` y `CompareQuestIDsNatural()` que extrae el número final del questID y compara numéricamente, con desempate ordinal. Aplicado en las tres llamadas `Sort`:
- `GetArcQuestsOrdered` (obtener arcos de un comerciante)
- `FindQuestSO` (buscar quest SO)
- Orden de elegibles (sorteo aleatorio con orden base)

**Razón:** `quest_elena_2` debe aparecer antes que `quest_elena_10` en el orden natural, ya que 2 < 10 numéricamente.

**2026-12-17 (subq-savant):** corregido el CS0029 de `FindOrCreateContainer`: `root.transform.Find` devuelve `Transform`, así que se retorna directamente (además se comprueba `root.name`, porque el contenedor inactivo puede ser el propio root), manteniendo la intención del Hallazgo 7.