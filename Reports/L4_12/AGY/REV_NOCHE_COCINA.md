# REV_NOCHE_COCINA — Informe de auditoría de cambios (solo lectura)

**Tarea:** TAREA REV_NOCHE_COCINA — Cross-review (audit) de solo lectura de los cambios realizados por otro agente sobre el sistema de noche/cocina de Villa del Chef.  
**Producto:** Este informe obligatorio.  
**Ruta del informe:** `Reports/L4_12/AGY/REV_NOCHE_COCINA.md` (no raíz del repo).  
**Estado:** COMPLETO — todos los puntos de verificación inspeccionados en código fuente.

---

## 1. Alcance y reglas de trabajo respetadas

- Auditoría de **solo lectura**: no se modificó ningún archivo de código; el único archivo escrito es este informe.
- No se ejecutó Unity. No se tocó `SaveData` ni fórmulas de precio/tiempo. Sin operaciones de git. Sin borrado de archivos.
- No se modificó `arte` ni escenas ni `QuestSO` originales salvo verificación de lectura.
- Directiva de arte R10 (AGENTS.md): el resplandor (glow) renderiza **estrictamente detrás** del mueble (`sortingOrder = stationRenderer.sortingOrder - 1`); comida en cocción `sortingOrder = 9/10` nítida; **prohibido** asociar `LightHalo` o `Station_NightEmber` a estaciones de cocina.

---

## 2. Archivos inspeccionados

| Archivo | Métodos revisados |
|---------|-------------------|
| `Assets/_Projet/Scripts/Cooking/CookingStation.cs` | `EnsureCookingFX()`, `SpawnCookingPhaseVisual()`, `ResolveStationRenderer()`, `BurnDish()` |
| `Assets/_Projet/Scripts/Cooking/DishInstance.cs` | `Setup()` |
| `Assets/_Projet/Scripts/Cooking/MicrowaveStation.cs` | `EnsureRunningFXBehindStation()` |
| `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs` | `SharedUnlitSpriteMaterial`, `EnsureRestaurantAmbientLighting()`, `IsDecorativeLightActive()`, `UpdateDayNightVisuals()`, `CleanupKitchenStationResidualHalos()`, `CleanupResidualChild()`, `ApplyUnlit()` |
| `Assets/_Projet/Scripts/Environment/DayPhaseSchedule.cs` | `AreLightsOn()`, `GetPhase()` |

---

## 3. Hallazgos (REAL / DESCARTADO)

Cada hallazgo incluye: estado, archivo, línea, método exacto y evidencia observada.

### 3.1 Resplandor de cocción renderiza DETRÁS de la estación — R10

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
- **Método:** `EnsureCookingFX()`
- **Líneas:** 146–149 y 165–167
- **Evidencia:**
  ```csharp
  SpriteRenderer stationRenderer = ResolveStationRenderer();
  if (stationRenderer != null) sr.sortingLayerID = stationRenderer.sortingLayerID;
  sr.sortingOrder = stationRenderer != null ? stationRenderer.sortingOrder - 1 : -1;
  ...
  fxSR.sortingLayerID = stationRenderer.sortingLayerID;
  fxSR.sortingOrder = stationRenderer.sortingOrder - 1;
  ```
- **Veredicto:** El FX/halo de cocción (`Station_CookingFX`) se fuerza a `sortingOrder - 1` respecto al `SpriteRenderer` del cuerpo de la estación. Cumple R10: resplandor detrás, nunca opacando la estación ni la comida.

### 3.2 Comida en cocción renderiza nítida (sortingOrder 9 / 10) — R10

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
- **Método:** `SpawnCookingPhaseVisual()`
- **Líneas:** 511–520 (línea 514: `sr.sortingOrder = 9`; línea 520 fallback `Mathf.Max(9, bodyRenderer.sortingOrder + 1)`)
- **Evidencia:** el visual de comida usa `sortingOrder = 9` cuando hay socket de cocción, o `Mathf.Max(9, bodyRenderer.sortingOrder + 1)` como fallback, por encima del cuerpo de la estación.
- **Veredicto:** Comida en cocción nítida y por encima de la estación. Cumple R10.

### 3.3 `LightHalo` / `Station_NightEmber` excluidas de la resolución del renderer de la estación

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
- **Método:** `ResolveStationRenderer()`
- **Línea:** 113 (área de filtrado de nombres)
- **Evidencia:** se omiten explícitamente los nombres `Station_CookingFX`, `LightHalo` y `Station_NightEmber`, por lo que nunca se tratan como cuerpo de la estación.
- **Veredicto:** Ningún componente emisor con halo frontal se resuelve como renderer de estación de cocina. Cumple R10.

### 3.4 Limpieza de halos residuales (`Station_NightEmber`, `LightHalo`) en estaciones de cocina

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- **Métodos:** `CleanupKitchenStationResidualHalos()` / `CleanupResidualChild()`
- **Líneas:** 522–535
- **Evidencia:**
  ```csharp
  private static void CleanupKitchenStationResidualHalos(Component station)
  {
      CleanupResidualChild(station.transform, "Station_NightEmber");
      CleanupResidualChild(station.transform, "LightHalo");
  }
  private static void CleanupResidualChild(Transform parent, string childName)
  {
      Transform child = parent.Find(childName);
      if (child == null) return;
      if (Application.isPlaying) Destroy(child.gameObject);
      else DestroyImmediate(child.gameObject);
  }
  ```
- **Veredicto:** Se destruyen hijos `Station_NightEmber` y `LightHalo` sobre `CookingStation`, `ApplianceWorkstation`, `CraftingStation` y `KitchenWorkSurface`. Cumple R10 (halos residuales eliminados de estaciones de cocina).

### 3.5 `SharedUnlitSpriteMaterial`: instancia estática, perezosa y única (no por objeto/frame)

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- **Método:** getter `SharedUnlitSpriteMaterial`
- **Líneas:** 66–86
- **Evidencia:**
  ```csharp
  private static Material gameplayUnlitMaterial;
  ...
  if (gameplayUnlitMaterial == null)
  {
      ...
      gameplayUnlitMaterial = new Material(shader)
      {
          name = "VillaDelChef_GameplaySpriteUnlit_Runtime",
          hideFlags = HideFlags.HideAndDontSave
      };
  }
  return gameplayUnlitMaterial;
  ```
- **Veredicto:** Se crea una sola vez (guardado por `null`) y se reutiliza. `HideFlags.HideAndDontSave`. No hay instanciación por objeto ni por frame. Cumple la directiva.

### 3.6 Uso del material compartido vía `sharedMaterial` (sin `new Material` por objeto/frame)

**Estado:** REAL (cumple la directiva)

- **Archivos y líneas:**
  - `CookingStation.cs` líneas 150–151 y 172–174 (`EnsureCookingFX`)
  - `CookingStation.cs` líneas 508–509 (`SpawnCookingPhaseVisual`)
  - `DishInstance.cs` línea 111–112 (`Setup`)
  - `TimedLightProp.cs` línea 238
- **Evidencia:** todas asignan `renderer.sharedMaterial = unlit` (referencia compartida al material estático). Ninguna hace `new Material(...)` por objeto o frame.
- **Veredicto:** No hay multiplicación de materiales de instancia. Cumple la directiva.

### 3.7 No hay `Destroy` del material compartido en `OnDestroy`

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- **Evidencia:** la clase **no contiene ningún método `OnDestroy`**. Las únicas llamadas `Destroy`/`DestroyImmediate` son:
  - Línea 93: `Destroy(gameObject)` dentro de `Awake()` (patrón singleton: destruye el GameObject duplicado, nunca el material).
  - Línea 533: `Destroy(child.gameObject)` dentro de `CleanupResidualChild()` (destruye objetos hijo `Station_NightEmber`/`LightHalo` residuales, nunca `gameplayUnlitMaterial`).
  - Líneas 77 y 745: `new Material(shader)` solo dentro del getter perezoso (instancia única estática, protegida por comprobación de `null`).
- **Veredicto:** `gameplayUnlitMaterial` nunca se destruye. Cumple la directiva.

### 3.8 Plato listo (`DishInstance.Setup`): sin override de tinte nocturno; color diurno conservado

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Cooking/DishInstance.cs`
- **Método:** `Setup()`
- **Líneas:** 107–113
- **Evidencia:**
  ```csharp
  dishRenderer.sprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
  dishRenderer.sortingOrder = 10;
  var unlit = VillaDelChef.Environment.DayNightVisualController.SharedUnlitSpriteMaterial;
  if (unlit != null) dishRenderer.sharedMaterial = unlit;
  ```
- **Veredicto:** Se asigna `sortingOrder = 10` y el material unlit compartido, pero **no se asigna `dishRenderer.color`**. El plato listo conserva su color diurno base. Cumple la directiva (no hay tinte nocturno forzado).

### 3.9 `Entrance_WarmLight` se APAGA al llegar el día — verificación de `AreLightsOn`

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
  - `EnsureRestaurantAmbientLighting()`: líneas 537–566 (crea `Entrance_WarmLight` con `sortingOrder = -35`, lo añade a `nightLights`, lo activa/desactiva con `IsDecorativeLightActive(GetCurrentHour())` línea 563–564).
  - `UpdateDayNightVisuals()`: líneas 597–611 (toggle de `nightLights` según `glowActive`).
  - `IsDecorativeLightActive()`: líneas 580–583 (`return DayPhaseSchedule.AreLightsOn(hour);`).
- **Archivo:** `Assets/_Projet/Scripts/Environment/DayPhaseSchedule.cs`
  - Método `AreLightsOn()`: líneas 47–51: `return phase == DayPhase.Night || phase == DayPhase.DeepNight;`
- **Evidencia:** `AreLightsOn` devuelve `true` solo en fases `Night` y `DeepNight` (20:30–05:00). Devuelve `false` en `Day` (08:30–18:00), `Dawn` (05:00–08:30) y `Sunset` (18:00–20:30). Por tanto `Entrance_WarmLight` (y el resto de `nightLights`) se desactiva durante el día.
- **Veredicto:** Confirmado: al llegar el día `Entrance_WarmLight` se apaga. Se crea con `sortingOrder = -35` (detrás de todo, decorativo ambiental) y no se asocia a estación de cocina, por lo que no infringe R10.

### 3.10 Comida en cocción / plato listo: sin tinte nocturno forzado sobre el color base

**Estado:** REAL (cumple la directiva)

- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
  - `SpawnCookingPhaseVisual()` líneas 506–521: asigna `sharedMaterial = unlitFood`, `sortingOrder = 9` / fallback, **sin asignar `sr.color`** → conserva el color del sprite de la receta (color diurno).
  - `BurnDish()` línea 485: `finishedDish.dishRenderer.color = new Color(0.22f, 0.16f, 0.12f)` — **solo cuando el plato se quema** (`currentState = StationState.Burnt`). Es un estado de juego (quemado), no un tinte nocturno.
- **Archivo:** `Assets/_Projet/Scripts/Cooking/DishInstance.cs`
  - Líneas 191, 205, 221, 278: asignaciones de `dishRenderer.color` corresponden a estados de juego **refrigerado / criogénico / restaurado / congelado**, no a fase nocturna.
- **Archivo:** `Assets/_Projet/Scripts/Cooking/CookingStation.cs` líneas 149, 179, 257: asignaciones de `fxSR.color` afectan al FX de cocción (detrás de la estación, alfa 0.35), nunca a la comida.
- **Veredicto:** Ningún tinte nocturno forzado sobre comida/plato listo. El color diurno se conserva en estado normal. Cumple la directiva.

### 3.11 (Hallazgo adicional coherente) Microondas: FX detrás de la estación

**Estado:** REAL (coherente con R10)

- **Archivo:** `Assets/_Projet/Scripts/Cooking/MicrowaveStation.cs`
- **Método:** `EnsureRunningFXBehindStation()`
- **Líneas:** 53–75
- **Evidencia:** `fxRenderer.sortingOrder = behindOrder` donde `behindOrder = stationRenderer.sortingOrder - 1`; y si `fxRenderer.color.a > 0.45f` se reduce el alfa a 0.35 para no opacar.
- **Veredicto:** El microondas también sitúa su efecto luminoso detrás del mueble con alpha suave. Coherente con R10.

---

## 4. Hallazgos descartados (falsos positivos)

| Ítem inspeccionado | Por qué se descarta |
|--------------------|---------------------|
| `CookingStation.cs` línea 485 (`finishedDish.dishRenderer.color = new Color(0.22f, 0.16f, 0.12f)`) | Aparece solo en `BurnDish()` (`StationState.Burnt`): estado de juego "plato quemado", no tinte nocturno. Descarta como tinte nocturno. |
| `DishInstance.cs` líneas 191/205/278 (colores fríos/escarchados) | Estados de juego refrigerado/congelado, no vinculados a fase nocturna. Descarta como tinte nocturno. |
| `CookingStation.cs` líneas 149/179 (`fxSR.color = new Color(1f, 0.78f, 0.38f, 0.35f)`) | Color del FX de cocción (detrás de la estación, alfa bajo), no color de la comida. No opaca la interfaz de cocina. |
| `DayNightVisualController.cs` línea 93 (`Destroy(gameObject)`) | Patrón singleton en `Awake()`: destruye el GO duplicado, nunca el material compartido. |

---

## 5. Conclusión

Todos los puntos de verificación de TAREA REV_NOCHE_COCINA fueron comprobados contra el código fuente:

1. ✅ Glow de cocción detrás de la estación (`sortingOrder - 1`) — **REAL**
2. ✅ Comida en cocción nítida (`sortingOrder = 9` / `9` fallback) — **REAL**
3. ✅ `LightHalo` / `Station_NightEmber` excluidas de resolución de renderer de estación — **REAL**
4. ✅ Limpieza de halos residuales en estaciones de cocina — **REAL**
5. ✅ `SharedUnlitSpriteMaterial` estático, perezoso, única instancia, sin `Destroy` en `OnDestroy` — **REAL**
6. ✅ Uso compartido vía `sharedMaterial`, sin instanciación por objeto/frame — **REAL**
7. ✅ Plato listo sin tinte nocturno; color diurno conservado — **REAL**
8. ✅ `Entrance_WarmLight` se apaga de día (`AreLightsOn` falso en `Day`/`Dawn`/`Sunset`) — **REAL**
9. ✅ `MicrowaveStation` FX detrás de la estación — **REAL** (coherente)

No se encontró incumplimiento de la directiva de arte R10 ni del contrato de material compartido. Los únicos overrides de color detectados son estados de juego (plato quemado, refrigerado/congelado) y el color del FX detrás de la estación, ninguno de los cuales es un tinte nocturno sobre la comida ni opaca la interfaz de cocina.

**Veredicto general:** LOS CAMBIOS REVISADOS CUMPLEN CON LAS DIRECTIVAS. No se requieren modificaciones de código.

---

## 6. Restricciones del informe

Este documento es de solo lectura respecto al repositorio: es el único archivo escrito como parte de esta auditoría. No se alteró ningún script, escena, prefab, ScriptableObject ni asset del proyecto.
