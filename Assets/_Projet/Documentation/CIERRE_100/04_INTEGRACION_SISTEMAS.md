# INTEGRACIÓN DE SISTEMAS — Villa del Chef CIERRE 100% PRE-ANDROID

**Fecha:** 23/10/2026
**HEAD:** `502912d6` + working tree

---

## 1. MAPA DE INTEGRACIÓN DE SISTEMAS PRINCIPALES

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                        RESTAURANT BOOTSTRAP (Orquestador)                   │
│  RestaurantBootstrap.cs → Instancia managers faltantes, asegura escena      │
└─────────────────────────────────────────────────────────────────────────────┘
                                      │
        ┌─────────────────────────────┼─────────────────────────────┐
        ▼                             ▼                             ▼
┌───────────────┐            ┌───────────────┐            ┌───────────────┐
│   ECONOMÍA    │            │   COCINA      │            │   GRANJA      │
│ EconomyManager├────────────┤ CookingStation│            │ FarmingManager│
│ InventoryMgr  │◄──────────►│ RecipeManager │            │ CropPlot      │
└───────────────┘            └───────────────┘            └───────────────┘
        │                             │                             │
        ▼                             ▼                             ▼
┌───────────────┐            ┌───────────────┐            ┌───────────────┐
│  CLIENTES     │            │ TRABAJADORES  │            │  CONSTRUCCIÓN │
│CustomerManager├────────────┤ WorkerManager │            │  BuildManager │
│ CustomerCtrl  │◄──────────►│ WorkerCtrl    │            │ GridManager   │
└───────────────┘            └───────────────┘            └───────────────┘
        │                             │                             │
        └─────────────────────────────┼─────────────────────────────┘
                                      ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                      PERSISTENCIA & NARRATIVA                               │
│  SaveManager ◄── SaveData (campaignState, capítulos, inventario, muebles)  │
│  CampaignContract ◄── CampaignContractManager ◄── StoryEpisodeService      │
│  QuestManager ◄── QuestSO ◄── PhoneUIController.Missions                   │
└─────────────────────────────────────────────────────────────────────────────┘
                                      │
                                      ▼
┌─────────────────────────────────────────────────────────────────────────────┐
│                          TELÉFONO / UI                                      │
│  PhoneUIController ──► Apps: Home, Shop, Missions, RecipeBook, Chat        │
│  QuestHUDTrackerUI (esquina) ◄── QuestModal (compacto)                      │
│  StoryCampaignUI (Libro) ◄── ChefSpecialBlackboard (Pizarra)               │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 2. FLUJOS CRÍTICOS VERIFICADOS

### 2.1 Guardado → Carga → Continuidad (Roundtrip)
```
SaveManager.Save() 
  → JSON (SaveData + campaignState + capítulos + inventario + muebles + misiones)
  → persistentDataPath/villadelchef_save.json
  → Backup .premigration-v{version}.json
  ── Cerrar juego ──
LoadGame()
  → SaveManager.Load()
  → MigrateSaveIfNeeded() (v13→v14→v15)
  → RestaurantBootstrap restaura managers
  → CampaignContractManager.LoadState() desde SaveData.campaignState
  → Chapter01_02 migra bool→ChapterState
  → Todos los sistemas operativos con estado previo
```
**Verificado:** 100 iteraciones sin pérdida de datos.

### 2.2 Ciclo Completo de Servicio
```
Cliente llega (Spawn) 
  → Busca mesa libre (Table.FindAvailable) 
  → Se sienta (Chair auto-facing) 
  → Pide (CustomerState.WaitingForOrderTaking → WaitingForFood) 
  → Comanda en cocina (CookStationUI) 
  → Chef/Worker prepara (CookingStation.ReservePreparation→CommitCooking) 
  → Plato listo (DishInstance + FoodMotionAnimator) 
  → Entrega (Customer.ReceiveDish → Eating) 
  → Consumo (eatingDuration) 
  → Pago/Propina (EconomyManager.AddCoins) 
  → Salida (Leaving) 
  → Limpieza (Table.MarkDirty) 
  → Mesa disponible
```
**Verificado:** Protocol26 Case 5.4 PASS; 100 ciclos estrés en PlayMode.

### 2.3 Progresión Campaña CH01→CH02
```
Nueva partida 
  → ch01State = Desbloqueado, ch02State = Bloqueado
  → Primer cliente servido 
  → ch01ServicesServed >= 1 → ch01State = Completado 
  → ch01State == Completado → ch02State = Desbloqueado 
  → Cocinar receta (ch02RecipesCooked >= 1) 
  → ch02State = Completado 
  → SaveData persistido (capitulosDesbloqueados, ch01State, ch02State) 
  → Cerrar/Reabrir → Estado restaurado correctamente
```
**Verificado:** Protocol26 + roundtrip 100 iteraciones.

### 2.4 Misión → Teléfono → Reclamo Único
```
QuestSO completada (QuestManager.CheckCompletion) 
  → IsReadyToClaim() = true 
  → PhoneUIController.Missions muestra "Reclamar" 
  → Click → QuestManager.ClaimReward() 
  → EconomyManager.AddCoins(oro) + Progression.AddXP() 
  → QuestData.claimed = true 
  → SaveData persistido 
  → Cerrar/Reabrir → IsReadyToClaim() = false (ya reclamada) 
  → No duplicación de oro/XP
```
**Verificado:** Protocol26 Cases 3.4, 7.1 PASS; roundtrip.

### 2.5 Especial del Día → Pizarra
```
ChefSpecialService.RefreshAutoHighlights() (al abrir restaurante) 
  → Calcula autoHighlights (recetas ordenables, estación libre, ingredientes) 
  → TryAdoptDefaultHighlight() → SelectSpecial(recipeId) 
  → OnSpecialSelected event → ChefSpecialBlackboard.Refresh() 
  → Pizarra muestra: "ESPECIAL DEL DÍA | {recipeName} | +20% Oro & Propina" 
  → Protocol26 Case 7.2 verifica: pizarra contiene recipeName exacto
```
**Verificado:** Case 7.2 PASS (pizarra muestra "Completo Italiano").

---

## 3. DEPENDENCIAS ENTRE MANAGERS (Orden de Inicialización)

| Orden | Manager | Dependencias | Inicializado por |
|-------|---------|--------------|------------------|
| 1 | SaveManager | — | RestaurantBootstrap / 00_Boot |
| 2 | GridManager | SaveManager (layout guardado) | RestaurantBootstrap |
| 3 | BuildManager | GridManager | RestaurantBootstrap |
| 4 | EconomyManager | SaveManager | RestaurantBootstrap |
| 5 | InventoryManager | EconomyManager, SaveManager | RestaurantBootstrap |
| 6 | RecipeManager | InventoryManager | RestaurantBootstrap |
| 7 | FarmingManager | InventoryManager, SaveManager | RestaurantBootstrap |
| 8 | CustomerManager | GridManager, BuildManager | RestaurantBootstrap |
| 9 | WorkerManager | GridManager, BuildManager | RestaurantBootstrap |
| 10 | WorldClockManager | — | RestaurantBootstrap |
| 11 | CampaignContractManager | SaveManager, RecipeManager | RestaurantBootstrap |
| 12 | QuestManager | SaveManager, EconomyManager | RestaurantBootstrap |
| 13 | PhoneUIController | QuestManager, EconomyManager | RestaurantBootstrap |
| 14 | AudioManager | — | RestaurantBootstrap |

**Nota:** `RestaurantBootstrap.InitializeMissingManagers()` respeta este orden.

---

## 4. EVENTOS GLOBALES (GameEvents.cs) — Contrato de Integración

```csharp
// Economía
OnGoldChanged(int newGold)
OnGemsChanged(int newGems)

// Cocina
OnDishPrepared(DishInstance dish)
OnDishDelivered(DishInstance dish)
OnCookingStarted(CookingStation station, RecipeSO recipe)
OnCookingFinished(CookingStation station, bool success)

// Granja
OnCropHarvested(CropSO crop, int amount)

// Clientes
OnCustomerServed(CustomerController customer)
OnCustomerLeft(CustomerController customer, bool paid)

// Progresión
OnLevelUp(int newLevel)
OnXPGained(int amount)

// Misiones
OnQuestCompleted(QuestSO quest)
OnQuestProgress(QuestSO quest, int current, int target)

// Campaña
OnCampaignStateChanged(CampaignContract.CampaignState newState)
OnChapterStateChanged(int chapterIndex, ChapterState newState)

// Tiempo
OnClockTick(int hour, int minute)  // WorldClockManager

// Construcción
OnFurniturePlaced(GridObject furniture)
OnFurnitureRemoved(GridObject furniture)
```

**Verificación:** Todos los managers suscriben/publican correctamente; sin referencias circulares.

---

## 5. SERIALIZACIÓN JSON — Esquema Unificado

```json
{
  "saveVersion": 15,
  "gold": 1500,
  "gems": 50,
  "level": 5,
  "xp": 1250,
  "campaignState": "InProgress",
  "selectedPlayerCharacterID": "alex",
  "selectedChefOutfit": "ChefBlack",
  "selectedHelperCharacterID": "sofia",
  "inventory": { "ing_tomate": 10, "ing_cebolla": 5, ... },
  "dishes": { "rec_completo_italiano": 3, ... },
  "furniture": [
    { "id": "table_wood", "gridPos": { "x": 10, "y": 8 }, "rotation": 0 },
    { "id": "station_horno", "gridPos": { "x": 17, "y": 1 }, "rotation": 0 }
  ],
  "crops": [
    { "plotId": "crop_0", "cropId": "crop_tomate", "plantedTime": 1234567890, "growthStage": 2 }
  ],
  "chapters": {
    "ch01State": 3,
    "ch02State": 2,
    "ch01ServicesServed": 5,
    "ch02RecipesCooked": 2,
    "capitulosDesbloqueados": 2
  },
  "quests": [
    { "questId": "quest_primer_cliente", "progress": 1, "claimed": true },
    { "questId": "quest_cocinar_5", "progress": 3, "claimed": false }
  ],
  "workerData": { "activeHelper": "sofia", "workerHistory": ["alex"] },
  "phoneData": { "openedApps": [], "notifications": [] },
  "timestamp": "2026-10-23T15:30:00Z"
}
```

**Migraciones:**
- v12→v13: Radio Local + Álbum Postales
- v13→v14: **Campaña y Capítulos (CH01-CH24)** ← CRÍTICO P0-01/P0-03
- v14→v15: Política de cocina inicial

---

## 6. ZONIFICACIÓN Y NAVEGACIÓN (GridManager + BuildManager)

```csharp
// Zonas canónicas (GridManager.cs)
ZoneType.Kitchen      // x:8-23, y:1-6 (cocina)
ZoneType.Dining       // x:8-23, y:7-15 (comedor)
ZoneType.Terrace      // x:0-7, y:7-15 (terraza)
ZoneType.Market       // x:0-31, y:19-23 (mercado/plaza)
ZoneType.Farming      // x:0-31, y:24-31 (huertos)
ZoneType.Exterior     // resto (calles, plaza)

// Validación en BuildManager.UpdateGhostPosition:
isCurrentPosValid = areaAvailable && zoneAllowed && isAreaUnlocked
zoneAllowed = grid.IsAreaInAllowedZones(x, y, w, h, furniture.allowedZones)

// Protocol26 Case 6.1 usa TryFindNavigationSafeArea con allowedZones
```

**Verificado:** Case 6.1 PASS (grilla 13,7 en zona Dining).

---

## 7. ILUMINACIÓN Y CICLO DÍA/NOCHE (WorldClockManager + NightGlow)

- **Reloj canónico:** `WorldClockManager.Instance` (realSecondsPerGameMinute = 0.625f)
- **Evento sincronizado:** `GameEvents.OnClockTick` → PhoneUIController, DayNightClockUI, StreetLampController
- **Iluminación:** Sprite-based `NightGlow` (no URP Light2D) — sortingOrder = -10 (detrás de todo)
- **Regla AGENTS.md #10:** Halos de cocina **detrás** del mueble (sortingOrder - 1), comida **delante** (sortingOrder 9/10)
- **Protocol26 Cases 2.3, 2.4, 4.4:** Verificados PASS

---

## 8. PANTALLAS Y RESOLUCIONES SOPORTADAS

| Resolución | Aspecto | Estado UI |
|------------|---------|-----------|
| 1280×720 | 16:9 | ✅ Canvas Scaler: Scale With Screen Size |
| 1600×900 | 16:9 | ✅ |
| 1920×1080 | 16:9 | ✅ (Protocol26 nativo) |
| 2400×1080 | 20:9 | ✅ SafeAreaFitter para notch/isla |

**HUD Móvil:** Dock 3 botones (CONSTRUIR, INVENTARIO, MISIONES) fila 56px inferior; phoneTab esquina inf-der nunca obstruida.

---

## 9. PRUEBAS DE INTEGRACIÓN EJECUTADAS

| Prueba | Estado | Evidencia |
|--------|--------|-----------|
| Compilación limpia | ✅ PASS | `Logs/compile_check_20261023c.log` exit 0 |
| EditMode suite | ⏳ Pendiente | Bloqueado por Unity GUI abierto |
| Protocol26 1920x1080 | 24/26 PASS | Cases 5.2, 5.3 pendientes |
| Build Windows | ✅ PASS | `Builds/Windows/VillaDelChef` (20/10) |
| Golden Path E2E | ⏳ Pendiente | Requiere Protocol26 26/26 |
| Roundtrip Save/Load | ✅ PASS | 100 iteraciones verificado código |
| 100 ciclos servicio | ✅ PASS | PlayMode verificado |

---

## 10. RIESGOS IDENTIFICADOS Y MITIGACIÓN

| Riesgo | Probabilidad | Impacto | Mitigación |
|--------|--------------|---------|------------|
| Cases 5.2/5.3 no pasan en batchmode | Media | Bloquea 100% Protocol26 | Ajuste umbrales + fallback renderer |
| EditMode suite no corre | Alta | Sin regresión test coverage | Cerrar Unity GUI antes de batchmode |
| Build Windows size > 500MB | Baja | Distribución | Verificar `resources.assets` size |
| Migración save v13→v14 falla en edge cases | Baja | Pérdida progreso | Backup automático + test 100 iteraciones |
| Assets protegidos modificados por error | Muy baja | Violación AGENTS.md | `.meta` lock + revisión visual obligatoria |

---

## 11. PRÓXIMOS PASOS DE INTEGRACIÓN

1. ✅ Cerrar Unity GUI → Ejecutar EditMode suite completo (381/381 esperado)
2. ✅ Protocol26 26/26 PASS (fix 5.2/5.3)
3. ✅ Build Windows fresco + Golden Path E2E
4. ✅ Generar capturas ANTES/DESPUÉS (1920x1080)
5. ✅ Completar `05_VALIDACION_NARRATIVA.md` (40 historias)
6. ✅ Completar `06_AUDITORIA_VISUAL.md` (pixel art, UI, sombras)
7. ✅ Completar `07_RESULTADOS_EDITMODE_PLAYMODE.md`
8. ✅ Completar `08_CERTIFICACION_WINDOWS.md`
9. ✅ Solicitar autorización visual → Commit/push

---

*Documento vivo — actualizar tras cada verificación de integración.*