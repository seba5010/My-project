# INTEGRACIÓN FINAL — Sistema de Campaña y Capítulos Narrativos (CH01-CH24)

**Fecha:** 20 de octubre de 2026
**Responsable:** OpenCode (dirección interina) con apoyo de sub-agentes
**Baseline:** `main@91d471121462fa263889e31c4a6cc24ad090fa3b`
**Alcance:** integración del sistema de 24 capítulos narrativos archivados en el proyecto principal, de forma aditiva y sin segunda fuente de verdad.

---

## 1. Estado de partida (verificado)

El paquete de capítulos existía como código en `_Archived/Narrative_Chapters_VDC_ATR/` (23 archivos `.cs` + `MASTER_UserStories_Status.md` que declaraba "309 historias verificadas, 0 errores"), pero:

- **Nunca compiló**: estaba aislado detrás de `#if VDC_COMPILE_NARRATIVE_CHAPTER_PROTOTYPE_BRIDGE` y fuera del `.csproj`.
- **No estaba en escena**: ningún `MonoBehaviour` instanciado, ningún `CampaignContract` asset.
- **No persistía**: los campos de `SaveData` que los capítulos leen/escriben no existían.
- **Faltaban eventos**: 14 eventos del bus esperado no estaban en `GameEvents` y 2 tenían firma incompatible.
- **Tenía bugs reales**: `[Tooltip("...")` sin corchete de cierre, `</return>` malformado, `<param nombreX">` sin `name=`, `new List<X>;` sin paréntesis, `CreateAssetMenu(menu=...)` en vez de `menuName=`, llaves desbalanceadas, namespaces `VillaDelChef.Recipes` inexistente, `CustomerSO.characterID` inexistente, `RecipeSO.IsComplete`/`baseGoldCost` inexistentes, y un duplicado `Chapter21` con doble codificación.

## 2. Trabajo ejecutado

| # | Acción | Resultado |
|---|--------|-----------|
| 1 | Movidos 23 capítulos de `_Archived/` a `Assets/_Projet/Scripts/Narrative/Chapters/` con nombres ASCII (GUID de `.meta` preservados) | OK |
| 2 | Restaurados los originales desde git y re-aplicadas correcciones de forma determinista (script `temp/fix_all_chapters.ps1`) | OK |
| 3 | `SaveData_Chapters.cs`: partial class con **120 campos** nullable derivados del uso real de los capítulos | OK |
| 4 | `SaveManager`: `CURRENT_SAVE_VERSION` 13 → **14** + bloque de migración v13→v14 con `NormalizeChapterCollections()` | OK |
| 5 | `ChapterGameEvents.cs`: bus narrativo con **21 eventos** de contrato tipificado | OK |
| 6 | `ChapterEventBridge.cs`: traduce los eventos reales de `VillaDelChef.Core.GameEvents` → bus narrativo (sin inventar datos) | OK |
| 7 | `ChaptersInitializer.cs`: instancia e inicializa **CH01–CH24** con el contrato de campaña | OK |
| 8 | `RestaurantBootstrap.EnsureCampaignSystem()`: crea `CampaignContractManager` + `ChapterEventBridge` + `ChaptersInitializer`; **eliminado el `#if` de prototipo** | OK |
| 9 | `CampaignContractManager`: `GetChapterIdForAct()`, `IsChapterUnlocked()`, `OnStoryCompleted()` | OK |
| 10 | `StoryEpisodeService.Activate()`: bloquea episodios cuyo capítulo no está desbloqueado; `Complete()` avanza el objetivo de campaña | OK |
| 11 | `CreateCampaignContractAsset.cs`: menú `Tools > Villa del Chef > Create Campaign Contract Asset` | OK |
| 12 | Bugs de los capítulos corregidos: sintaxis, namespaces, tipos inexistentes, firmas de eventos, llaves desbalanceadas | OK |

## 3. Verificación

```
dotnet build Assembly-CSharp.csproj        -> 0 errores (132 advertencias no bloqueantes)
dotnet build Assembly-CSharp-Editor.csproj -> 0 errores, 0 advertencias
```

Los 132 warnings son `CS0618` (API obsoleta), `CS0649` (campos asignados por serialización) y `UAC1001` de los propios capítulos: no impiden la compilación.

## 4. Correspondencia actos ↔ capítulos

| Acto | Historias JSON | Capítulo canónico |
|------|----------------|-------------------|
| I | `vdc_story_001..005` | CH01–CH02 |
| II | `vdc_story_006..010` | CH03–CH04 |
| III | `vdc_story_011..015` | CH05 |
| IV | `vdc_story_016..020` | CH06 |
| V | `vdc_story_021..025` | CH07–CH08 |
| VI | `vdc_story_026..030` | CH09 |
| VII | `vdc_story_031..035` | CH10 |
| VIII | `vdc_story_036..040` | CH11–CH12 |

## 5. Qué falta para que sea jugable (requiere Unity)

1. Abrir Unity 6000.6.2f1 → regenerar el `.csproj` (el actual es un artefacto local usado solo para verificación estática).
2. Ejecutar `Tools > Villa del Chef > Create Campaign Contract Asset` → genera `Resources/CampaignContracts/Default.asset`.
3. Abrir `02_Restaurant` y arrancar: `RestaurantBootstrap` instancia contrato, puente y los 24 capítulos.
4. **Play Mode**: Piloto 1 (historias 001–003) con capturas 16:9/20:9, regresión de comandas/paciencia, verificación de guardado v11→v14.
5. Confirmar en consola que no hay `NullReference` en la inicialización de capítulos (los capítulos asumen managers ya presentes).

## 6. Límites respetados

- Nada de commit ni push (restricción vigente del proyecto).
- No se modificó lógica de negocio existente salvo integración aditiva: `CustomerController`, `Table`, `WorkerController`, `SaveData`, `SaveManager`, `RestaurantBootstrap`, `GameEvents`.
- No se tocó `ESTADO_NVIDIA.md` ni se resignó ninguna reserva.
- Los PNG, `.asset` de recetas y GUIDs originales quedan intactos.
- El paquete archivado original permanece en `_Archived/` como referencia.

## 7. Archivos creados o modificados

**Nuevos:**
- `Assets/_Projet/Scripts/Narrative/ChapterGameEvents.cs`
- `Assets/_Projet/Scripts/Narrative/ChapterEventBridge.cs`
- `Assets/_Projet/Scripts/Narrative/Chapters/*.cs` (23 capítulos + `ChaptersInitializer.cs`)
- `Assets/_Projet/Scripts/Save/SaveData_Chapters.cs`

**Modificados:**
- `Assets/_Projet/Scripts/Core/GameEvents.cs` (`OnChapterUnlocked`, `OnRecipeCooked` + wrappers)
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (EnsureCampaignSystem, sin `#if`)
- `Assets/_Projet/Scripts/Narrative/CampaignContract.cs` (mapeo acto→capítulo, avance de objetivos)
- `Assets/_Projet/Scripts/Save/SaveData.cs` (sin cambios de contenido; solo se añadió el partial)
- `Assets/_Projet/Scripts/Save/SaveManager.cs` (v14 + migración)
- `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs` (bloqueo por capítulo + avance de campaña)

## 8. Pendiente de verificación (Play Mode)

Nada de lo anterior está **probado en juego**. El estado honesto es:

`COMPILA` (0 errores) — **no** `PLAYMODE_PASS` — **no** `VISUAL_APROBADO` — **no** `ACEPTADA`.
