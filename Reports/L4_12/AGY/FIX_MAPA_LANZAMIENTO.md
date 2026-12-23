# Fix mapa en lanzamiento (solo restaurante)

**Fecha:** 2026-12-22  
**Alcance real (únicos archivos tocados):**
- `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs`
- `Assets/_Projet/Scripts/Core/Editor/MapaLanzamientoEditModeTests.cs` (nueva)
- `Reports/L4_12/AGY/FIX_MAPA_LANZAMIENTO.md` (este reporte)

**No se tocó:** escenas, arte, prefabs, `SaveData`, QuestSO/assets de quests, textos de misiones/personajes, fórmulas de precios/tiempos, ni otros scripts. No se ejecutó Unity. No se usó git.

## Hallazgos 1-7 (AUDIT_TEXTOS_ALCANCE.md) — verificación y tratamiento

| # | Verificación en código | Estado | Cambio |
|---|---|---|---|
| 1 | `PhoneUIController.Mapa.cs:145` tenía `"MAPA DE VICUÑA 2026"`. | Confirmado (visible cuando se abría el mapa). | Al estar ciudad bloqueada, `ShowMapa()` retorna pantalla neutra "MAPA" + mensaje de próximamente; ya no se renderiza la pantalla de mapa de ciudad. Cuando la ciudad se habilite, la pantalla completa vuelve a mostrarse (contenido de mapa). |
| 2 | `PhoneUIController.Mapa.cs:84` tenía `"Toca un marcador..."` (resumen por defecto). | Confirmado (solo visible dentro del mapa). | Queda detrás del gate: no se muestra en lanzamiento porque `ShowMapa()` sale antes con mensaje neutro. |
| 3 | `PhoneUIController.Mapa.cs:160` exponía `Vicuña OSM: ... POIs verificados`. | Confirmado. | Texto técnico eliminado. Reemplazado por `"Calles: {totalRoads}  |  Puntos de interés: {totalPois}"` (solo visible con ciudad habilitada). |
| 4 | `PhoneUIController.Mapa.cs:270` exponía `"DIRECTORIO DE TIENDAS Y NAVEGACIÓN (Y = 21)"`. | Confirmado. | Coordenada interna `Y = 21` eliminada. Queda `"DIRECTORIO DE TIENDAS Y NAVEGACIÓN"` (solo visible con ciudad habilitada). |
| 5 | `PhoneUIController.Mapa.cs:71-77` lista comercios/posiciones de ciudad. | Confirmado (datos usados por el directorio del mapa). | No se muestran en lanzamiento porque `ShowMapa()` retorna antes con mensaje neutro. No se cambiaron IDs/nombres de tiendas ni datos de navegación (solo gating de visibilidad). |
| 6 | `PhoneUIController.Mapa.cs:252` `"Restaurante Villa del Chef (Plaza Centro)"`. | Confirmado (pin dentro del mapa). | No se muestra en lanzamiento por el gate de `ShowMapa()`. No se cambió texto fuera del flujo bloqueado (queda dentro de mapa de ciudad habilitada). |
| 7 | `PhoneUIController.Mapa.cs:133,140` acceso rápido "MAPA" visible cuando no hay build mode. | Confirmado. | `BuildQuickMapTab()` ahora activa la pestaña solo si `!IsBuildModeBlocked && CityAccessConfig.IsCityAccessAllowed(out _)`. Se agregó `CityGateTabVisibility` (MonoBehaviour privado en el mismo archivo) que auto-oculta la pestaña en `OnEnable` si la ciudad sigue bloqueada, cubriendo también los toggles externos de `PhoneUIController.cs` que no están en este archivo. |

## Comportamiento implementado

- **Ciudad bloqueada (`CityAccessConfig.IsCityAccessAllowed == false`, default de lanzamiento):**
  - La pestaña rápida "MAPA" no se muestra.
  - Si `ShowMapa()` se invoca por cualquier ruta, muestra solo pantalla neutra:
    - Título: `MAPA`
    - Mensaje: `El mapa de la ciudad estará disponible próximamente.`
  - No renderiza POIs/calles OSM ni directorio de tiendas.
- **Ciudad habilitada (`Abierta` o desbloqueada por nivel según config):** el mapa vuelve a funcionar normalmente (render OSM/POIs/directorio), pero sin texto técnico "OSM" y sin coordenada interna `Y = 21`.

## Pruebas que dependen del mapa (búsqueda grep)

Búsqueda en `Assets/_Projet/Scripts/Core/Editor` para `PhoneUIController.Mapa|ShowMapa|BuildQuickMapTab|MapRenderedPoiCount|MapRenderedRoadSegmentCount|MAPA DE VICUÑA|MapaQuickTab|"MAPA"` y para `mapTab|View.Mapa`:

1. **`Assets/_Projet/Scripts/Core/Editor/PolishedWorldMultiplayerMapTests.cs` (líneas ~388-397)** — **dependencia real/rompible**.
   - Llama `phone.ShowMapa()` y exige `MapRenderedRoadSegmentCount >= 400` y `MapRenderedPoiCount == 45`.
   - Con el gate de lanzamiento (ciudad bloqueada por defecto) esta prueba fallará porque `ShowMapa()` devuelve la pantalla neutra.
   - **No la modifiqué** (fuera de archivos permitidos). **Cambio pendiente requerido (pequeño):** habilitar ciudad en la prueba, igual que otros tests LANZ2.
   - Parche sugerido (solo en ese archivo, por quien corresponda):
     ```csharp
     [Test]
     public void PhoneInteractiveMap_Renders132Roads_And_45POIs()
     {
         var config = ScriptableObject.CreateInstance<CityAccessConfig>();
         config.mode = CityAccessMode.Abierta;
         CityAccessConfig.SetOverrideForTests(config);
         var root = new GameObject("PhoneMap_Test");
         try
         {
             var phoneGo = new GameObject("Phone_Test");
             phoneGo.transform.SetParent(root.transform, false);
             var phone = phoneGo.AddComponent<PhoneUIController>();
             phone.ShowMapa();
             // ... asserts existentes ...
         }
         finally
         {
             CityAccessConfig.ClearOverrideForTests();
             Object.DestroyImmediate(config);
             // ... cleanup existente ...
         }
     }
     ```
   - Imports necesarios a añadir en ese archivo si faltan: `using VillaDelChef.Core;`.

2. **`Assets/_Projet/Scripts/Core/Editor/PhoneAppsCaptureRunner.cs`** — referencia por string `"ShowMapa"` (runner de capturas). No es test EditMode que falle compilación; al ejecutarse capturará la pantalla neutra en lanzamiento (coherente). Sin cambio.

No se encontraron otras pruebas que dependan de `ShowMapa`/mapa.

## Limitación cross-file (no editable por esta tarea)

- El mosaico/launcher del teléfono crea el tile "Mapa" en `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (`CreateAppTile(..., "Mapa", ..., ShowMapa, 0)`). No lo modifiqué porque no está en el archivo permitido.
- Impacto en lanzamiento: el tile puede seguir visible, pero al tocarlo `ShowMapa()` muestra el mensaje neutro requerido ("El mapa de la ciudad estará disponible próximamente."). Cumple el fallback pedido.
- **Pendiente recomendado (1 línea, en `PhoneUIController.cs`):** envolver la creación del tile con el gate de ciudad, igual que otros flujos:
  ```csharp
  if (CityAccessConfig.IsCityAccessAllowed(out _))
      CreateAppTile(row1, "Mapa", LoadAppIcon("map", fallbackMapIcon), ShowMapa, 0);
  ```
  (O dejar el tile pero es preferible ocultarlo; decisión de integración.)

## Test nuevo

- `Assets/_Projet/Scripts/Core/Editor/MapaLanzamientoEditModeTests.cs`
  - `ShowMapa_WhenCityBlocked_ShowsNeutralComingSoonMessage_AndDoesNotRenderCity`: override ciudad bloqueada; verifica conteos 0, mensaje neutro exacto, y ausencia de `OSM` / `Y = 21`.
  - `BuildQuickMapTab_WhenCityBlocked_TabIsHiddenEvenIfReactivated`: override ciudad bloqueada; construye UI, obtiene `mapTab` privado por reflexión, verifica oculto y que se auto-oculta al reactivar.
  - `ShowMapa_WhenCityAllowed_RendersMapWithoutTechnicalOsmOrInternalCoordinate`: override ciudad abierta; verifica que el mapa sí renderiza (>=400 segmentos, 45 POIs) y que no aparecen `OSM` ni `Y = 21` ni el mensaje de próximamente.

## Validación local realizada

- Revisión estática del diff: solo `PhoneUIController.Mapa.cs` + test nuevo.
- Grep de dependencias de mapa en `Core/Editor` realizado y documentado.
- No se ejecutó Unity/EditMode tests en este entorno (según instrucción). Claude/Unity debe correr los tests; nota especial: `PolishedWorldMultiplayerMapTests.PhoneInteractiveMap_Renders132Roads_And_45POIs` requiere el ajuste pendiente indicado arriba para pasar con el gate de lanzamiento.
