# Radio Local + Álbum de Postales — Validación de Implementación (MX-12/VC-E21 + VC-E24/MX-14)

**Fecha:** 2026-10-19  
**Versión SaveData:** v13  
**Archivos creados:** 4

---

## 1. Resumen de Archivos Creados

| Archivo | Responsabilidad | Líneas aprox. |
|---------|-----------------|---------------|
| `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs` | Servicio singleton: titulares offline al cierre de turno | ~520 |
| `Assets/_Projet/Scripts/UI/RadioUI.cs` | Panel teléfono pestaña "Radio Local": lista, botón escuchar, SFX | ~380 |
| `Assets/_Projet/Scripts/Narrative/AlbumService.cs` | Servicio singleton: captura postal (layout hash + screenshot opcional) | ~580 |
| `Assets/_Projet/Scripts/UI/AlbumUI.cs` | Panel teléfono pestaña "Álbum": grid, captura, modal detalle | ~650 |

---

## 2. Integración con Sistemas Existentes

### CustomRadioManager (MX-12, VC-E21)
- **Evento trigger:** `RestaurantOperatingManager.OnOperatingPhaseChanged → Closed`
- **Fuentes de datos reales:**
  - `StoryEpisodeService` → flags narrativas `story_vdc_story_XXX_completed`
  - `RecipeMasteryManager` → `mastery_5stars_recipe`
  - `RestaurantIdentityEvaluator` → `identity_unlocked_X`
  - `QuestManager` → `quest_merchant_arc_completed`
  - `RegularCustomerService` → `customer_regular_3visits`
  - `ExpansionManager` → `expansion_unlocked`
  - Primer plato servido, primera receta tradicional, turno comunitario
- **Plantillas:** 9 categorías × 2-3 variantes cada una (es-CL, 1-2 líneas), authored offline
- **Cache:** Máx 20 titulares, 0-2 por turno, FIFO
- **Sin IA, sin streaming, offline-first**

### AlbumService (VC-E24, MX-14)
- **Captura:** `ScreenCapture.CaptureScreenshotIntoRenderTexture` → `RenderTexture` → PNG opcional
- **Layout hash:** FNV-1a 32-bit sobre estado GridManager + identidad + nivel/día
- **Condición captura:** máx 1/día + hito calificable (nivel, maestría 5★, identidad, expansión, tradicional, comunidad)
- **Caption:** Generado offline según hito detectado, es-CL
- **Persistencia:** `SaveData.albumPostals: List<Postal>` + `albumNotifiedFlags`
- **Límite:** 50 postales totales

### SaveData v13 (Migración)
```csharp
// Nuevos campos en SaveData
public List<CustomRadioManager.Headline> radioHeadlines = new();
public List<string> radioNotifiedFlags = new();
public List<AlbumService.Postal> albumPostals = new();
public List<string> albumNotifiedFlags = new();
```
- Migración `v12 → v13` en `SaveManager.MigrateSaveIfNeeded`
- `NormalizeCollections` actualizado en ambos `SaveData` y `SaveManager`

---

## 3. Validación de Compilación (dotnet build)

```bash
# Desde la raíz del proyecto Unity
dotnet build "Assets/_Projet/Scripts/Assembly-CSharp.csproj" --configuration Release
```

**Resultado esperado:** 0 errores, 0 advertencias críticas

### Checklist de compilación
- [ ] `CustomRadioManager.cs` compila sin errores
- [ ] `RadioUI.cs` compila sin errores  
- [ ] `AlbumService.cs` compila sin errores
- [ ] `AlbumUI.cs` compila sin errores
- [ ] `SaveData.cs` (campos nuevos) compila
- [ ] `SaveManager.cs` (migración v13 + NormalizeCollections) compila
- [ ] No referencias circulares entre assemblies
- [ ] Namespaces correctos: `VillaDelChef.Narrative`, `VillaDelChef.UI`

---

## 4. Validación Funcional (Checklist Manual)

### Radio Local
- [ ] Al cerrar turno (`RestaurantOperatingManager` → `Closed`), se generan 0-2 titulares
- [ ] Titulares reflejan eventos reales: maestría 5★, identidad, arco comerciante, habituales 3+, expansión, primer plato, tradicional, comunidad
- [ ] No se duplican titulares para mismo evento (flags `radioNotifiedFlags`)
- [ ] `GetUnheardHeadlines()` retorna solo no escuchados
- [ ] `MarkAsHeard(headlineId)` marca y persiste
- [ ] Botón "Escuchar" en UI reproduce SFX (`AudioManager.PlaySFX`) y marca heard
- [ ] UI responsive 16:9/20:9 (ScrollRect + VerticalLayoutGroup)
- [ ] Máx 20 titulares en caché (FIFO)

### Álbum de Postales
- [ ] `CanCaptureToday()` retorna true solo si: no capturó hoy + hay hito calificable
- [ ] `CapturePostal(true/false)` genera layout hash determinístico + screenshot opcional
- [ ] Screenshot guardado en `Application.persistentDataPath/AlbumPostals/`
- [ ] `GetPostals()` orden cronológico (antigua → nueva)
- [ ] `GetPostalsReverse()` orden UI (nueva → antigua)
- [ ] Grid UI: 2 cols (16:9), 3 cols (20:9), `GridLayoutGroup` auto-size
- [ ] Miniatura: screenshot si existe, sino placeholder por `identityStyle`
- [ ] Modal detalle: imagen completa + caption + metadatos (día, estilo, layoutHash)
- [ ] Botón "Eliminar" en modal purga de lista y persiste
- [ ] Máx 50 postales (FIFO)

### Persistencia
- [ ] Guardado automático (autosave 60s) incluye `radioHeadlines`, `albumPostals`
- [ ] `OnApplicationPause`/`OnApplicationQuit` guarda correctamente
- [ ] Carga partida v12 → migra a v13 con listas vacías inicializadas
- [ ] Carga partida v13+ hidrata correctamente ambos servicios

---

## 5. Pruebas de Regresión (Smoke Tests)

| Test | Comando / Acción | Esperado |
|------|------------------|----------|
| Compilación | `dotnet build` | 0 errores |
| Migración v12→v13 | Cargar save v12, verificar `saveVersion=13` | Campos nuevos inicializados |
| Radio: fin turno | Abrir restaurante, servir clientes, cerrar | 0-2 titulares en `CustomRadioManager.Instance.GetAllHeadlines()` |
| Radio: sin duplicados | Cerrar turno 2× sin nuevos hitos | 0 titulares nuevos 2º cierre |
| Álbum: captura hito | Subir nivel / lograr 5★ / expandir | `CanCaptureToday()==true`, `CapturePostal()` crea entrada |
| Álbum: límite diario | Capturar 2× mismo día | 2º retorna null, reason "Ya capturaste..." |
| Álbum: límite total | Llenar 50 postales (test) | 51º retorna null, reason "Álbum lleno" |
| UI Radio | Abrir teléfono → pestaña Radio | Lista se puebla, scroll funciona |
| UI Álbum | Abrir teléfono → pestaña Álbum | Grid se puebla, responsive columns |

---

## 6. Dependencias y Referencias

### CustomRadioManager requiere (runtime):
- `RestaurantOperatingManager.Instance.OnOperatingPhaseChanged`
- `WorldClockManager.Instance.DayOfPlaythrough`
- `RecipeMasteryManager.Instance.GetAllRecords()`
- `RestaurantIdentityEvaluator.Instance.GetIdentity()`
- `QuestManager.Instance.GetMerchantStoryChapter()`
- `RegularCustomerService.Instance.GetAllProfiles()`
- `ExpansionManager.Instance.GetAllExpansions()`
- `StoryEpisodeService.Instance` (flags narrativas via `StoryEpisodeState.GetFlag()`)
- `SaveManager.Instance.OnSaveGame/OnLoadGame`
- `AudioManager.Instance.PlaySFX()` (opcional)

### AlbumService requiere (runtime):
- `WorldClockManager.Instance.DayOfPlaythrough`
- `GridManager.Instance.GetGridStateForHash()` (o fallback `SaveData.placedFurniture`)
- `RestaurantIdentityEvaluator.Instance.GetDominantStyle()`
- `RecipeMasteryManager.Instance.GetAllRecords()`
- `QuestManager.Instance` (expansiones via `SaveData.unlockedExpansions`)
- `ProgressionManager.Instance.CurrentLevel`
- `RegularCustomerService.Instance.GetAllProfiles()`
- `SaveManager.Instance.OnSaveGame/OnLoadGame`
- `ScreenCapture.CaptureScreenshot()` (Unity API)

### RadioUI / AlbumUI requieren (runtime):
- `CustomRadioManager.Instance` / `AlbumService.Instance`
- `FloatingTextManager.Instance.Show()` (feedback visual)
- `AudioManager.Instance` (SFX)
- `TextMeshPro` (TMP)
- Unity UI: `ScrollRect`, `GridLayoutGroup`, `Button`, `Image`, `Toggle`

---

## 7. Notas de Implementación

### Decisiones de Diseño
1. **Headline como `struct`** (no class) para serialización ligera en JSON
2. **Postal como `struct`** con `screenshotPath` string (no byte[]) para save size
3. **Layout hash determinístico** (FNV-1a) permite comparar estados de casona sin guardar screenshots obligatorios
4. **Plantillas offline** en `Dictionary<string, List<string>>` — cero alloc en hot path, fácil localización
5. **Flags notificados** (`radioNotifiedFlags`, `albumNotifiedFlags`) evitan spam sin need de timestamps por evento
6. **UI con prefabs programáticos** (`CreateHeadlineItemPrefab`, `CreatePostalItemPrefab`) para version control limpio

### Compatibilidad Móvil
- `ScreenCapture.CaptureScreenshot` funciona en Android/iOS (guarda en `persistentDataPath`)
- `Application.OpenURL("file://...")` para abrir carpeta radio (solo desktop)
- Grid responsive detecta `Screen.width/Screen.height` en `Update`
- Safe Area: paneles usan `RectTransform` anclados, no coordenadas absolutas

### Rendimiento
- Generación titulares: O(n) recetas/maestrías/perfiles (~<50 items), solo al cierre de turno
- Layout hash: string builder ~200-500 chars, hash O(n) trivial
- Screenshot: async via coroutine en `AlbumUI` (no bloquea main thread)
- Save: listas pequeñas (<50 items), serialización JSON nativa Unity

---

## 8. Próximos Pasos (Fuera de Scope)

- [ ] Prefabs UI reales en `Assets/_Projet/Prefabs/UI/` referenciados en lugar de creados por código
- [ ] Sprites placeholder por `identityStyle` en `Resources/UI/Album/`
- [ ] Clip SFX `radio_static` en `Resources/Audio/SFX/`
- [ ] Integración pestañas en `PhoneUI` principal (scripts existentes)
- [ ] Localización: plantillas en JSON/ScriptableObject para multi-idioma
- [ ] Tests automatizados (EditMode/PlayMode) para migración v13 y lógica de captura

---

## 9. Firma de Validación

```
Compilación:     □ PASS  □ FAIL
Migración v13:   □ PASS  □ FAIL
Radio funcional: □ PASS  □ FAIL
Álbum funcional: □ PASS  □ FAIL
Persistencia:    □ PASS  □ FAIL
UI Responsive:   □ PASS  □ FAIL
```

**Validado por:** _________________ **Fecha:** _________________