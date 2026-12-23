# VDC-L3-07 · Milagros configurados y jugables

- **Tarjeta:** VDC-L3-07 (P0) — Milagros configurados y jugables (GDD §17, UAT-052).
- **Agente:** subq (SubQ Savant 1.4 Free) · **Fecha:** 2026-12-17 · **Estado:** ENTREGADA_PARA_REVISION
- **Alcance:** solo código y datos. Sin Unity, sin compilación, sin arte, sin escenas, sin `.meta` existentes, sin `SaveData.cs`.
- **Contexto de lanzamiento:** solo restaurante; la ciudad está bloqueada (`CityAccessConfig`). Todos los Milagros se activan y desbloquean dentro de `02_Restaurant` o desde el teléfono.

## 1. Archivos tocados

| Archivo | Tipo | Cambio |
|---|---|---|
| `Assets/_Projet/Scripts/Characters/PlayerController.cs` | C# | Nuevo helper estático `ApplyMiracleMoveMultiplier(baseSpeed, miracleManager)` y su uso en `MoveCharacter()`: el Milagro activo acelera al chef (Servicio Impecable ×1,3) y la fatiga breve lo frena (×0,85). Antes el multiplicador `movespeed` solo lo consumía el ayudante. |
| `Assets/_Projet/Scripts/Core/Editor/MiraclesEditModeTests.cs` | C# Tests (NUEVO) | 10 pruebas EditMode del contrato canónico, ciclo completo, fatiga, HUD, mentor y persistencia. |
| `Reports/L4_12/AGY/VDC-L3-07.md` | Informe | Este documento. |
| `Assets/_Projet/Documentation/AI_SESSION_LOG.md` | Bitácora | Entrada agregada al final (solo agregar). |

No se tocó ningún `.png`, `.meta`, escena `.unity`, `SaveData.cs`, `BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, `SuperficiesEditModeTests`, `HUDController`, `TouchInputManager`, `QuestHUDTrackerUI`, `LevelUpModalUI`, `DaySummaryUI`, `EconomySimulator`, `MainMenuAmbient*`, `Ambient*`, `RecipeDiscoveryWorldBootstrap`, `RestaurantSceneSetupEditor`, `DiningLayoutPlan` ni `QAGeometrico*`. Sin git.

## 2. Lo que ya existía (verificado, no duplicado)

La mayor parte del sistema estaba implementada y la revisé archivo por archivo:

- **Datos:** `MiracleSO.cs` define identidad, `duration`, `cooldown`, `fatigueDuration`, penalización de fatiga, multiplicadores de efecto y desbloqueo por hazaña (`unlockFeat`/`unlockFeatTarget`, `:69-79`). Los 4 `.asset` canónicos ya existen en `Resources/Miracles/` con `.meta` válido.
- **Lógica:** `MiracleManager.cs` cubre activación (`:174-232`), fatiga al terminar (`:235-250`), recarga (`:158-168`, `:194-198`), bloqueo de otro Milagro durante la fatiga (`:204-208`), multiplicadores (`:260-291`), desbloqueo por hazaña (`:321-346`), lectura de progreso (`:349-359`) y persistencia en los campos existentes de `SaveData` (`:454-481`).
- **HUD:** `RestaurantBootstrap.cs:400-404` instancia `MiracleManager`; `:545-606` crea el botón compacto abajo-izquierda (`150×56`), en móvil sobre el joystick (`y=230`) y en PC en `y=16`. `MiracleHUDButton.cs:107-138` muestra Disponible / Activo con cuenta regresiva / Fatiga / Recarga y `:118` apaga la imagen si no hay ícono (R27). `EnsureMiracleHUDButton` solo se ejecuta en `02_Restaurant` (`:101-107`).
- **Teléfono:** `PhoneUIController.Milagros.cs` lista el catálogo, muestra hazaña (`:205-210`), equipa (`:227-240`) y nunca deja íconos blancos (`:160-170`).
- **Consumo de efectos:** cocina `CookingStation.cs:189-191` (con tope ×1,6); oro/reputación `CustomerController.cs:1646-1663`; paciencia `:1764-1770`; XP `ProgressionManager.cs:60`; costo de ingredientes `PhoneShopModels.cs:67-70`; ayudante `WorkerController.cs:82-100`; contador del día `DayStatsTracker.cs:236`.
- **Mentor:** el mensaje de enseñanza usa `TutorialManager.MentorName` (`HUDController.cs:402-413`; valor en `TutorialManager.cs:40`), nunca un nombre fijo.
- **Persistencia:** `SaveData.cs:407-409` ya tenía `unlockedMiracles`, `miraclePoints` y `equippedMiracleID`; no se modificó.

## 3. Datos de los 4 Milagros del GDD §17.2

Todos con `unlockLevel: 1`, `miraclePointsCost: 0` (se obtienen por hazaña; plan §9.7), fatiga breve e ícono pixel art integrado en `Art/UI/Miracles/`.

| Milagro | Archivo | Duración | Recarga | Fatiga | Efecto principal | Hazaña |
|---|---|---|---|---|---|---|
| Manos Rápidas | `milagro_manos_rapidas.asset` | 15 s | 120 s | 6 s | cocina ×1,35 | 10 clientes |
| Enfoque Total | `milagro_enfoque_total.asset` | 20 s | 180 s | 8 s | cocina ×1,25 + 15 % crítico | 6 recetas |
| Servicio Impecable | `milagro_servicio_impecable.asset` | 20 s | 180 s | 8 s | movimiento ×1,30 + reputación ×1,15 | 50 clientes |
| Tiempo Lento | `milagro_tiempo_lento.asset` | 12 s | 300 s | 10 s | paciencia de clientes ×0,5 (nunca `Time.timeScale`) | nivel 8 |

La regla del GDD («un Milagro más fuerte exige más recarga y fatiga breve, no penalización larga») se cumple: Tiempo Lento es el más potente y el de mayor recarga, y la fatiga máxima es 10 s.

## 4. Qué hice en esta sesión

1. Revisé todo lo existente (`Miracle*`, `Milagro*`, `MiracleQuest`, teléfono, HUD, SaveData) antes de tocar nada; no dupliqué sistemas.
2. Completé el único efecto desconectado que encontré: `PlayerController.MoveCharacter()` no consultaba el Milagro activo. Ahora `ApplyMiracleMoveMultiplier` aplica `GetActiveMultiplier("movespeed")` al chef (también la fatiga ×0,85), de forma coherente con el ayudante y sin alterar `VelocidadParaEscena`.
3. Escribí `MiraclesEditModeTests.cs` con 10 pruebas nuevas que fijan el contrato de datos, el ciclo completo, el bloqueo en fatiga, los estados del HUD, el nombre configurable del mentor, la persistencia en los campos existentes y el desbloqueo sin ciudad.

## 5. Tests

`Assets/_Projet/Scripts/Core/Editor/MiraclesEditModeTests.cs` (categoría `VDC_L3_MIRACLES`):

1. `CanonicalCatalog_HasFourGddMiracles_WithDurationCooldownFatigueAndFeat` — los 4 IDs existen; duración, recarga y fatiga positivas; fatiga ≤ 10 s; hazaña asignada con objetivo > 0; costo 0.
2. `CanonicalMiracles_HaveDistinctGddEffects` — perfiles distintos y coherentes con el GDD; el más potente tiene más recarga.
3. `FullCycle_AvailableActiveFatigueCooldownAvailable` — disponible → activo → fatiga → recarga → disponible, con la recarga corriendo desde la activación.
4. `CannotActivateAnotherMiracle_DuringFatigue` — durante la fatiga no se activa otro; al terminar, sí (si no está en recarga).
5. `HudButton_ShowsAvailableActiveFatigueAndCooldown_AndHidesNullIcon` — estados visibles del botón y R27 (`Image.enabled = false` sin sprite).
6. `MentorTeachingMessage_UsesConfigurableMentorName` — el mensaje usa `TutorialManager.MentorName`, menciona fatiga y recarga, y tolera un Milagro nulo.
7. `FeatUnlocks_AllFourCanonical_UsingOnlyRestaurantSaveData` — con clientes/recetas/nivel del guardado se desbloquean los 4 sin abrir la ciudad.
8. `EquipAndPoints_PersistInExistingSaveDataFields` — equipado, puntos y desbloqueados se escriben en `SaveData` sin tocar su código.
9. `TiempoLento_Canonical_SlowsPatience_WithoutTouchingTimeScale` — la paciencia baja a la mitad y `Time.timeScale` sigue en 1.
10. `PlayerMoveMultiplier_AppliesServicioImpecable_AndFatiguePenalty` — ×1,3 con Servicio Impecable y ×0,85 en fatiga; sin gestor no cambia.

Unity EditMode: `NOT_RUN` en esta sesión (no se ejecutó Unity ni se compiló, según la regla del encargo).

## 6. Supuestos

- `MiracleManager` no está en la escena de pruebas: se instancia en el `SetUp` y se registra con `SetInstanceForTesting`; `SaveManager` se simula según R19.
- `Resources.LoadAll<MiracleSO>("Miracles")` devuelve los `.asset` canónicos (misma instancia compartida que usa el gestor).
- `RestaurantOperatingManager` no existe en las pruebas, por lo que el gestor considera el restaurante abierto (`MiracleManager.IsRestaurantOpen`).
- El botón del HUD se prueba como componente aislado (sus campos públicos), igual que en las pruebas móviles existentes.

## 7. Pendientes (no hechos por alcance o por ser arte)

- **Arte/VFX que falta (Codex):** los 4 Milagros canónicos no tienen `activationVFX` (aura de activación) ni `activationSFX`; el gancho ya existe y se salta si es nulo (`MiracleManager.cs:220-226`). El aura del personaje (`CharacterMiracleAura`) sí existe y es procedimental, detrás del personaje (R10).
- **Íconos faltantes en Milagros heredados:** `fuego_elqui`, `cosecha_dorada`, `gracia_culinaria` e `inspiracion_mistral` tienen `icon: null`; el teléfono y el HUD ya los ocultan sin cuadro blanco (R27).
- **Milagros heredados sin fuente de obtención:** esos 4 no tienen hazaña y solo se desbloquean con `miraclePoints`, que hoy nadie otorga en producción. El diseño los trata como bonus de temporada; decisión del propietario pendiente.
- **Discrepancia de documentación:** el plan §9.7 dice «el primero al dominar 3 recetas» y `DISENO_PROFUNDO_SISTEMAS_V1.md` fija 6 recetas para Enfoque Total (valor que hoy tiene el asset). No lo cambié sin decisión del propietario.
- **Efecto «platos perfectos»:** `MiracleSO.criticalChance` (15 % de Enfoque Total) no tiene consumidor porque no existe un sistema de calidad/crítico de platos; queda como gancho documentado.
- **QA Play Mode** de una jornada con los 4 Milagros y capturas 16:9/20:9 del HUD.
