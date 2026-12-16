# Resumen ORQ1 — Integración y QA en Unity (Pass 20)

- **Fecha:** 2026-12-16
- **Agente:** Antigravity (Gemini 4 Neon)
- **Script ejecutado:** `C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\unity_pass20.ps1`
- **Métodos batch ejecutados:**
  1. `VillaDelChef.EditorTools.PlazaCompositionBuilder.PolishRestaurantInteriorMenu` (`EXIT 0`)
  2. `VillaDelChef.EditorTools.PlazaCompositionBuilder.BuildVicunaCity2026Batch` (`EXIT 0`)
  3. `-runTests -testPlatform EditMode` → `Reports/L4_12/pass20/editmode.xml`
  4. `capture.ps1` (`QASceneCaptureTool.CaptureOwnerShots`) → `Reports/QA_Capturas/`

---

## 1. Compilación `.csproj` (Paso 1)

- Detectado `Assets\_Projet\Scripts\Restaurant\ExpansionRoomController.cs` sin registrar en `Assembly-CSharp.csproj`.
- Al registrarlo falló compilación (`CS1061`: `CameraController2D.RefreshInteriorBoundsFromRooms` inexistente; método actual `RefreshInteriorRoomBounds()`).
- Corregido en `ExpansionRoomController.cs` (llamada a `RefreshInteriorRoomBounds()` + eliminación de aviso obsoleto `FindObjectsSortMode`).
- `dotnet build Assembly-CSharp.csproj` y `dotnet build Assembly-CSharp-Editor.csproj`: **0 errores**.

---

## 2. Resultados de Tests EditMode por Vuelta

| Vuelta | Batch Step 1 | Batch Step 2 | Total | Passed | Failed | Skipped | Exit Code Tests |
|---|---:|---:|---:|---:|---:|---:|---:|
| **Vuelta 1** | EXIT 0 | EXIT 0 | 1005 | 996 | 6 | 3 | 2 |
| **Vuelta 2** | EXIT 0 | EXIT 0 | 1005 | 1000 | 2 | 3 | 2 |
| **Vuelta 3 (Final)** | EXIT 0 | EXIT 0 | 1005 | **1002** | **0** | 3 | **0** |

*Los 3 tests `Skipped` son los preexistentes de red/audio externo (`RadioElquiTimelineFunctionalQaTests`: Audius, CcMixter, LocalMp3).*
*Sin errores ni excepciones en `step1.log` ni `step2.log` (solo avisos estándar de licencia offline en batchmode).*

---

## 3. Correcciones Realizadas

### Código y Tests (sin bajar ninguna aserción)
1. **`Assets/_Projet/Scripts/Restaurant/ExpansionRoomController.cs`** + **`Assembly-CSharp.csproj`**: registrado en `.csproj` y alineado con `CameraController2D.RefreshInteriorRoomBounds()`.
2. **`Assets/_Projet/Scripts/Core/ObjectPoolManager.cs`**, **`Assets/_Projet/Scripts/UI/OrderBoardService.cs`**, **`Assets/_Projet/Scripts/Managers/AudioManager.cs`**: protegido `DontDestroyOnLoad(gameObject)` con `if (Application.isPlaying)` para evitar `InvalidOperationException` al invocar `Awake()` en EditMode (`D20_03`, `D20_06`, `D20_07`).
3. **`Assets/_Projet/Scripts/Core/Editor/SceneCycleAuditD20EditModeTests.cs`**:
   - En `D20_10`, declarado `LogAssert.Expect(LogType.Exception, ...)` para la excepción intencional simulada (`Simulated coins error`) que `EconomyManager.RaiseCoinsEarned` registra con `Debug.LogException`.
   - En `D20_07`, aislada la prueba en escena vacía (`EditorSceneManager.NewScene`) para que `AudioManager.ExistingInstance` no encuentre el `AudioManager` de la escena anterior tras destruir `D20_AudioManager`, manteniendo intacto `Assert.IsNull(AudioManager.ExistingInstance)`.

### Generador de Ciudad (`05_Vicuna.unity`) y Capturas QA
4. **`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`**:
   - Eliminada la niebla perimetral heredada `00_Outer_Dense_Perimeter_Fog` (que cubría el anillo alrededor de la plaza con un marco celeste-gris en `sortingOrder = 35`).
   - Eliminados los 9 edificios heredados solapados bajo `[City_Vicuna_World]/03_Landmarks_Facades_Stores` (`Casona_Colonial_2..6`, `Store_Chivato_Negro`, `Store_La_Casona_234`, `Store_Cafe_Elqui_Chacabuco`, `Store_Emporio_Chacabuco`) que invadían la plaza 60×50, la fachada del restaurante, los proveedores y solapaban `Store_Farmacia_Cruz_Verde` (`d=1.50` en `PolishedWorldMultiplayerMapTests`).
   - Retirada `facade_comercio_vicuna_right.png` de `GenericSignlessFacadePaths` para eliminar los letreros repetidos de *"LA BILBAINA"* en locales genéricos.
   - Despejado el interior de manzana sobre la vereda comercial oeste de San Martín (`X: 8..18.5, Y: 8.5..22.5`) para restaurar conectividad BFS hacia `Quesería Sofía (16, 12)` y `Bazar Amelia (16, 18)`.
5. **`Assets/_Projet/Scripts/Core/Editor/QASceneCaptureTool.cs`**:
   - Agregado render de calentamiento (`cam.Render()` doble) para resolver las siluetas marrones en la primera captura (`03_cocina.png`) en Unity 6 URP 2D batchmode.
   - Usado `Camera.main.backgroundColor` cuando existe, reflejando fielmente el fondo negro sólido (`Color.black`) de `02_Restaurant.unity`.

---

## 4. Verificación Visual de Capturas Finales (`Reports/QA_Capturas/`)

- **`03_cocina.png` (159 KB) y `04_comedor_cocina.png` (189 KB):** interior del restaurante limpio sobre fondo negro sólido (`#000000`), cocina 16×6 nítida con pasillo central libre, 4 mesas starter, 4 habitaciones de expansión pegadas a los muros con sus carteles interiores (`HUERTO`, `TERRAZA`, `TALLER`, `MERCADO`), cero patio ni exterior R1B.
- **`06_plaza_completa.png` (1.42 MB) y `07_plaza_centro_memorial.png` (609 KB):** plaza Gabriela Mistral 60×50 limpia con Memorial Mistral v5 intacto al centro, anillos ovales + diagonales, 8 puestos artesanales al sur, cero edificios invadiendo el césped y cero letreros repetidos de *"LA BILBAINA"*.
- **`08_mapa_general.png` (1.09 MB) y `09_ciudad_general.png` (1.39 MB):** trama urbana OSM completa y continua sin niebla heredada ni vacíos negros/grises, Torre Bauer v4 intacta al noroeste de la plaza.
- **`10_ciudad_fachada_restaurante.png` (208 KB):** fachada del restaurante frente a la plaza cruzando Chacabuco, flanqueada limpiamente por `PANES TOMAS`, `CARNES BRUNO`, `MUEBLES LUCAS`/`ESPECIAS` y `VERDURAS ELENA` sin solapamientos.

---

## 5. Pendientes

- Arte pendiente a cargo de Codex (no se generó ni modificó ningún PNG de arte; Memorial Mistral v5, Torre Bauer v4 y Lotes de comida 01–08 intactos):
  - Fachada dedicada del restaurante en 4 etapas (`TODO_ARTE_restaurant_facade`) y fachadas prioritarias en `PIEZAS_FALTANTES_PV4.md`.
  - Arte de interiores de las 4 habitaciones de expansión (`TODO_ARTE_tragaluz_huerto`, `TODO_ARTE_galeria_terraza_arco`, `TODO_ARTE_sala_taller_mesones`, `TODO_ARTE_sala_mercado_estanterias`) y ajuste visual fino de los muros/pisos de `Room_Taller` y `Room_Mercado` cuando lleguen sus sprites dedicados.
- Revisión visual final y autorización expresa del dueño antes de cualquier `git commit` o `git push`.
