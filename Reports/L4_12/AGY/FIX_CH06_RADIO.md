# FIX_CH06_RADIO (L4_12 / AGY)

**Alcance:** dos pendientes de `Reports/L4_12/AGY/REV_CAPITULOS.md`.
**No tocado:** arte, escenas, prefabs, `SaveData`/`Save/`, economía, recompensas, fórmulas de precios/tiempos, QuestSO, `.radioelqui.bak`. No se ejecutó Unity ni git.

---

## 1) CH06 acumulaba el oro de frenesí de forma aproximada

### Hallazgo verificado (archivo:línea, código original)

- `Assets/_Projet/Scripts/Narrative/Chapters/Chapter06_ModoFrenesi.cs:125-140` (`OnGoldChanged`):
  - `:130` `int oroFrenzyGanado = newGold - (int)(goldDuringFrenzy / 2f); // Aproximado`
  - `:136` `goldDuringFrenzy = newGold;`

### Por qué era un bug real

- `newGold` es el **saldo total** de la billetera, no la ganancia. En el primer evento durante frenesí (`goldDuringFrenzy == 0`) se contaba **todo el oro que el jugador ya tenía** antes del frenesí.
- `goldDuringFrenzy` es un campo de **progreso persistido** (`SaveData_Chapters.cs:69`, hidratado en `Chapter06_ModoFrenesi.cs:62-68`), pero `:136` lo sobrescribía con el saldo total. En la siguiente activación, `newGold - totalAnterior/2` producía valores arbitrarios (incluso negativos al gastar), y tras recargar se volvía a mezclar el acumulado persistido con el saldo total.
- No se contaba "lo ganado durante el frenesí", sino una mezcla del saldo total y la mitad del acumulado anterior.

### Corrección mínima aplicada

Solo en `Chapter06_ModoFrenesi.cs` (sin tocar recompensas ni economía):

1. Nuevos campos privados de línea base: `_lastObservedGold`, `_hasGoldBaseline` (junto a los campos de progreso).
2. `Initialize()`:
   - fija la línea base con `TryReadCurrentGold(save, out _lastObservedGold)` (`EconomyManager.Instance.Coins` o `save.coins`);
   - hace las suscripciones idempotentes (`-=` antes de `+=`) para no duplicar eventos si se reinicializa.
3. `OnFrenzyModeChanged(true, ...)`: al activar, fija la línea base en el saldo actual, de modo que el oro previo no cuenta.
4. `OnGoldChanged(int newGold)`:
   - si no hay línea base, el primer saldo solo fija la base (no suma);
   - con frenesí activo, suma **únicamente deltas positivos** al `goldDuringFrenzy` y al historial del último frenesí;
   - un gasto (delta negativo) no descuenta ni suma;
   - la línea base se actualiza siempre, esté o no activo el frenesí.
5. `TryReadCurrentGold(SaveData save, out int gold)`: lee el saldo de `EconomyManager` en ejecución o de la partida guardada; devuelve `false` si no hay fuente fiable.

No se cambió ninguna firma pública ni el formato de guardado: `goldDuringFrenzy` conserva su significado de "oro ganado durante frenesí" y se sigue persistiendo igual.

---

## 2) Dos clases `CustomRadioManager`

### Evidencia de uso real (archivo:línea)

| Ubicación | Qué es |
|---|---|
| `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs:34` | `VillaDelChef.Narrative.CustomRadioManager` (generador de titulares; `Instance` en `:36`, `Awake` `:45-57`) |
| `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:18` | `VillaDelChef.Phone.CustomRadioManager` (Radio Elqui real; `Instance` `:20`, `IsPlaying` `:52`, host persistente `:127`, `EnsurePersistentInstance` `:134-166`, `Awake` `:168-195` con `AudioSource` en `:179-180`) |

Consumidores del **Narrative** (solo lectura de titulares):

- `Assets/_Projet/Scripts/UI/RadioUI.cs:6` (`using VillaDelChef.Narrative`), `:107` (`CustomRadioManager.Instance == null`), `:114` (`GetAllHeadlines`), `:212-214` (`MarkAsHeard`).
- **No existe ningún `AddComponent` de la clase Narrative en el proyecto**: todas las instanciaciones resuelven a la de Phone.

Consumidores del **Phone** (reproducción de audio):

- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:241,262-268`
- `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs:57`
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:62,124-125`
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:130,196,205,319`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs:851,875,921`
- `Assets/_Projet/Scripts/UI/MainMenuController.cs:57-59`
- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:417`
- `Assets/_Projet/Scripts/Core/Editor/GameplayEvidenceCaptureRunner.cs:299`

### Escenas y prefabs

GUIDs de los scripts:

- Narrative: `7852417d4f08c7c4baad79059fb37213`
- Phone: `93f9065b82c599141a619c45e4abbe14`

Búsqueda de ambos GUID en todo `Assets/` (`.unity`, `.prefab` y cualquier asset): **solo aparecen en sus propios `.meta`**. Ninguna escena o prefab serializa ninguna de las dos clases; la de Phone se agrega en tiempo de ejecución desde los scripts listados.

### ¿Pueden crearse a la vez y sonar dos radios?

- Son tipos distintos con `Instance` estática distinta, así que técnicamente pueden coexistir.
- **No pueden sonar dos radios**: la clase Narrative no tiene `AudioSource`, ni `PlayTrack`, ni reproducción; solo genera titulares. Solo la de Phone reproduce audio.
- La de Phone ya tiene guarda singleton en su `Awake` (`Phone/CustomRadioManager.cs:168-171`: si ya hay `Instance`, destruye el componente duplicado).
- La duplicada Narrative nunca se instancia en escenas, prefabs ni scripts; `RadioUI` tolera `Instance == null`.

### Decisión

**No se agregó una guarda cruzada** porque desactivar una al existir la otra rompería un subsistema real (titulares de Radio Local o reproducción de Radio Elqui) y no evita ningún doble audio: no hay dos fuentes de sonido. No se borró ninguna de las dos clases. `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs.radioelqui.bak` no se compila y no se tocó.

---

## Prueba EditMode añadida

`Assets/_Projet/Scripts/Core/Editor/FixCh06RadioEditModeTests.cs` (solo miembros públicos):

- `FrenzyGold_CountsOnlyRealIncreasesWhileFrenzyIsActive`: solo suma aumentos con frenesí activo; un gasto no descuenta; fuera del frenesí no acumula; el historial coincide.
- `FrenzyGold_Reload_DoesNotDuplicateAccumulatedGold`: tras recargar y reemitir el saldo actual, el acumulado persistido no se duplica; el siguiente aumento suma exacto.
- `RadioManagers_NarrativeAndPhone_AreDistinctAndOnlyPhoneOwnsPlayback`: las dos clases son distintas y solo la de Phone expone reproducción.
- `RadioManagers_StaticInstances_AreIndependentPerType`: cada clase mantiene su propia propiedad estática `Instance` (coexistir no comparte estado).

**Ejecución de tests:** no ejecutada (la tarea prohíbe ejecutar Unity en este entorno).
