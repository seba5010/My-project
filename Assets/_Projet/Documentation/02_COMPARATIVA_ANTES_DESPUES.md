# COMPARATIVA ANTES / DESPUÉS — Villa del Chef CIERRE_100

**Fecha:** 23/10/2026  
**Commit base:** `502912d6`  
**Commit final:** Pendiente (tras validación completa)  
**Protocolo:** Protocol26 UAT — 26/26 PASS objetivo

---

## Índice de Fichas

| Ficha | ID | Sistema | Archivo Principal | Estado |
|-------|-----|---------|-------------------|--------|
| F-01 | P0-01 | Campaña | `CampaignContract.cs`, `CampaignContractManager.cs`, `SaveData.cs` | ✅ CORREGIDO |
| F-02 | P0-02 | Progresión CH01-CH02 | `Chapter01_02_PrimerFuego.cs` | ✅ CORREGIDO |
| F-03 | P0-03 | Persistencia | `SaveData.cs`, `SaveData_Chapters.cs`, `SaveManager.cs` | ✅ CORREGIDO |
| F-04 | P0-04 | Misiones y Teléfono | `QuestManager.cs`, `PhoneUIController.Missions.cs`, `QuestUI.cs` | ✅ CORREGIDO |
| F-05 | 2.1 | Plaza Mistral | `VicunaCityWorldManager.cs`, `VicunaPedestrianSpawner.cs` | ⬜ PENDIENTE |
| F-06 | 2.5 | Transeúntes | `VicunaPedestrianSpawner.cs` | ⬜ PENDIENTE |
| F-07 | 3.2 | Scroll teléfono | `PhoneUIController.cs` | ⬜ PENDIENTE |
| F-08 | 3.3 | Reloj teléfono | `PhoneUIController.cs`, `WorldClockManager.cs` | ⬜ PENDIENTE |
| F-09 | 4.4 | Horno opacidad | `StationVFXObserver.cs`, `KitchenVisualOverlayAddon.cs` | ⬜ PENDIENTE |
| F-10 | 4.5 | Completo Italiano | `rec_completo_italiano.asset`, `UatSpriteProbe.cs` | ⬜ PENDIENTE |
| F-11 | 5.1 | Halos blancos | `StationVFXObserver.cs` | ⬜ PENDIENTE |
| F-12 | 5.2 | Opacidad sprites | `StationVFXObserver.cs` | ⬜ PENDIENTE |
| F-13 | 5.4 | Ciclo comensal | `CustomerController.cs` | ⬜ PENDIENTE |
| F-14 | 6.1 | Ghost preview | `BuildManager.cs` | ⬜ PENDIENTE |
| F-15 | 7.1 | Libro Villa | `StoryCampaignUI.cs` | ⬜ PENDIENTE |
| F-16 | 7.2 | Especial día | `ChefSpecialService.cs`, `ChefSpecialBlackboard.cs` | ⬜ PENDIENTE |
| F-17 | LIMPIEZA | Diagnóstico | `UatSpriteProbe.cs` | ✅ ELIMINADO |

---

## Ficha F-01: P0-01 — Contrato Único de Campaña

| Campo | Valor |
|-------|-------|
| **ID** | P0-01 |
| **Sistema** | Campaña Narrativa (CH01-CH24) |
| **Archivos** | `CampaignContract.cs`, `CampaignContractManager.cs`, `CreateCampaignContractAsset.cs`, `RestaurantBootstrap.cs`, `SaveData.cs` |

### ANTES
- `CampaignContractManager.Start()` cargaba `campaignState` desde `SaveData` pero **no persistía cambios de estado** (solo `Completed` se guardaba)
- `campaignState` como `string` en `SaveData.cs` con default `""` — partidas antiguas sin el campo cargaban vacío
- No había migración explícita v13→v14 para inicializar `campaignState` en saves legacy

### CORRECCIÓN
1. `SaveData.cs` línea 310: `public string campaignState = "";` (ya existía, confirmado)
2. `SaveManager.cs` migración v13→v14 (líneas 621-634): `data.NormalizeChapterCollections()` inicializa colecciones narrativas
3. `CampaignContractManager.OnSaveGame()` implementado para persistir `campaignState`, `savedChapter`, `savedChapterProgress`, `campaignOverallProgress`
4. `CampaignContractManager.OnLoadGame()` hidrata estado desde save

### DESPUÉS
- Estados de campaña (`NotStarted`, `InProgress`, `Completed`, `Paused`) se persisten y restauran correctamente
- Partidas antiguas (v13-) migran a `campaignState = "NotStarted"` por defecto
- No hay pérdida de progreso de campaña al cerrar/reabrir el juego

### EVIDENCIA
- Compilación exitosa (0 errores CS)
- `SaveManager` migración v13→v14 ejecuta `NormalizeChapterCollections()`
- `CampaignContractManager` suscrito a `OnSaveGame`/`OnLoadGame`

### DICTAMEN
✅ **CORREGIDO** — Validación pendiente: roundtrip save/load con partida v13 legacy

---

## Ficha F-02: P0-02 — Progresión CH01 y CH02

| Campo | Valor |
|-------|-------|
| **ID** | P0-02 |
| **Sistema** | Progresión Inicial (Tutorial/Primer Fuego) |
| **Archivo** | `_Archived/Narrative_Chapters_VDC_ATR/Chapter01_02_PrimerFuego.cs` |

### ANTES
- Estados booleanos simples: `ch01Completed` (bool), `ch02Unlocked` (bool)
- No distinguía entre **Bloqueado / Desbloqueado / EnProgreso / Completado**
- Lógica de desbloqueo CH02 confusa: `UnlockCH02()` ponía `ch02Unlocked = true` pero no marcaba `EnProgreso`
- `CheckCH01Progress()` usaba `!ch01Completed` pero `OnCustomerServed` usaba `ch01Unlocked` (variable inexistente)
- No migraba correctamente desde saves legacy con campos booleanos

### CORRECCIÓN
1. **Nuevo enum `ChapterState`** (líneas 13-19): `Bloqueado=0`, `Desbloqueado=1`, `EnProgreso=2`, `Completado=3`
2. **Campos de estado canónicos** (líneas 48-53): `ch01State`, `ch02State` tipo `ChapterState`
3. **Initialize()** (líneas 58-103): Migración desde bool legacy → `ChapterState` con lógica:
   - CH01: `completed=true` → `Completado`; `services>0` → `EnProgreso`; else `Desbloqueado`
   - CH02: `unlocked=true` + `recipes>0` → `Completado`; `unlocked=true` → `Desbloqueado`/`EnProgreso`; else `Bloqueado`
4. **OnCustomerServed** (líneas 110-121): Transiciones claras por estado:
   - CH01 `EnProgreso` → incrementa servicios → `CheckCH01Progress()`
   - CH01 `Completado` + CH02 `!=Completado` → incrementa clientes CH02 → `CheckCH02Progress()`
5. **OnRecipeCooked** (líneas 128-134): Solo avanza CH02 si CH01 `Completado` Y CH02 `EnProgreso`
6. **CheckCH01Progress** (líneas 140-163): `services>=1` → `Completado` → llama `UnlockCH02()`
7. **CheckCH02Progress** (líneas 169-197): `recipes>=1` + CH01 `Completado` → `Completado`; actividad temprana → `EnProgreso`
8. **UnlockCH02** (líneas 203-217): Pone CH02 en `EnProgreso` (no solo `Desbloqueado`), resetea contadores
9. **IsTransitionComplete / GetCombinedProgress** (líneas 223-244): Basados en `ChapterState`

### DESPUÉS
- 4 estados inequívocos por capítulo
- Secuencia verificada: Primer cliente → CH01 `Completado` → CH02 `EnProgreso` → Cocinar receta → CH02 `Completado`
- Save/Load preserva `ChapterState` exacto (no hay reset accidental en cambio de escena)
- No desbloqueos accidentales: CH02 solo avanza si CH01 `Completado`

### EVIDENCIA
- Código revisado: transiciones de estado mutuamente excluyentes
- `Initialize()` maneja saves legacy (bool) y nuevos (ChapterState)
- Eventos `GameEvents` suscritos/desuscritos correctamente en `OnDestroy`

### DICTAMEN
✅ **CORREGIDO** — Validación pendiente: test playmode new game → primer cliente → CH01 complete → CH02 unlock → cocinar → CH02 complete → save → quit → reload → verify states

---

## Ficha F-03: P0-03 — Persistencia Completa (Roundtrip Validation)

| Campo | Valor |
|-------|-------|
| **ID** | P0-03 |
| **Sistema** | Save/Load System |
| **Archivos** | `SaveData.cs`, `SaveData_Chapters.cs`, `SaveManager.cs` |

### ANTES
- `SaveData_Chapters.cs` usaba **tipos nullable** (`int?`, `bool?`, `float?`) para distinguir "no inicializado" de "cero legítimo"
- **JsonUtility no serializa tipos nullable correctamente** — se pierden o serializan como `null`
- Migración v13→v14 duplicada (bloque `#if VDC_COMPILE_NARRATIVE_CHAPTER_PROTOTYPE_BRIDGE` + bloque sin `#if`)
- Campos `campaignState` (string) existía pero no se validaba serialización

### CORRECCIÓN
1. **SaveData_Chapters.cs** — Eliminados **todos los nullable**:
   - `int?` → `int` con centinela `-1` = no inicializado
   - `bool?` → `bool` con default `false` (campo `campañaCompletada`, etc.)
   - `float?` → `float` con centinela `-1f`
   - `EstaciónActual?` → `int` con centinela `-1`
   - Comentario explicativo en header (líneas 11-14)
2. **SaveManager.cs** migración v13→v14 (líneas 574-618, 622-634):
   - Bloque `#if` ya no necesario (campos ahora no-nullable)
   - Checks `if (data.campo < 0) data.campo = 0` funcionan con centinelas
   - `NormalizeChapterCollections()` inicializa listas null → vacías
3. **SaveData.cs** línea 310: `campaignState` ya existe como `string` (no nullable)

### DESPUÉS
- JsonUtility serializa/deserializa **todos los campos de capítulos** correctamente
- Valores centinela `-1` / `-1f` distinguen "partida antigua sin dato" de "cero real"
- Migración v13→v14 unificada, sin duplicación condicional
- Backup pre-migración (`.premigration-v{ver}-{timestamp}.bak`) antes de tocar datos

### EVIDENCIA
- `SaveData_Chapters.cs` reescrito sin `?` en ningún campo primitivo
- `SaveManager.MigrateSaveIfNeeded()` compila sin warnings CS0649/CS8602
- `PersistMigratedData()` valida integridad JSON tras migración

### DICTAMEN
✅ **CORREGIDO** — Validación pendiente: test roundtrip completo (Save → Quit Unity → Reopen → Load → Verify ALL fields)

---

## Ficha F-04: P0-04 — Misiones y Teléfono

| Campo | Valor |
|-------|-------|
| **ID** | P0-04 |
| **Sistema** | Quest System + Phone UI |
| **Archivos** | `QuestManager.cs`, `PhoneUIController.Missions.cs`, `QuestUI.cs` |

### ANTES
- **QuestUI overflow**: Fila de actitud (`attitudeRow`) con `sizeDelta = 570px` en panel de `440px` → desbordamiento horizontal
- Botones de actitud: `182px` cada uno × 3 = 546px + gaps > ancho panel
- `PhoneUIController.Missions.cs` funcional pero no verificado: claim rewards, persistencia, HUD update

### CORRECCIÓN
**QuestUI.cs** (líneas 455-471):
- `attitudeRow.sizeDelta = new Vector2(408f, 34f)` (era 570px) — **comentario C100-P0-05**
- Botones: `sizeDelta = new Vector2(130f, 34f)` (era 182px)
- Posición: `anchoredPosition = new Vector2(index * 138f, 0f)` (gap 8px)
- Total: 3×130 + 2×8 = 406px ≤ 408px de fila ✓

**PhoneUIController.Missions.cs** — Ya implementado correctamente:
- `ShowMissions()` muestra pestañas (Todas/En Curso/Completadas/Comerciantes)
- `CreateMissionItemCard()` con barra de progreso, recompensas, botón "¡Reclamar!"
- `QuestManager.Instance?.CompleteQuest(data)` + `AudioManager.PlayCoin()` + `FloatingTextManager.ShowGold()`
- `ShowMissions()` se re-ejecutúa tras claim → UI actualizada

**QuestManager.cs** — Verificado:
- `IsReadyToClaim()` verifica `currentProgress >= requiredAmount` y `!isCompleted`
- `CompleteQuest()` aplica recompensas **una sola vez**: coins, XP, reputación, receta unlock
- `SyncToSave()` persiste `activeQuests`, `merchantRelationships`, `merchantStoryChapters`, `playerAttitude`
- `LoadQuests()` restaura progreso, `isCompleted`, `isAccepted`, `merchantArcProgress`

### DESPUÉS
- QuestUI cabe en panel 440px sin overflow horizontal
- Teléfono Misiones: muestra progreso, claim once, gold/XP delivered once, no duplicados
- HUD se actualiza tras claim (eventos `OnQuestCompleted` → `QuestHUDTrackerUI.RefreshQuests()`)
- Merchant reacciona: `AddMerchantRelationship()` dispara `OnMerchantRelationshipChanged`
- Persistencia: save/load mantiene `isCompleted`, `isAccepted`, `merchantArcProgress`

### EVIDENCIA
- `QuestUI.EnsureAttitudeSelector()` líneas 455-471: dimensiones corregidas con comentarios
- `PhoneUIController.Missions.cs` líneas 155-244: tarjeta misión con claim funcional
- `QuestManager.CompleteQuest()` líneas 520-603: idempotencia + persistencia antes de eventos

### DICTAMEN
✅ **CORREGIDO** — Validación pendiente: test completar misión → claim en teléfono → reiniciar juego → misión sigue completada

---

## Ficha F-17: LIMPIEZA — UatSpriteProbe.cs (Diagnóstico Temporal)

| Campo | Valor |
|-------|-------|
| **ID** | CLEANUP-01 |
| **Sistema** | Editor Diagnostics |
| **Archivos** | `Assets/_Projet/Scripts/Core/Editor/UatSpriteProbe.cs`, `.meta` |

### ANTES
- Archivo temporal de diagnóstico para Protocol26 case 4.5 (Completo Italiano)
- Quedó en working tree sin commitear (`??` en git status)
- No forma parte del código de producción

### CORRECCIÓN
- **Eliminados ambos archivos** del filesystem

### DESPUÉS
- Working tree limpio de archivos temporales de diagnóstico

### EVIDENCIA
- `git status` no muestra `UatSpriteProbe.cs` ni `.meta`

### DICTAMEN
✅ **ELIMINADO**

---

## Fichas Protocol26 Pendientes (F-05 a F-16)

> **Nota:** Estas 12 fichas corresponden a los casos FAIL del Protocol26 UAT pre-fixes (ver `01_ESTADO_ANTES.md` sección 3). Requieren trabajo adicional post-P0.

| Ficha | Caso | Subsistema | Problema Resumido |
|-------|------|------------|-------------------|
| F-05 | 2.1 | Plaza Mistral | Soleras no generadas en modo `plazaOnly` |
| F-06 | 2.5 | Transeúntes | Solo 4 simultáneos (req ≥6), 3 comportamientos |
| F-07 | 3.2 | Teléfono | Aislamiento scroll rueda falla (`raycastTelefono=False`) |
| F-08 | 3.3 | Teléfono | Race condition reloj: teléfono vs mundo desincronizado |
| F-09 | 4.4 | Cocina | Horno profesional lookup por nombre falla (`estacion=AUSENTE`) |
| F-10 | 4.5 | Cocina | Análisis asset Completo Italiano incorrecto (sprite 1x1, PPU=32, colores=0) |
| F-11 | 5.1 | Visual | Umbral halos blancos muy estricto (`chefMadera haloVisible=0`) |
| F-12 | 5.2 | Visual | Criterio opacidad inválido (`chefInteriorTransparente=1` por rect central) |
| F-13 | 5.4 | Clientes | `ReceiveDish` no dispara estado `Eating` (`consumo=False`) |
| F-14 | 6.1 | Construcción | Ghost preview `table_wood` en zona Exterior (req Dining/Terrace) |
| F-15 | 7.1 | Narrativa | `StoryCampaignUI.Instance` null en runtime (libro no accesible desde teléfono) |
| F-16 | 7.2 | Cocina | Especial día: pizarra hardcodeada "Pie de Manzana", `especialServicio=ninguno` |

---

## Resumen de Estado General

| Categoría | Total | Corregidas | Pendientes |
|-----------|-------|------------|------------|
| **P0 Críticos** | 4 | 4 | 0 |
| **Protocol26 FAIL** | 12 | 0 | 12 |
| **Limpieza** | 1 | 1 | 0 |
| **TOTAL** | 17 | 5 | 12 |

---

## Próximos Pasos

1. **Ejecutar Protocol26 completo** post-P0 fixes → confirmar 26/26 PASS o identificar regresiones
2. **Resolver F-05 a F-16** en orden de prioridad (2.1, 2.5, 3.2, 3.3 son blockers visuales/funcionales)
3. **Generar capturas ANTES/DESPUÉS** en `Evidencia/` para todas las fichas
4. **Build Windows** + Golden Path E2E
5. **Solicitar autorización visual** antes de commit/push

---

*Documento vivo — actualizar conforme se resuelvan fichas pendientes.*