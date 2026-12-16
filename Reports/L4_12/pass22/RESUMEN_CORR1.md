# Resumen CORR1 — Correcciones Visuales Post-ORQ2 (Unity pass22)

**Fecha:** 2026-12-16  
**Agente:** Antigravity (Gemini 4 Neon)  
**Salida Unity:** `Reports/L4_12/pass22/` (`step1.log`, `step2.log`, `tests.log`, `editmode.xml`)  
**Capturas QA:** `Reports/QA_Capturas/01..11_*.png` (incluye nueva `11_ciudad_barrios.png`)

---

## Tabla de Vueltas (pass22)

| Vuelta | `dotnet build` (Runtime / Editor) | Step 1 (`PolishRestaurantInteriorMenu`) | Step 2 (`BuildVicunaCity2026Batch`) | EditMode Tests (`editmode.xml`) | Capturas (`capture.ps1`) | Correcciones aplicadas tras la vuelta |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **Vuelta 1** | 0 errores / 0 errores | EXIT 0 | EXIT 0 | `1000/1005` passed, **2 failed**, 3 skipped | EXIT 0 (11 PNGs) | Fallo 1: `MissingComponentException` al leer `Floor_Dining` sin `SpriteRenderer` en test sintético (`SceneSplitR1EditModeTests`). Fallo 2: BFS bloqueado hacia `Terminal de Buses (78, -22)` por manzana sur sobre O'Higgins. Visual: `ExpansionSign_exp_terrace` recortado arriba en `04_comedor_cocina.png`, pisos con grilla negra en Taller/Mercado y acequia corta azul al NE de Arturo Prat. |
| **Vuelta 2** | 0 errores / 0 errores | EXIT 0 | EXIT 0 | `1001/1005` passed, **1 failed**, 3 skipped | EXIT 0 (11 PNGs) | Resuelto `MissingComponentException` (`GetSpriteFromNamedObject` con `TryGetComponent`), pisos continuos de madera en Taller/Mercado, cartel `TERRAZA` en `y=4.15` y filtro `points.Length >= 10` para pintar solo el cauce principal del Río Elqui. Restaba 1 fallo BFS (`Terminal de Buses (78, -22)`) porque `BLK_227`/`BLK_244` tienen `max_y == -12.0` y la condición `blk.max_y > -12f` no los recortaba. |
| **Vuelta 3** | **0 errores / 0 errores** | **EXIT 0** | **EXIT 0** | **1002/1005 passed, 0 failed, 3 skipped** | **EXIT 0 (11 PNGs)** | Corregida condición límite (`blk.max_y >= -12.5f && blk.min_y < -12.5f`) para retraer `BLK_227`/`BLK_244` al sur de O'Higgins (`Y <= -20.5`). Suite 100 % verde y capturas `04`, `09`, `10` y `11` limpias. |

---

## Cambios Realizados

### Restaurante `02_Restaurant` (`PlazaCompositionBuilder.SceneSplitR1.cs` + `RestaurantExpansionRoom.cs`)
1. **Muros continuos de habitaciones de expansión:** Reemplazado `wall_adobe_rustic.png` (16 px) por el sprite real de `Wall_Left`/`Wall_Right` de la escena (con respaldo `border_restaurant_wall.png`) mediante `GetSpriteFromNamedObject`, eliminando el patrón tipo "fila de sillas".
2. **Carteles `ExpansionSign` en umbrales:** Reubicados pegados al muro en el umbral de cada habitación (`exp_crops` `(-8.2, -0.5)`, `exp_terrace` `(-5.5, 4.15)`, `exp_crafting` `(8.2, 1.25)`, `exp_market` `(8.2, -4.2)`) con escala compacta `0.55` y `sortingOrder = 15`, sin solapar mesas, sillas, puerta de cocina ni corredor R15.
3. **Estado bloqueado vs. desbloqueado de expansiones:**
   - Añadidos `lockedInteriorOverlay` y `unlockedInteriorGroup` en `RestaurantExpansionRoom.cs` (aditivos, sin romper API pública).
   - **Bloqueadas:** muestran puerta cerrada (`door_wood_closed.png`) en `lockedDoorBlocker` e interior oscurecido con el propio piso de madera continuo (`Color(0.14, 0.11, 0.09, 0.72)`, sin parches negros planos ni franjas vacías).
   - **Desbloqueadas:** activan mobiliario mínimo coherente usando sprites existentes:
     - *Terraza:* 2 mesas de terraza (`table_terrace_wicker.png`), 4 sillas (`chair_terrace_wicker*.png`), buganvilia y lavanda.
     - *Taller:* mesa de trabajo (`station_mesaamasado.png`), molino (`station_molino.png`), barril y planta.
     - *Mercado:* estantes (`shelf_pantry_wood_front.png`, `deco_bookshelf_wood.png`), carrito de feria (`decor_carrito_feria_elqui.png`) y buganvilia.

### Ciudad `05_Vicuna` (`PlazaCompositionBuilder.VicunaCity2026.cs` + `QASceneCaptureTool.cs`)
4. **Frentes continuos en manzanas del anillo `center` (`BuildCity2026BlockInteriorsInChunks`):**
   - Margen ajustado a `1.0` tile respecto a las veredas (eliminando la franja gris vacía entre techos y fachadas) y recorte limpio contra las 4 calles perimetrales de la plaza y Calle O'Higgins.
   - Fila continua de fachadas coloniales sin letreros comerciales repetidos (`relleno_fachada_colonial_*.png` en `SpriteDrawMode.Tiled`, `sortingOrder = 2/3`) a lo largo de los frentes de calle, con techo de tejas (`tejado_manzana_arcilla/ocre.png`, `sortingOrder = -15`) detrás, manteniendo todos los locales R22 en `sortingOrder = 5` y `RenderersActivos = 69/1168` (< 120).
5. **Confirmación de trama OSM y captura `11_ciudad_barrios.png`:**
   - Log explícito en `step2.log`: `[PlazaCompositionBuilder] Trama cargada desde Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/OSM/vicuna_trama.json: calles=395 (con nombre=250), manzanas=442 (anillos: center=90, transition=20, outer=332), POIs=56, bordes=24.`
   - Cauce principal del Río Elqui (`waterway`, `points.Length >= 10`) rasterizado en `Tilemap_Water` (`sortingOrder = -45`).
   - Agregada captura `11_ciudad_barrios.png` en `QASceneCaptureTool.cs` (`center=(70, 45)`, `orthoSize=215`) activando temporalmente los chunks solo para la toma panorámica, mostrando barrios exteriores y Río Elqui.
6. **Continuidad de Calle Arturo Prat (costado este de la plaza):**
   - Rasterización continua de calzada y vereda en `X = 90` (`Y = -12..64`) con empalmes suaves a la polilínea OSM, y recorte de las manzanas `BLK_262`/`BLK_263` a `X >= 94.5` para que no corten ni tapen la calle.

---

## Verificación y Patrimonio Protegido
- **Patrimonio intacto:** Ningún `.png` de arte existente fue modificado ni creado (Memorial Gabriela Mistral v5, Torre Bauer v4, Comida Lotes 01–08 y cocina R15 100 % intactos).
- **Aserciones:** Ninguna aserción de tests fue bajada.
- **Git:** Sin `git commit`, `git push`, `git reset`, `git checkout`, `git clean` ni borrado de archivos.
