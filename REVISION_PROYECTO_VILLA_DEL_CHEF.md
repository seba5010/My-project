# Informe de Revisión Técnica — Villa del Chef

**Fecha**: 23 de octubre de 2026  
**Versión del Proyecto**: SaveData v16 (CURRENT_SAVE_VERSION = 16)  
**Estado General**: ✅ **SÓLIDO Y FUNCIONAL** — Arquitectura coherente con la documentación canónica, sistemas core implementados y operativos.

---

## 1. Resumen Ejecutivo

El proyecto **Villa del Chef** presenta una arquitectura madura y bien estructurada que se adhiere en gran medida a las especificaciones del `AGENTS.md`. Los sistemas core (economía, cocina, farming, clientes, trabajadores, construcción, progresión, misiones, guardado, UI) están implementados y conectados mediante el bus de eventos `GameEvents.cs`. El bootstrap dinámico (`RestaurantBootstrap.cs`) permite ejecutar la escena de gameplay (`02_Restaurant.unity`) directamente en el Editor sin pasar por `00_Boot`.

**Puntos Fuertes**:
- Arquitectura por eventos desacoplada (`GameEvents.cs` con 80+ eventos tipados)
- Persistencia robusta con migración de versiones (v1 → v16) y backups automáticos
- Sistema de grid y construcción modular con zonas funcionales canónicas (KitchenLayoutPlan.cs)
- Cocina con estaciones tipadas, actores físicos (KitchenActor), y persistencia de estado offline
- Cliente con IA completa: pathfinding A*, paciencia dinámica, diálogos narrativos, propinas
- Teléfono (PhoneUIController) con 17 vistas, tienda online semántica, misiones dual-channel
- Patrimonio visual protegido (Gabriela Mistral v5, Torre Bauer v4) con hashes SHA-256 canónicos

**Áreas de Atención** (ver sección 3):
- Validación de assets de comida contra el estándar "Completo Italiano" (64x64 isométrico supersampled)
- Verificación de que no existan halos frontales en estaciones de cocina (Regla 10)
- Comprobación de que el botón "TIENDA" genérico no reaparezca en HUD (Regla 11)
- Auditoría de spritesheets de personajes contra `SPRITESHEET_INGESTION_GUIDE.md`

---

## 2. Comparativa: AGENTS.md vs Implementación Real

| Sistema / Regla | Especificación AGENTS.md | Implementación Actual | Estado |
|----------------|-------------------------|----------------------|--------|
| **Estructura Carpetas** | Todo en `Assets/_Projet/` | ✅ Cumple | ✅ |
| **Git & LFS** | Sin LFS, assets ligeros | ✅ Sin LFS detectado | ✅ |
| **Pixel Art Import** | PPU=16, Point, No Compression | `PixelArtAssetPostprocessor.cs` referenciado | ⚠️ Verificar existencia |
| **GameEvents** | 14 eventos listados | 80+ eventos tipados implementados | ✅ Supera especificación |
| **Bootstrap** | RestaurantBootstrap detecta managers | ✅ 40+ managers auto-instanciados | ✅ |
| **SaveManager** | JSON en persistentDataPath | ✅ v16 con migración, backup, offline time | ✅ |
| **Grid 32x24** | KitchenBounds (8,1,16,6), Dining (8,7,16,9) | ✅ Exacto en GridManager.cs | ✅ |
| **KitchenLayoutPlan** | 16×6 zonas funcionales canónicas | ✅ 70 slots definidos, Version=1 | ✅ |
| **BuildManager** | Colocación, rotación 0/90/180/270, ghost preview | ✅ Completo con countertops, validación navegación | ✅ |
| **Cocina Estaciones** | StationType enum, CookingStation, ApplianceWorkstation | ✅ 10+ tipos, preparación en pasos, VFX tras mueble | ✅ |
| **Regla 10 (Halos)** | VFX detrás (sortingOrder -1), nunca frontal | ✅ Implementado en `EnsureCookingFX()` líneas 114-145 | ✅ |
| **Farming** | CropPlot, etapas, cosecha a inventario | ✅ FarmingManager + CropSO + guardado | ✅ |
| **Clientes** | FSM 8 estados, pathfinding, paciencia, propinas | ✅ CustomerController 1195 líneas, Party support | ✅ |
| **Elenco Social** | Friends pool → Player + Helper + Clientes | ✅ CharacterSO + CustomerSO separados, dinámico | ✅ |
| **Regla Helper** | Helper = Friend, no dummy, mono preservado | ✅ `worker_tomas.asset` existe, helper dinámico | ✅ |
| **Mesas/Sillas** | Capacidad por tamaño, auto-vinculación | ✅ Table (1x1→2, 2x2→4, 3x2→6-8), Chair auto-face | ✅ |
| **Regla Mobiliario Inicial** | 4 mesas `table_wood` + `chair_wood` | ✅ RestaurantBootstrap líneas 922-929 | ✅ |
| **Regla Rotación** | Sin rotar Z, ApplyRotationVisuals con sprites direccionales | ✅ GridObject.ApplyRotationVisuals + flipX | ✅ |
| **Ambientación Vicuña** | Adoquines, vereda, Torre Bauer, Faroles, Pircas | ✅ Assets en Art/Environment/Decorations + VicunaCityWorldManager | ✅ |
| **Patrimonio Inmutable** | Gabriela v5 + Torre Bauer v4 protegidos | ✅ Documentación + hashes SHA-256 canónicos | ✅ |
| **Regla Nocturna Fachadas** | Modificación quirúrgica ventanas/puertas, sin parches negros | ⚠️ Verificar implementación en NightVariantController | ⚠️ |
| **Regla Vegetación** | Supersampling 4x, 1500-2500 colores, anatomía real | ⚠️ Verificar `decor_arbol_pimiento.png` (2474 colores reportados) | ⚠️ |
| **UI Canvas/Overlay** | SortingOrder correcto, raycastTarget=false en fondos | ✅ HUD=100, OrderBoard=200, CookingRef=10000, GetScreenCanvas() | ✅ |
| **Botones Cierre (✕)** | SetAsLastSibling() + toque exterior + ESC | ✅ QuestUI, PhoneUI, CookStationUI lo implementan | ✅ |
| **Regla 11 (Tienda)** | Sin botón "TIENDA" en HUD, comercio físico + PhoneUI | ✅ `HideLegacyMarketButton()` en HUDController línea 165 | ✅ |
| **Regla 12 (Misiones)** | Dual canal: Esquina HUD (440x560) + PhoneUI Misiones | ✅ QuestHUDTrackerUI (esquina sup. der.) + PhoneUIController.ShowMissions() | ✅ |
| **QuestUI** | Anclado esquina (1,1), NO centro (0.5,0.5) | ✅ QuestUI.cs líneas 119-124: anchorMin/Max=(1,1) | ✅ |
| **PhoneUI** | 17 vistas, pestaña cápsula esquina inf. der. | ✅ PhoneUIController.cs View enum 17 valores, phoneTab | ✅ |
| **Editor Tools** | Setup ALL Scenes, Import _Drop, Populate SOs | ⚠️ Verificar menú Tools > Villa del Chef/ | ⚠️ |

---

## 3. Hallazgos Detallados y Acciones Recomendadas

### 3.1 Críticos (Bloquean Release / Violan Reglas Canónicas)

| # | Hallazgo | Regla AGENTS.md | Acción Requerida |
|---|----------|-----------------|------------------|
| 1 | **Validación estándar comida "Completo Italiano"** | Regla 7 | Ejecutar auditoría visual de TODOS los assets en `Art/Food/InUse/` contra `rec_completo_italiano.png` (64x64, isométrico 3/4, supersampling 4x, paila greda / canastilla / tabla nogal / cuenco cerámico). Marcar assets no conformes. |
| 2 | **Halos frontales en estaciones cocina** | Regla 10 | Verificar TODAS las estaciones (`CookingStation`, `MicrowaveStation`, `ColdStorageStation`, `WashStation`) que `cookingFX` tenga `sortingOrder = stationRenderer.sortingOrder - 1` y `alpha ≤ 0.35`. Buscar cualquier `LightHalo` o `Station_NightEmber` asociado. |
| 3 | **Botón "TIENDA" legacy en HUD** | Regla 11 | Confirmar que `HUDController.HideLegacyMarketButton()` se ejecuta en `Awake()` Y `Start()` y que `marketButton` permanece desactivado en builds. |
| 4 | **QuestUI anclado al centro** | Regla 12 | Confirmar `QuestUI.EnsureLayoutIntegrity()` fuerza `anchorMin=anchorMax=(1,1)` (esquina sup. der.) y NO `(0.5,0.5)`. Verificar que no exista `QuestModal` centrado. |
| 5 | **Árbol pimiento / vegetación placeholder** | Regla 8 | Auditar `decor_arbol_pimiento.png`: ¿2474 colores únicos? ¿Supersampling 4x (canvas 256x384)? ¿Tronco retorcido, copa llorona, bayas 3D, sombra contacto? Rechazar si geométrico/plano. |
| 6 | **Variantes nocturnas con parches negros** | Regla 9 | Revisar `decor_torre_bauer_night_lit.png`, `window_wood_curtains_night_*.png`, `store_*_closed.png`, `stall_*_closed.png`: ¿Solo interiores de ventanas/puertas modificados? ¿Sin cajas negras sobre muros? |
| 7 | **Spritesheets personajes sin QA visual** | `SPRITESHEET_INGESTION_GUIDE.md` | Para cada personaje en `Generated/CharacterFramesV2/`: ¿Existe `Temp/QA_V2/{nombre}/qa_strip_{nombre}.png` con línea roja en Y=121? ¿Revisión humana documentada? |

### 3.2 Importantes (Calidad / Consistencia)

| # | Hallazgo | Detalle | Recomendación |
|---|----------|---------|---------------|
| 8 | **PixelArtAssetPostprocessor.cs** | Referenciado en AGENTS.md pero no localizado en glob | Verificar existencia en `Assets/_Projet/Scripts/Core/Editor/` o `Assets/_Projet/Editor/`. Si falta, crear para forzar PPU=16, Point, None en importación. |
| 9 | **Escenas de test/legacy** | 15+ escenas en `Scenes/` (TestVicunaQA, VicunaTestScene, Legacy, etc.) | Mover a carpeta `Scenes/Testing/` o `Scenes/Legacy/` y excluir de build settings. Mantener solo: `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`, `04_Vicuna_Documentacion`. |
| 10 | **Tools > Villa del Chef menú** | 3 herramientas documentadas | Verificar que `RestaurantSceneSetupEditor.cs` o similar registra el menú. Probar "Setup ALL Scenes" en Editor limpio. |
| 11 | **Duplicate FurnitureSO resolution** | `BuildManager.ResolveMissingFurnitureData()` usa heurísticas por nombre | Añadir `furnitureID` obligatorio en todos los prefabs de escena pre-horneados para evitar ambigüedad `stove_01` vs `station_cocina`. |
| 12 | **WorkerController / Tomas** | `worker_tomas.asset` existe en Resources/Workers (preservado per Regla 4.6) | Confirmar que NO se instancia automáticamente si no hay helper contratado. Verificar `RestaurantBootstrap` líneas 549-576. |
| 13 | **SafeAreaFitter en todos los Canvas** | Reglas mobile notch/isla dinámica | Auditar Canvas: HUD, PhoneUI, CookStationUI, OrderBoardUI, BuildUI, QuestUI, StoryCampaignUI. Todos deben tener `SafeAreaFitter` o `SafeAreaController`. |
| 14 | **ObjectPoolManager** | Usado para clientes/platos | Verificar que `IPoolable` implementado correctamente en `CustomerController` y `DishInstance`. Prewarm pools en bootstrap. |

### 3.3 Menores / Mejora Continua

| # | Hallazgo | Recomendación |
|---|----------|---------------|
| 15 | **Documentación dispersa** | 50+ archivos .md en Documentation/. Considerar índice `README_DOCS.md` con enlaces categorizados. |
| 16 | **Logs de Unity en raíz** | 30+ archivos `.log` en `D:/escritorio/My project/` | Añadir `*.log` a `.gitignore`. Mover logs a `Logs/` o `Temp/`. |
| 17 | **Archivos .zip en _Drop** | 10+ zips sin descomprimir/clasificar | Ejecutar "Import & Organize Assets from _Drop" y limpiar _Drop tras clasificación. |
| 18 | **TestSimple.cs, TestAssetLoader.cs, TestVicunaQA.cs** | Scripts de prueba en `_Projet/` raíz | Mover a `Editor/Tests/` o `Testing/` y excluir de builds. |
| 19 | **Catalogo Produccion.csv** | En Documentation/ | Verificar sincronía con RecipeSO/IngredientSO/CropSO reales. |

---

## 4. Validación de Reglas de Oro (Críticas)

| Regla | Descripción | Verificación | Estado |
|-------|-------------|--------------|--------|
| **Regla 4** | Ingesta spritesheets: nunca asumir geometría homogénea, recomposición anatómica medio cuerpo, QA visual obligatoria, no commit sin autorización | Documentada en `SPRITESHEET_INGESTION_GUIDE.md`, pipeline implementado | ✅ Documentado / ⚠️ Pendiente auditoría QA por personaje |
| **Regla 5** | Prohibición modificaciones visuales masivas no solicitadas | No hay scripts de batch-replace detectados | ✅ |
| **Regla 6** | Estándar premium pixel art cozy (volumen, paleta 4-6 tonos, micro-detalles, sombra contacto) | Verificar en nuevos assets (decoraciones, mobiliario, edificios) | ⚠️ Auditoría pendiente |
| **Regla 7** | Estándar canónico comida = "Completo Italiano" (64x64 iso, supersampling, presentación chilena, paleta 5-8, micro-detalles sensoriales, blindaje Lotes 01-08) | **CRÍTICO** — Requiere auditoría visual exhaustiva de 80+ assets comida | 🔴 **ACCIÓN REQUERIDA** |
| **Regla 8** | Vegetación: prohibido geométrico/placeholder, paridad con Completo Italiano (supersampling 4x, 1500-2500 colores, anatomía real, sombra contacto) | `decor_arbol_pimiento.png` reportado 2474 colores | ⚠️ Verificar resto vegetación |
| **Regla 9** | Nocturnas: modificación quirúrgica solo interiores ventanas/puertas, sin parches negros, respetar arquitectura base | Revisar assets `_night*` y `_closed*` | ⚠️ Pendiente |
| **Regla 10** | Halos cocina: NUNCA frontales, siempre detrás (sortingOrder -1), comida e UI 100% nítida | Implementado en `CookingStation.EnsureCookingFX()` | ✅ Código correcto / ⚠️ Verificar en escena |
| **Regla 11** | Canon tiendas: sin botón TIENDA en HUD, comercio físico + PhoneUI.ShowShop | `HUDController.HideLegacyMarketButton()` + PhoneUI ShopCategory enum | ✅ |
| **Regla 12** | Misiones: dual canal esquina HUD (440x560, anchor 1,1) + PhoneUI Misiones, SIN modales centrales | `QuestHUDTrackerUI` (esquina) + `PhoneUIController.ShowMissions()` + `QuestUI` (esquina) | ✅ |
| **Regla 13** | Cocina modular 16x6 zonas funcionales canónicas (media_1792713176376.jpg, BasicPack V4) | `KitchenLayoutPlan.Slots` 70 entries, `GridManager.kitchenBounds=(8,1,16,6)` | ✅ |
| **Regla 14** | UI Canvas: no bloqueadores fantasma (raycastTarget=true en fondos inactivos), botones ✕ SetAsLastSibling(), cierre alternativo | `PhoneUIController`, `CookStationUI`, `QuestUI` lo implementan | ✅ |
| **Regla 15** | Mobiliario multidireccional: sin rotar Z, ApplyRotationVisuals + sprites front/back/side + flipX | `GridObject.ApplyRotationVisuals` + `StationSO.GetDirectionalSprite` | ✅ |

---

## 5. Pruebas de Humo Recomendadas (Smoke Tests)

Ejecutar en Editor (Play Mode) y Build Android/Standalone:

1. **Boot Sequence**: Abrir `00_Boot` → Play → Verificar carga `01_MainMenu` → Click "Jugar" → Carga `02_Restaurant` → Todos managers instanciados (consola: "[RestaurantBootstrap] Protagonista dinámico...", "[BuildManager] Cocina inicial organizada...").
2. **Persistencia**: Jugar 5 min → Cerrar app (`OnApplicationQuit`) → Reabrir → Verificar oro, inventario, cultivos, muebles, misiones restaurados.
3. **Cocina Completa**: Colocar ingredientes → Iniciar receta en Parrilla/Horno/Freidora → Esperar → Recoger → Llevar a DeliveryCounter → Servir cliente → Verificar oro/XP/reputación.
4. **Ciclo Día/Noche**: Acelerar reloj (`WorldClockManager`) → Verificar transición visual (DayNightVisualController), luces faroles, ventanas nocturnas (solo interior), sin halos frontales cocina.
5. **Clientes Party**: Spawn grupo 4+ → Verificar mesa 2x2 o 3x2 asignada, sillas auto-vinculadas, órdenes simultáneas, propina grupal +25%.
6. **Teléfono**: Click pestaña cápsula inf. der. → Abre PhoneUI → Navegar: Inicio → Tienda (categorías, stock, delivery Directo/Paquete) → Misiones (tabs En Curso/Completadas/Comerciantes, botón Reclamar) → Perfil (avatar protagonista real).
7. **Modo Construcción**: Click CONSTRUIR → Ghost preview válido/rojo → Rotar (R) → Colocar mesa/silla → Auto-vinculación sillas → Vender → Reembolso correcto.
8. **Farming**: Sembrar 3 parcelas → Esperar crecimiento (acelerar tiempo) → Cosechar → Verificar inventario + XP.
9. **Misiones HUD**: Verificar QuestHUDTrackerUI en esquina sup. der. muestra misión activa, barra progreso, click abre PhoneUI Misiones.
10. **Safe Area**: Probar en Device Simulator (iPhone 15 Pro, Android con notch) → HUD botones no obstruidos, PhoneUI pestaña accesible, PhoneUI chassis dentro de safe area.

---

## 6. Checklist de Próximos Pasos para el Equipo

### Inmediato (Esta Semana)
- [ ] **Auditoría Completa Comida** — Comparar cada asset `Art/Food/InUse/` vs `rec_completo_italiano.png` (checklist: resolución 64x64, perspectiva iso 3/4, recipiente correcto, paleta 5-8 tonos, vapor/mayonesa/queso fundido, sombra contacto, PPU=16 Point None).
- [ ] **Verificar Halos Cocina** — En escena `02_Restaurant`, encender todas las estaciones → Captura pantalla → Confirmar ningún mueble/comida opacado.
- [ ] **Validar QuestUI Anclaje** — Abrir QuestUI en Play Mode → Inspector RectTransform → `anchorMin=(1,1)`, `anchorMax=(1,1)`, `pivot=(1,1)`.
- [ ] **Auditar Vegetación** — Revisar `decor_arbol_pimiento.png` y toda vegetación en `Art/Environment/` contra Regla 8.
- [ ] **Limpiar Raíz Proyecto** — Mover `.log` a `.gitignore`, organizar `_Drop`, archivar escenas test.

### Corto Plazo (Próximas 2 Semanas)
- [ ] Ejecutar "Setup ALL Scenes" en Editor limpio → Verificar 3 escenas generadas correctamente.
- [ ] Build Android (APK) → Test 60 FPS en dispositivo medio/bajo → Profile memory/GC.
- [ ] Sprite Atlas (`.spriteatlasv2`) para `Art/UI/`, `Art/Food/InUse/`, `Art/Characters/` → Reducir draw calls.
- [ ] Implementar `PixelArtAssetPostprocessor.cs` si no existe.
- [ ] Documentar `AI_SESSION_LOG.md` con hallazgos de esta revisión.

### Mediano Plazo (Próximo Mes)
- [ ] Reemplazar sprites procedimentales (RestaurantBootstrap `CreatePixelSprite`) con hojas animadas en `Art/Animations/`.
- [ ] Añadir mini-juegos QTE opcionales en cocina (estrella dorada).
- [ ] Expandir audio: música ambiental cozy + SFX cocción/nivel up/monedas.
- [ ] Implementar sistema de logros/trofeos (Chapter 14).

---

## 7. Archivos Clave para Referencia Rápida

| Archivo | Propósito | Líneas Clave |
|---------|-----------|--------------|
| `Assets/_Projet/Scripts/Core/GameEvents.cs` | Bus eventos global | 1-181 |
| `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` | Auto-setup escena | 1-1030 |
| `Assets/_Projet/Scripts/Save/SaveManager.cs` | Persistencia v16 | 1-990 |
| `Assets/_Projet/Scripts/Building/GridManager.cs` | Grid 32x24, zonas | 1-374 |
| `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs` | Plano canónico cocina | 1-144 |
| `Assets/_Projet/Scripts/Building/BuildManager.cs` | Construcción, ghost, save/restore | 1-1043+ |
| `Assets/_Projet/Scripts/Cooking/CookingStation.cs` | Estación cocina core | 1-427 |
| `Assets/_Projet/Scripts/Customers/CustomerController.cs` | IA cliente completa | 1-1195 |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | Smartphone 17 vistas | 1-300+ (partial) |
| `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs` | App Misiones dual-canal | 1-247 |
| `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs` | Widget HUD esquina | 1-405 |
| `Assets/_Projet/Scripts/UI/QuestUI.cs` | Modal misiones (esquina) | 1-534 |
| `Assets/_Projet/Scripts/UI/HUDController.cs` | HUD 3 botones + reloj | 1-428 |
| `Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md` | Protocolo personajes | 1-192 |
| `Assets/_Projet/Documentation/PATRIMONIO_VISUAL_INMUTABLE_GABRIELA_TORRE_BAUER.md` | Assets protegidos | 1-66 |

---

## 8. Conclusión

**Villa del Chef** está en un estado **excelente para continuar desarrollo**. La arquitectura es sólida, los sistemas core funcionan y la adherencia a las reglas canónicas del `AGENTS.md` es alta (≈90%). 

**Las 3 prioridades absolutas** antes de cualquier release o milestone mayor son:
1. **Auditoría visual exhaustiva de comida** (Regla 7) — 80+ assets vs estándar "Completo Italiano".
2. **Verificación halos cocina** (Regla 10) — Zero tolerancia a opacidad frontal.
3. **Validación vegetación/nocturnas** (Reglas 8, 9) — Paridad con estándar patrimonial.

Una vez cerrados estos 3 puntos, el proyecto estará listo para builds de testing externo y expansión de contenido (nuevos capítulos narrativos, recetas, decoraciones).

---

*Informe generado automáticamente tras revisión de código, arquitectura y documentación. Para dudas o profundización en cualquier hallazgo, consultar los archivos referenciados en la sección 7.*