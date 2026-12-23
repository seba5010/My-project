# QA_CAPAS — Villa del Chef (solo revisión, sin cambios)

**Fecha:** 2026-12-18  
**Alcance:** capas de dibujo en `02_Restaurant` (sortingOrder/sortingLayer/orden por Y): muebles, sillas, mesas, comida sobre mesas (9/10), personajes, carteles de expansión, cuadros y plantas; revisión de R10 y R18.  
**Método:** revisión estática de código (sin ejecutar Unity, sin abrir escena en runtime).  
**Archivos revisados (foco):** `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs`, `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs`, `Assets/_Projet/Scripts/Building/GridObject.cs`, `Assets/_Projet/Scripts/Restaurant/Chair.cs`, `Assets/_Projet/Scripts/Restaurant/Table.cs`, `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Characters/PlayerController.cs`, `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`, `Assets/_Projet/Scripts/Cooking/CookingStation.cs`, `Assets/_Projet/Scripts/Cooking/DishInstance.cs`, `Assets/_Projet/Scripts/Building/BuildManager.cs`, `Assets/_Projet/Scripts/Building/KitchenRunContinuity.cs`, `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs`, `Assets/_Projet/Scripts/Restaurant/KitchenSurfaceAnchor.cs`, `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`, `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`, `Assets/_Projet/Scripts/Environment/TimedLightProp.cs`, `Assets/_Projet/Scripts/Building/ExpansionSign.cs`.

## Resumen ejecutivo
- Se detectan **violaciones directas de R18** en generadores de escena/bootstrap (pisos/muros con órdenes distintos al canon).
- El sistema de profundidad está **mezclado y no uniforme**: personajes usan Y-sort dinámico (mín. 6), pero mesas/sillas/estaciones/decoración del comedor se fijan con `sortingOrder` constantes (1-3, etc.). Esto genera solapes incoherentes (personaje “detrás” dibujado encima; objetos al mismo orden con empate indefinido).
- La comida en mesa queda en `baseOrder+4` (normalmente 6) y se pisa con la convención 9/10 usada por estación/plato base; además puede empatar con personajes.
- R10: el FX de cocción de `CookingStation` sí se fuerza detrás del mueble; `TimedLightProp` sí renderiza halo delante del prop (riesgo condicionado a uso en cocina; no verificado en escena).

---

## Hallazgos

### 1) [BLOQUEANTE] R18 violado: pisos/muros del restaurante no usan el orden canónico (-30 / -20)
**Evidencia**
- R18 (AGENTS): pisos comedor/cocina deben estar en `sortingOrder = -30`; muros `Wall_Left/Right/Bottom` en `-20` (o superior).
- `RestaurantSceneSetupEditor.SetupRestaurantScene` crea pisos en `-50`: `Floor_Kitchen` y `Floor_Dining` (`Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:1958-1976`, líneas `1965` y `1976`).
- El mismo setup crea muros en `-40`: `Wall_Left/Right/Bottom` (`Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:1982-2013`, líneas `1989`, `2001`, `2013`).
- `RestaurantBootstrap.CreateRestaurantFloors` repite `-50` para pisos y `-40` para muros (`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:2047-2158`, líneas `2054`, `2068`, `2099`, `2113`, `2127`, `2141`, `2154`).
- `UpdateRestaurantLayout` ajusta solo `Floor_Kitchen` a `-30` (`Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:1000-1017`, línea `1013`) pero no ajusta `Floor_Dining` ni los muros.

**Por qué es bloqueante**
- Incumple R18 explícita. Además el orden real queda dependiente de qué ruta de generación/reparación se ejecutó (inconsistencia de estado de escena).

**Cómo reproducir**
1. En Unity, ejecutar `Tools > Villa del Chef > Setup Restaurant MVP Scene` (o regenerar por bootstrap) y revisar `Floor_Dining/Floor_Kitchen/Wall_Left/Wall_Right/Wall_Bottom` en Inspector.
2. Ejecutar `UpdateRestaurantLayout` y volver a revisar: `Floor_Kitchen` cambia a `-30`, pero `Floor_Dining` y muros quedan con valores antiguos.
3. Comparar con la regla R18 de AGENTS.

**Corrección propuesta**
- Unificar una sola constante/convención canónica: pisos interiores `-30`; muros estructurales `-20` (o el valor canónico decidido) en `SetupRestaurantScene`, `Ensure/Repair` y `RestaurantBootstrap.CreateRestaurantFloors`.
- Hacer que `UpdateRestaurantLayout/RepairDiningEnvelope/EnsureCanonicalKitchenShell` normalicen ambos pisos y muros (no solo cocina).
- Añadir/ajustar test de regresión de capas (hay precedentes en editor tests de layout) para validar pisos/muros.

---

### 2) [GRAVE] Contradicción de capas entre generadores: top walls/particiones/puerta no siguen un esquema único
**Evidencia**
- Setup crea `Wall_Top_Left/Right` en `sortingOrder = 2` (`RestaurantSceneSetupEditor.cs:2022-2057`, líneas `2029`, `2057`) con ventanas en `4` (`2040`, `2068`).
- Bootstrap crea `Wall_Top_Left/Right` en `-40` (`RestaurantBootstrap.cs:2132-2158`, líneas `2141`, `2154`).
- Partición cocina en setup/update: `Wall_Kitchen_Partition_Left/Right` en `-10` (`RestaurantSceneSetupEditor.cs:532-554`, `2086-2106`, líneas `534/546/2093/2105`), puerta cocina en `4` (`564`, `2120`).
- Entrada interior de respaldo (`Entrance_InteriorWall`) copia el sorting del `Wall_Top_Left` (`RestaurantSceneSetupEditor.cs:2467-2479`, línea `2478`), por lo que hereda la inconsistencia (2 o -40 según origen).

**Cómo reproducir**
1. Generar escena por `SetupRestaurantScene` y observar top walls en orden 2.
2. Generar/depender de `RestaurantBootstrap` en flujo alterno y observar top walls en -40.
3. Colocar cuadros/props cerca del muro superior y comparar oclusión.

**Corrección propuesta**
- Definir tabla canónica de capas para envolvente (exterior, pisos, muros laterales/fondo, muro superior, particiones, puerta, props de pared, mobiliario, actores, comida).
- Aplicar la misma tabla en Setup/Bootstrap/Repair.

**Nota:** no verifiqué la escena `.unity` serializada real; la inconsistencia se demuestra por las dos rutas de código que construyen la misma estructura.

---

### 3) [GRAVE] Profundidad rota entre personajes y mobiliario: personajes Y-sort (min 6) siempre por encima de mesas/sillas/estaciones fijas
**Evidencia**
- Personajes (Y-sort dinámico, mínimo 6):
  - Player: `depthOrder = RoundToInt(-transform.position.y * 10f) + 10; sortingOrder = Max(6, depthOrder)` (`PlayerController.cs:291-292`).
  - Cliente caminando/saliendo: mismo esquema (`CustomerController.cs:2358-2359`, `2653-2654`).
  - Chef/actor en cocina: mismo esquema (`KitchenActor.cs:544`).
- Mobiliario/decoración de comedor con orden fijo bajo:
  - Mesa de comedor: `top.sortingOrder = 2` (`RestaurantSceneSetupEditor.cs:2526`).
  - Sillas: `1/2/3` según orientación (`RestaurantSceneSetupEditor.cs:2543`).
  - Decoración comedor: plantas/bloqueantes `2`, cuadros/menú no bloqueante `-1` (`RestaurantSceneSetupEditor.cs:2566`).
  - Estaciones cocina (spawn editor): `sr.sortingOrder = 2` (`RestaurantSceneSetupEditor.cs:2298`), crafting `3` (`2624`).
- Cliente sentado usa orden relativo a mesa (`tableOrder-1 / +1 / +4`) (`CustomerController.cs:2516-2535`), lo que depende de que la mesa sea orden bajo y fijo.

**Impacto**
- Un personaje caminando por detrás de una mesa/silla (más “arriba” en Y) seguirá con `>=6`, por lo que se dibujará encima de muebles en `1-3` (inversión de profundidad).
- Objetos con mismo `sortingOrder` (p.ej. mesa=2, silla lateral=2, planta=2, estación=2) quedan en empate de orden (z-fighting/orden indefinido según lote/render).

**Cómo reproducir**
1. Cargar `02_Restaurant` y mover jugador/cliente por detrás y por delante de una mesa/silla.
2. Observar que el personaje pasa a quedar sobre la mesa cuando debería quedar parcialmente oculto detrás.
3. Acercar silla lateral (order 2) y planta/mesa (order 2) en la misma zona: verificar parpadeo/solape inestable.

**Corrección propuesta**
- Adoptar una estrategia única de profundidad para mundo 2D top-down: **o bien** Y-sorting automático consistente para mobiliario+personajes en la misma sorting layer, **o bien** una función canónica de orden por Y para todos (no solo personajes).
- Si se mantiene orden fijo para mobiliario, documentar y compensar explícitamente; pero hoy está mezclado.
- Separar capas por función (suelo, paredes, mobiliario base, props sobre mobiliario, actores, comida, UI mundo) y reservar bandas.

**SOSPECHA (no verificado):** no confirmé si los SpriteRenderers de escena tienen `SpriteSortPoint`/Sorting Group configurado en assets/prefabs; el código revisado no lo muestra.

---

### 4) [GRAVE] Cuadros/plantas del comedor: orden fijo provoca ocultamiento y tapado entre sí
**Evidencia**
- `ApplyDiningPlan` asigna a decoraciones no bloqueantes (cuadro/menú) `sortingOrder = -1` y a bloqueantes (plantas) `2` (`RestaurantSceneSetupEditor.cs:2558-2577`, líneas `2566`).
- Los muros superiores del comedor en setup están en `2` (`RestaurantSceneSetupEditor.cs:2029`, `2057`) y sus ventanas en `4` (`2040`, `2068`).
- Las plantas decorativas y otros props de comedor usan valores cercanos (planta visual de crop `3`, etc., `RestaurantSceneSetupEditor.cs:2600`; muebles varios `2/3`).

**Impacto**
- Un cuadro colocado en zona de muro superior (mismo plano visual de pared) con `-1` queda detrás de un muro renderizado en `2` (oculto/tapado).
- Plantas (`2`) compiten con mesas (`2`) y sillas laterales (`2`) sin criterio de profundidad.

**Cómo reproducir**
1. Regenerar comedor con `ApplyDiningPlan`/setup.
2. Inspeccionar `decor_menu_board`/`painting_torre_bauer` y compararlos con `Wall_Top_Left/Right`.
3. Mover/colocar planta junto a mesa/silla lateral y observar solape.

**Corrección propuesta**
- Asignar capa/orden de “decoración de pared” por encima de la pared correspondiente pero debajo de actores.
- Dar a plantas un orden por Y o una banda separada de mesas/sillas para evitar empates.

---

### 5) [GRAVE] Comida sobre mesas: convención 9/10 inconsistente (mesa usa base+4 = 6; plato/station usan 10/9)
**Evidencia**
- `DishInstance.Setup` fuerza `dishRenderer.sortingOrder = 10` (`DishInstance.cs:110-114`).
- `CookingStation` pone plato listo en `10` (socket) (`CookingStation.cs:383-387`) y comida en cocción `9` en socket o `bodyRenderer.sortingOrder + 1` fuera de socket (`CookingStation.cs:431-442`). Comentario en código indica “cocción = 9 ... R10 halo siempre detrás”.
- `Table.PlaceDishOnSlotInternal` calcula `dishOrder = baseOrder + 4` y lo aplica al plato (`Table.cs:1065-1101`), sobreescribiendo el 10 del setup. El `baseOrder` sale del host visual de la mesa (`Table.cs:191-227` obtiene `hostSortingOrder`; mesa del setup se fija en 2 en `2526`).
- `Table` marca dirty indicator como `baseSR.sortingOrder + 7` (`Table.cs:1849-1852`).
- `KitchenActor` al cargar plato ajusta el plato a `sr.sortingOrder + 1` del personaje (`KitchenActor.cs:546-551`), útil en mano, pero al depositar/colocar en mesa vuelve a mandar la lógica de mesa.

**Impacto**
- En mesa (setup canónico mesa=2), el plato queda en `6`, no en `9/10`. Esto empata con el mínimo de personajes (`Max(6, ...)`), causando solapes inestables entre comida y cliente/personaje cerca.
- La convención “comida sobre mesas (9/10)” queda rota para el flujo real de mesa.

**Cómo reproducir**
1. Servir un plato a mesa en `02_Restaurant`.
2. Inspeccionar `SpriteRenderer` del plato servido en mesa: queda en 6 (base 2 + 4) según código.
3. Comparar con plato listo en estación (10) y comida cocinando (9).

**Corrección propuesta**
- Centralizar una constante de capas de comida (en mano, en estación cocinando, listo en estación, servido en mesa, sucio).
- Para mesa: usar una banda relativa al orden de mesa/personaje sentado (por ejemplo sobre mesa y bajo/según burbuja) pero consistente y documentada; evitar empate exacto con personajes en tránsito.
- Alinear `DishInstance.Setup`, `CookingStation`, `Table.PlaceDishOnSlotInternal`, `KitchenActor` con la misma política.

---

### 6) [GRAVE] Carteles de expansión: orden fijo y sprite genérico en setup (riesgo visual de tapado + incumplimiento R17)
**Evidencia**
- Setup crea carteles de expansión con `sign_wood.png` para todos y `sortingOrder = 5` (`RestaurantSceneSetupEditor.cs:2800-2827`, líneas `2805`, `2817`).
- `ExpansionSign` solo cambia sprite si `dedicatedSignSprite` fue asignado, sin lógica de sorting (`ExpansionSign.cs:24-38`).
- R17 exige sprites dedicados por expansión (HUERTO/TERRAZA/TALLER/MERCADO) y prohíbe `sign_wood.png` huérfano.

**Impacto**
- Capa: con orden fijo 5, los carteles quedan bajo personajes (mín. 6) aunque el personaje esté detrás; y pueden empatar con otros props en bandas cercanas.
- Contenido/guía visual: no cumple R17 (carteles específicos). 

**Cómo reproducir**
1. Ejecutar setup que genera expansion signs.
2. Verificar sprite usado (`sign_wood.png`) y sortingOrder 5 en inspector.
3. Caminar personaje alrededor del cartel y observar relación de profundidad.

**Corrección propuesta**
- Asignar sprite dedicado por `expansionID` según R17.
- Definir sorting de cartel según capa de mundo (y/o Y-sort) coherente con mobiliario/actores.

---

### 7) [MENOR] Grid visual de construcción y órdenes utilitarios pueden mezclarse con mundo
**Evidencia**
- `BuildManager` dibuja grid con `BuildGridSortingOrder = -10` (`BuildManager.cs:27`, `343`).
- Ghost preview usa `sortingOrder = 100` (`BuildManager.cs:985? no; 1929`), y muebles prefabless por defecto `10` (`BuildManager.cs:985`).
- R18 exige pisos -30 y mobiliario >=0; grid en -10 queda sobre pisos y bajo mobiliario, lo cual puede ser aceptable, pero no está documentado como canon.

**Cómo reproducir**
1. Entrar en modo construcción.
2. Verificar líneas de grid sobre el piso y ghost en 100 por encima de todo.

**Corrección propuesta**
- Documentar bandas reservadas (grid build, preview ghost, carried items, bubbles) para evitar colisiones futuras.

---

### 8) [SOSPECHA / GRAVE condicional] `TimedLightProp` renderiza halo frontal (`+1`) y puede violar R10 si se usa en estaciones de cocina
**Evidencia**
- `TimedLightProp.SetupHaloRenderer()` fija `haloRenderer.sortingOrder = (_propRenderer != null) ? _propRenderer.sortingOrder + 1 : 10` (`TimedLightProp.cs:211-213`), es decir, halo delante del prop.
- R10 prohíbe halos frontales que opaquen objetos de cocina y prohíbe asociar emisores con halos frontales (`LightHalo`/`Station_NightEmber`) a estaciones de cocina.

**Lo no verificado (SOSPECHA)**
- No verifiqué en escena/prefabs si algún `TimedLightProp` está adjunto a estaciones de cocina (`stove/oven/grill/fryer/etc.`). Solo se confirma el comportamiento del componente.

**Cómo reproducir (si aplica en escena)**
1. Buscar componentes `TimedLightProp` en objetos de cocina en `02_Restaurant`.
2. Activar iluminación nocturna y observar si el halo queda delante del mueble.

**Corrección propuesta**
- Auditar usos en escena. Si hay alguno en cocina: remover `TimedLightProp`/halo frontal y usar FX detrás (`sortingOrder = station.sortingOrder - 1`) o luz ambiental de fondo conforme R10.
- Añadir validación/editor test que prohíba `TimedLightProp` (o renderers de halo frontales) bajo estaciones de cocina.

---

## Cumplimiento R10 / R18 (foco pedido)

### R10 (sin halos frontales en estaciones)
- **Cumple (código de estación):** `CookingStation.EnsureCookingFX` crea/auto-corrige halo detrás del mueble (`stationRenderer.sortingOrder - 1`) y con alpha suave (`CookingStation.cs:116-147`). También cocina/ready usan sprite de comida por encima del cuerpo pero no halo frontal.
- **Riesgo condicional:** `TimedLightProp` es halo frontal (`+1`) (`TimedLightProp.cs:211`). **SOSPECHA** de uso indebido en cocina (no verificado en escena).

### R18 (pisos -30, muros -20)
- **No cumple:** Setup/Bootstrap fijan pisos a `-50` y muros a `-40` (ver Hallazgo 1). Update solo corrige piso cocina a `-30`.

---

## Hallazgos positivos / controles existentes (evidencia)
- `KitchenFurniturePresentation` preserva sorting layer y aplica orden relativo al source (+offset de superficie) (`KitchenFurniturePresentation.cs:245-249`, `269`, `283`), evitando alterar la capa base del renderer.
- `FurnitureSocketHost` propaga sorting layer/order a ocupantes de socket (`FurnitureSocketHost.cs:610-637`).
- `CustomerController.UpdateSeatedSortingOrder()` maneja casos sentado norte/sur/lateral relativo a mesa (`CustomerController.cs:2508-2536`), lo que evita parte del solape en estado sentado.
- `GridObject` separa pisos (`category == Piso`) con `blocksWalkability=false` y `sortingOrder=-25` (`GridObject.cs:73-85`) — **pero esto también contradice R18 si se usa para los pisos canónicos**.

---

## Priorización sugerida (orden de corrección)
1. Normalizar R18 en Setup/Bootstrap/Repair (pisos `-30`, muros `-20`+ canónicos) y eliminar divergencia Update-vs-Setup.
2. Definir política única de profundidad mundo (Y-sort o bandas) para mesas/sillas/plantas/cuadros/personajes.
3. Unificar convención de comida (9/10) y eliminar empates con personajes.
4. Ajustar carteles de expansión a sprites R17 y a banda de sorting coherente.
5. Auditar escena para `TimedLightProp` en estaciones de cocina (R10).

## Limitaciones de esta QA
- No se ejecutó Unity ni se inspeccionó la escena serializada en runtime; no se validó visualmente el resultado final en `02_Restaurant.unity`.
- No se verificó la configuración de assets/prefabs (Sorting Layer names, SpriteSortPoint, Sorting Groups, presencia de componentes en escena) fuera de los scripts leídos.
- No se modificó código, assets, ni configuración del proyecto. 

**Archivos no modificados:** ninguno (solo se crea este informe).