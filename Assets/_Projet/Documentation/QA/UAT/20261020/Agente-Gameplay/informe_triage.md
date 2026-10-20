# Informe de triaje estático — Agente Gameplay

**Corte:** árbol de trabajo local, 2026-10-20. No se registró hash de commit en esta pasada; la matriz P0 exige build/hash exactos para cerrar una UAT.
**Alcance:** `VDC-UAT-017`, `018`, `021`, `037`, `043` y `049`.
**Modo:** auditoría de solo lectura. No se modificó código, escena, prefab, ScriptableObject, asset, `.meta`, backlog ni documentación existente. No se ejecutó Unity, build ni pruebas. El único archivo creado es este informe.
**Regla de estado:** `REPRODUCIDO_ESTATICAMENTE` significa que el mecanismo del defecto se desprende del código/datos leídos, no que se haya observado en runtime. `REQUIERE_UNITY` significa que el pass/fail depende de ejecución real. Todo runtime de esta pasada es `NOT_RUN`.
**Regla de cierre:** este informe no declara correcciones. Los parches son propuestas conceptuales, no aplicadas.

---

## 1. Tabla resumen

| UAT | Síntoma reportado | Evidencia estática principal | Causa probable | Estado | Runtime |
|---|---|---|---|---|---|
| `VDC-UAT-017` | Oleada excesiva de clientes al abrir. | `CustomerManager.cs:29-31,126-159,145-157`; `02_Restaurant.unity:11332-11336` | Sin limitador de ráfaga: hasta 5 clientes simultáneos, con grupos de 2–4 y esperas de 5,1–11,5 s en almuerzo (2,6–5,8 s en Frenesí). | `REPRODUCIDO_ESTATICAMENTE` (mecanismo) | `NOT_RUN` |
| `VDC-UAT-018` | La paciencia no alcanza para pedidos iniciales. | `CustomerController.cs:637-639,844-852`; `CustomerSO.cs:31`; `RecipeSO.cs:46`; assets de clientes/recetas | Paciencia mínima 30 s; hay 24 recetas nivel 1 y la máxima tarda 22 s, dejando 8 s para desplazamiento, estación y entrega. No hay filtro por paciencia. | `REPRODUCIDO_ESTATICAMENTE` (brecha de margen) | `NOT_RUN` |
| `VDC-UAT-021` | NPC atraviesan muros. | `VicunaPedestrianSpawner.cs:48-67,93-108,164-190`; `CustomerController.cs:1533-1592`; `GridManager.cs:102-139` | Los peatones se mueven con `transform.position` y no tienen collider ni consulta de obstáculos. Los clientes usan grilla, pero la grilla solo registra muros fijos del restaurante. | `REPRODUCIDO_ESTATICAMENTE` | `NOT_RUN` |
| `VDC-UAT-037` | Objetos exteriores sin colisión. | `02_Restaurant.unity:1315,2379,2720,2951,3616,6576,7155,12572,12664,19465,22330,22659,22751,25127,25314` | Quince objetos activos tienen solo `Transform` + `SpriteRenderer` (componentes 4 y 212); el grupo padre tampoco tiene collider. | `REPRODUCIDO_ESTATICAMENTE` | `NOT_RUN` |
| `VDC-UAT-043` | El catálogo permite/aparenta comprar comida descompuesta. | `MarketUI.cs:313-321,377,395,406-438,440-451`; `ing_comida_descompuesta.asset:15-40` | `RefreshMarket` carga todos los `IngredientSO`; el ítem descompuesto tiene `buyPrice: 0`, pero la tarjeta usa precio de respaldo 10 y `BuyItem` cobra antes de agregar. | `REPRODUCIDO_ESTATICAMENTE` | `NOT_RUN` |
| `VDC-UAT-049` | El teléfono cobra y no entrega el producto. | `PhoneShopService.cs:97-173,182-308,310-325,355-385`; `PhoneUIController.cs:1355-1366,1550-1571`; tests existentes | El camino de servicio revisado es transaccional y revierte cobros; no se reprodujo estáticamente un cobro sin entrega. La ruta UI real no tiene prueba y la compra directa no tiene guardia de reentrada. | `REQUIERE_UNITY` | `NOT_RUN` |

---

## 2. Hallazgos transversales

1. **Agregar colliders no corrige a los NPC.** `PlayerController` usa `Rigidbody2D` y `MovePosition` (`PlayerController.cs:72-85,275-282`), por lo que los colliders sí pueden bloquear al jugador. Pero `PedestrianWalker` mueve `transform.position` directamente (`VicunaPedestrianSpawner.cs:164-190`) y los clientes/trabajadores hacen lo mismo sobre una ruta de grilla (`CustomerController.cs:1533-1592`). Por eso `VDC-UAT-037` y `VDC-UAT-021` no se resuelven con el mismo parche.
2. **La grilla no conoce los objetos de ciudad.** `GridManager.RegisterWallObstacles` solo marca los muros del restaurante (`GridManager.cs:102-139`). Aunque un planter o una pirca tenga `BoxCollider2D`, `GridPathfinding` no lo consulta (`GridPathfinding.cs:40-48,167-188`).
3. **El catálogo no tiene un predicado de “comprable”.** `MarketUI` filtra por categoría, no por estado de conservación ni por precio (`MarketUI.cs:262-277,313-321`); el teléfono sí filtra `buyPrice > 0` (`PhoneShopService.cs:55-58`). La inconsistencia permite que el mercado ofrezca un ítem que el teléfono no ofrece.
4. **La cobertura del teléfono es de servicio, no de UI real.** `PhoneCheckoutTransactionEditModeTests` cubre T1–T8 sobre `TryCheckoutCart` y navegación (`PhoneCheckoutTransactionEditModeTests.cs:107-274`), pero no pulsa el botón “Comprar” de `PhoneUIController` ni prueba `TryOrder` directo. `PhoneShopTests` cubre precios, paquetes y variante congelada, no la compra directa desde la UI (`PhoneShopTests.cs:9-52,55-82`).
5. **No hay repro runtime en esta pasada.** Todos los `PASS` propuestos requieren Unity/PlayMode o prueba humana; este informe no los marca como ejecutados.

---

## 3. `VDC-UAT-017` — Oleada excesiva de clientes al abrir

### Contrato UAT
- **Resultado esperado:** llegadas graduales según capacidad y progreso.
- **Prueba mínima de la matriz:** abrir partida limpia y medir clientes/minuto, cola y mesas libres durante 5 minutos.
- **Padres:** `VDC-G1-001`, `VDC-BALANCE-001`.

### Evidencia estática
- `CustomerManager.cs:29-31`: `minSpawnInterval = 8`, `maxSpawnInterval = 18`, `maxSimultaneousCustomers = 5`.
- `02_Restaurant.unity:11332-11336`: la escena serializa exactamente `entranceGridPos {0,15}`, `exitGridPos {0,15}`, `minSpawnInterval: 8`, `maxSpawnInterval: 18`, `maxSimultaneousCustomers: 5`.
- `CustomerManager.cs:126-159`: `SpawnLoop` espera 3 s iniciales; luego, en cada iteración, espera un intervalo aleatorio y solo intenta spawnear si el restaurante está abierto, hay menos de 5 clientes activos y hay mesa/silla disponible.
- `CustomerManager.cs:145-157`: probabilidad de grupo 35% (60% en Frenesí); tamaño 2–4. La selección es `2` con 65%, `3` con 24,5% y `4` con 10,5% (dos `Random.value` independientes).
- `CustomerManager.cs:238-244`: `CanAdmitCustomers` exige restaurante abierto y espacio para el tamaño completo del grupo; no impone un presupuesto de llegadas por ventana de tiempo.
- `CustomerManager.cs:311-315`: `TrySpawnCustomerParty` acepta 2–4 y vuelve a validar capacidad.
- `RestaurantOperatingManager.cs:60-63,78-85`: al iniciar carga `restaurantOpen` desde el save; `OpenRestaurant` cambia el estado sin reiniciar el temporizador de `SpawnLoop`.
- `SaveManager.cs:338`: la migración v3 marca `restaurantOpen = true` para partidas ya iniciadas.
- `WorldClockManager.cs:152-165`: multiplicador de inflow por franja (almuerzo 1,5; once 1,3; cena 1,4; madrugada 0,3). `CustomerManager.cs:135-137` lo convierte en factor de espera acotado a 0,5–2,5.
- `FrenzyManager.cs:20-28,43`: en Frenesí el intervalo se multiplica por 0,5 y la probabilidad de grupo sube a 0,60.

### Flujo y causa
Con reputación inicial 10, `repMultiplier` es 0,96. En almuerzo (`clockInflow = 1.5`) la espera efectiva es:

- normal: `8..18 × 0,96 × 0,6667 ≈ 5,1..11,5 s`;
- Frenesí: la mitad, `≈ 2,6..5,8 s`.

Un grupo de 4 puede entrar de una vez; el siguiente intento, 2,6–5,8 s después en Frenesí, puede admitir un quinto cliente. El límite de 5 no es un limitador de ráfaga: es un tope de simultaneidad. Además, el temporizador sigue corriendo mientras el local está cerrado; al abrir, el próximo intento puede ocurrir inmediatamente, sin una espera nueva de 3 s.

**Estado:** `REPRODUCIDO_ESTATICAMENTE` para el mecanismo de ráfaga (hasta 5 clientes en una ventana corta, con grupos de 2–4). La magnitud subjetiva (“excesiva”) y la curva ideal son `REQUIERE_UNITY`/balance.

### Parche mínimo propuesto (NO aplicar)
- Añadir un **presupuesto de llegadas por apertura/ventana**: por ejemplo, máximo 1 evento de llegada cada N segundos y máximo 2 clientes en los primeros 20–30 s, sin bajar el tope de 5.
- Escalar el tamaño de grupo por asientos libres reales y no solo por `HasAvailableTableForParty(2)`.
- Reiniciar o sembrar el temporizador al pasar de cerrado a abierto para que la primera llegada sea deliberada, no residual.
- No cambiar precios, propinas, XP ni recetas en este parche.

### Prueba mínima
**PlayMode o humana, partida limpia, sin helper, 5 minutos.**
1. Abrir a las 12:00 con mesas iniciales libres.
2. Registrar `timestamp`, `ActiveCustomerCount`, tamaño de grupo y mesas libres en cada llegada.
3. Repetir con Frenesí activo y con el local cerrado/reabierto.

**PASS:** ninguna ventana de 10 s supera 2 clientes admitidos; nunca se supera la capacidad de mesas/sillas; el reinicio de escena y el save/load conservan el estado sin ráfaga adicional.
**Edge cases:** grupo de 4, mesas ocupadas, cierre con clientes dentro, reapertura, save con `restaurantOpen=true`, Frenesí, reputación alta/baja.
**Runtime:** `NOT_RUN`.

### Riesgo de regresión
Un límite demasiado agresivo puede dejar mesas vacías y romper el ritmo de G1. Un límite por grupo puede rechazar grupos válidos si se cuenta mal la capacidad. Requiere telemetría antes de ajustar números.

---

## 4. `VDC-UAT-018` — Paciencia insuficiente para pedidos iniciales

### Contrato UAT
- **Resultado esperado:** primeras recetas realizables sin helper obligatorio.
- **Prueba mínima de la matriz:** cronometrar el pedido inicial completo: pedido → cocina → entrega → cobro.
- **Padres:** `VDC-G1-001`, `VDC-BALANCE-001`.

### Evidencia estática
- `CustomerSO.cs:30-31`: `movementSpeed = 2.5`, `basePatienceSeconds = 60` por defecto.
- Assets de clientes, línea 20 de cada uno: `cust_impatient` 30 s, `cust_vip` 40 s, `cust_critic` 45 s, `cust_gourmet` 50 s, `cust_normal` 60 s, `cust_tourist` 65 s, `cust_generous` 75 s.
- `CustomerController.cs:637-639`: `maxPatience` y `currentPatience` se copian de `customerData.basePatienceSeconds`.
- `CustomerController.cs:752-763`: la fase de decisión dura 2 s y ocurre **antes** de que empiece la paciencia.
- `CustomerController.cs:844-852`: la paciencia se reinicia y empieza a correr al entrar en `WaitingForFood`, después de elegir el plato.
- `CustomerController.cs:859-861,1145-1155`: el conteo es por `Time.deltaTime`; al llegar a 0 se dispara la penalización y la salida.
- `RecipeSO.cs:46`: `cookTimeSeconds` por defecto 15 s.
- `RecipeManager.cs:61-68`: al nivel 1 se desbloquean todas las recetas con `unlockLevel <= 1`.
- `RecipeManager.cs:229-240,244-270,295-298`: el pedido se elige entre las recetas “orderable”; no se consulta la paciencia del cliente.
- `CustomerController.cs:1176-1240`: la selección prioriza mostrador, ingredientes disponibles, preferencias y, como fallback, cualquier receta desbloqueada. No hay filtro por tiempo de cocción.

### Cuantificación
Se leyeron los `rec_*.asset` de `Resources/Recipes`: hay **24 recetas nivel 1**. Las mayores son:

| Receta | `cookTimeSeconds` | `unlockLevel` |
|---|---:|---:|
| `rec_strawberry_cake` | 22 | 1 |
| `rec_pizza` | 20 | 1 |
| `rec_queque_chocolate` | 20 | 1 |
| `rec_apple_pie` | 18 | 1 |
| `rec_lemon_pie` | 16 | 1 |
| `rec_steak` | 16 | 1 |
| `rec_ramen` | 16 | 1 |

Con `cust_impatient` (30 s) y `rec_strawberry_cake` (22 s), quedan **8 s** para desplazarse a la estación, cargar/preparar, recoger el plato y entregarlo. No se descuenta aquí el tiempo de cola si hay varios clientes. El cálculo no demuestra que todo pedido falle, pero sí demuestra que **no existe un margen garantizado** para el pedido inicial.

**Estado:** `REPRODUCIDO_ESTATICAMENTE` para la brecha paciencia↔cocción (30 s vs 22 s, sin servicio). La tasa real de fallo y la experiencia “sin helper obligatorio” son `REQUIERE_UNITY`.

### Parche mínimo propuesto (NO aplicar)
- Establecer un **piso de paciencia para el primer servicio** o un presupuesto de servicio: `cookTimeSeconds + margen de desplazamiento/entrega <= basePatienceSeconds`.
- Si se prefiere no tocar la paciencia, filtrar los pedidos iniciales a recetas cuyo `cookTimeSeconds` quepa en el presupuesto (por ejemplo, `<= 12–15 s` al nivel 1), o reservar las recetas de 18–22 s para niveles/paciencias mayores.
- No modificar el tiempo de cocción de las recetas canónicas sin evidencia runtime y aprobación de balance.

### Prueba mínima
**PlayMode o humana, nivel 1, sin helper.**
1. Forzar `cust_impatient` y `rec_strawberry_cake` (o dejar que el random los elija) y cronometrar desde `WaitingForFood` hasta la entrega/cobro.
2. Repetir 10–20 veces con la cocina despejada y luego con 2–3 clientes simultáneos.
3. Medir también el caso de plato pre-cocinado en mostrador.

**PASS:** en condiciones iniciales normales, el pedido se entrega antes de que la paciencia llegue a 0 en todas las repeticiones acordadas; con 2–3 clientes, la tasa de fallo no supera el umbral de diseño que se defina.
**Edge cases:** `cust_impatient` 30 s, `cust_normal` 60 s, receta 22 s, receta pre-cocinada, estación ocupada, grupo de 4, save/load a mitad de pedido.
**Runtime:** `NOT_RUN`.

### Riesgo de regresión
Subir la paciencia global reduce la presión y puede afectar propinas/reputación. Filtrar recetas por tiempo puede reducir variedad y contradecir el menú. Cualquier cambio numérico requiere simulación de un turno completo.

---

## 5. `VDC-UAT-021` — NPC atraviesan muros

### Contrato UAT
- **Resultado esperado:** rutas respetan colisiones; el fallback no teletransporta.
- **Prueba mínima de la matriz:** grabar ruta de varios NPC; comprobar colliders, waypoints y distancia recorrida.
- **Padres:** `VDC-CITY-002`, `VDC-G1-001`.

### Evidencia estática
- `VicunaPedestrianSpawner.cs:48-67`: rutas por defecto en línea recta:
  - norte: `y = 29.5`, `x = 20..58`;
  - oeste: `x = 24.5`, `y = 32..-2`.
- `VicunaPedestrianSpawner.cs:93-108`: el peatón se crea solo con `SpriteRenderer` y `PedestrianWalker`; no se añade `Rigidbody2D` ni `Collider2D`.
- `VicunaPedestrianSpawner.cs:164-190`: `Update` calcula `target` y ejecuta `transform.position = Vector3.MoveTowards(...)`; no hay `Physics2D`, `Raycast`, `Collider2D` ni consulta de grilla.
- `CustomerController.cs:1533-1592`: los clientes usan `GridPathfinding.FindPath` y luego `transform.position = Vector3.MoveTowards(...)`; no usan física.
- `GridPathfinding.cs:40-48,167-188`: la caminabilidad depende de `GridManager.IsWalkable`.
- `GridManager.cs:102-139`: `RegisterWallObstacles` solo marca los muros fijos del restaurante (x=7, x=24, y=0, y=16 con vano 14–17). No registra planter, pirca, farol, bolardo, basurero, arco ni edificios de ciudad.
- `PlayerController.cs:72-85,275-282`: el jugador sí tiene `Rigidbody2D` dinámico y `MovePosition`; los colliders de props pueden bloquearlo, pero no a los peatones.

### Flujo y causa
Hay dos causas separadas:

1. **Peatones ambientales:** no existe colisión en absoluto. El waypoint es una línea recta y el `MoveTowards` atraviesa cualquier sprite, collider o muro.
2. **Clientes/trabajadores:** la ruta es de grilla, pero la grilla no contiene los obstáculos de la ciudad; además, el movimiento final es por transform, así que un collider añadido tampoco participa.

**Estado:** `REPRODUCIDO_ESTATICAMENTE`. No hace falta runtime para demostrar que un peatón sin collider y con movimiento por transform puede atravesar un muro; la ruta exacta y la frecuencia son `REQUIERE_UNITY`.

### Parche mínimo propuesto (NO aplicar)
- Para peatones: usar movimiento con colisión real (`Rigidbody2D` + collider) o un sistema de waypoints con avoidance/raycast; no basta añadir un collider al peatón si se sigue moviendo por transform.
- Para clientes/trabajadores: registrar los props sólidos como obstáculos de `GridManager` (o consultar un `Physics2D`/nav grid antes de cada paso) y mantener el fallback actual sin teletransporte.
- No tocar los sprites ni el arte; el cambio es de movimiento/colisión.

### Prueba mínima
**PlayMode o humana.**
1. Grabar 3–5 peatones durante 60 s y superponer su ruta con los bounds de muros/props.
2. Repetir con un cliente desde `entranceGridPos` hasta una mesa y con un trabajador.
3. Probar un waypoint bloqueado y verificar que el NPC se detiene o recalcula, sin teletransporte.

**PASS:** ninguna ruta cruza un collider/muro; el cliente llega a la mesa o falla limpiamente; el peatón no queda atrapado ni atraviesa el portal.
**Edge cases:** spawn exterior, waypoint dentro de un prop, portal de doble puerta, grupo de clientes, save/load, cambio de escena.
**Runtime:** `NOT_RUN`.

### Riesgo de regresión
Los peatones pueden quedar atascados si el avoidance es pobre; el pathfinding de grilla puede volverse más costoso si se registran decenas de props. Medir 12 peatones y una partida completa antes de adoptar.

---

## 6. `VDC-UAT-037` — Objetos exteriores sin colisión

### Contrato UAT
- **Resultado esperado:** `Collider2D` por objeto sin bloquear corredores válidos.
- **Prueba mínima de la matriz:** caminar contra cada objeto y por el corredor central; revisar `CompositeCollider2D`.
- **Padre:** `VDC-CITY-002`.

### Evidencia estática
Se parseó `02_Restaurant.unity`. Los siguientes GameObjects están activos (`m_IsActive: 1`) y su bloque de componentes contiene **solo** `Transform` (clase 4) y `SpriteRenderer` (clase 212); no tienen `Collider2D` propio:

| Objeto | Línea del `GameObject` |
|---|---:|
| `Decor_Planter_Sidewalk` | 1315 |
| `Decor_Planter_Entrance_Right` | 2379 |
| `Scenery_Left` | 2720 |
| `Entrance_Archway` | 2951 |
| `Decor_Pirca_NorthWest` | 3616 |
| `Town_StreetLamp_South` | 6576 |
| `Town_StreetLamp_North` | 7155 |
| `Town_Bollard_1` | 12572 |
| `Town_Bollard_2` | 12664 |
| `Decor_Planter_Entrance_Left` | 19465 |
| `Town_StreetLamp_TorreBauer` | 22330 |
| `Decor_Pirca_NorthEast` | 22659 |
| `Town_TrashBin` | 22751 |
| `Town_StreetLamp_Center` | 25127 |
| `Scenery_Right` | 25314 |

El grupo padre de la mayoría es el objeto de línea 25799 (`--- VICUÑA HISTORIC STREETS & PLAZA ---`), cuyo Transform en 25805 tiene solo `m_Children`; no hay `CompositeCollider2D` en el padre. Los objetos `Scenery_Left/Right` cuelgan de otro grupo de escenario sin collider. Por tanto, no hay un collider ancestro que los cubra.

**Nota:** `VicunaCityWorldManager` crea otros props en runtime con `BoxCollider2D`/`CircleCollider2D` (por ejemplo, líneas 258, 279, 302, 318, 334, 350, 366, 396, 413, 440, 475, 498, 521, 557, 580), pero eso no cubre los 15 objetos serializados de la escena ni hace que los peatones los respeten.

**Estado:** `REPRODUCIDO_ESTATICAMENTE`. La ausencia de collider es verificable en YAML; el efecto exacto sobre el jugador y el corredor es `REQUIERE_UNITY`.

### Parche mínimo propuesto (NO aplicar)
- Añadir `BoxCollider2D` no trigger a los props físicos: jardineras, pircas, faroles, bolardos, basurero y **postes** del arco (no el vano aéreo).
- Para `Scenery_Left/Right`, evaluar si son fondo decorativo o superficie caminable; no añadir un collider que bloquee una zona transitable.
- Si se usa `CompositeCollider2D`, marcar los colliders hijos como `usedByComposite` y verificar el corredor de entrada.
- No usar colliders en modo trigger si se espera bloquear al jugador.

### Prueba mínima
**PlayMode o humana.**
1. Caminar contra cada prop y comprobar que el jugador se detiene sin vibrar ni quedar atrapado.
2. Caminar por el corredor central hacia `Entrance_DoubleDoors` y por la vereda; debe seguir libre.
3. Repetir con un cliente desde el spawn exterior y con un peatón (para documentar que el collider no lo bloquea; ver `VDC-UAT-021`).
4. Guardar/cargar y cambiar de escena; los colliders son estáticos y deben permanecer.

**PASS:** todos los props sólidos bloquean al jugador; el corredor y el portal siguen transitables; ningún cliente queda atascado en la entrada.
**Edge cases:** portal de doble puerta, spawn/exit en `{0,15}`, props solapados, build mode, save/load, cambio de escena.
**Runtime:** `NOT_RUN`.

### Riesgo de regresión
Un collider mal dimensionado puede bloquear el único corredor de entrada o atrapar al jugador contra una pared. Un `CompositeCollider2D` en el padre puede cubrir zonas vacías. Probar con el jugador y con un cliente, no solo con el mouse.

---

## 7. `VDC-UAT-043` — Catálogo permite comprar comida descompuesta

### Contrato UAT
- **Resultado esperado:** ítem inválido no se compra, cobra ni entrega.
- **Prueba mínima de la matriz:** forzar stock descompuesto; intentar compra y verificar oro, inventario y entrega.
- **Padre:** `VDC-VENDOR-001`.

### Evidencia estática
- `MarketUI.cs:313-321`: `RefreshMarket` hace `Resources.LoadAll<IngredientSO>("Ingredients")` y crea tarjeta para todo ítem que pase `MatchesFilter`.
- `MarketUI.cs:262-277`: `MatchesFilter` solo filtra por categoría; el caso `default` devuelve `true`. No consulta `preservationState` ni `buyPrice`.
- `MarketUI.cs:377`: `int price = ing.buyPrice > 0 ? ing.buyPrice : 10;` — un ítem con precio 0 se muestra y se cobra a 10.
- `MarketUI.cs:395`: el botón dice `Comprar ...`; `MarketUI.cs:400-403` llama a `BuyItem(ing, price)`.
- `MarketUI.cs:406-438`: `BuyItem` valida economía/inventario, ejecuta `SpendCoins(price)` y luego `AddItem(ing.ingredientID, 1)`. Solo revierte si `AddItem` falla; no valida que el ítem sea comprable.
- `MarketUI.cs:440-451`: `QuickBuy` repite el mismo patrón con el mismo precio de respaldo 10.
- `IngredientSO.cs:5-14`: `IngredientCategory.Procesado = 2`; `IngredientSO.cs:83`: `preservationState`; `IngredientSO.cs:109`: `buyPrice`.
- `Assets/_Projet/Resources/Ingredients/ing_comida_descompuesta.asset:15-40`:
  - `ingredientID: ing_comida_descompuesta`
  - `ingredientName: Comida Descompuesta`
  - `category: 2` (Procesado)
  - `preservationState: 4` (Descompuesto)
  - `buyPrice: 0`
  - `sellPrice: 1`
  - `unlockLevel: 1`

Por categoría, el ítem aparece en “Todos” y en “Procesados”. El teléfono no lo muestra porque `PhoneShopService.GetCatalog` exige `buyPrice > 0` (`PhoneShopService.cs:55-58`); el mercado sí.

**Estado:** `REPRODUCIDO_ESTATICAMENTE`. Es una ruta determinista de código/datos: el ítem se lista, se muestra a 10 y `BuyItem` cobra y agrega.

### Parche mínimo propuesto (NO aplicar)
- En `RefreshMarket`/`MatchesFilter`, excluir explícitamente `preservationState == PreservationState.Descompuesto` y, si se quiere alinear con el teléfono, `buyPrice <= 0`.
- Añadir la misma guardia al inicio de `BuyItem` y `QuickBuy`, **antes** de `SpendCoins`, para que una llamada directa o una tarjeta residual tampoco cobre.
- No borrar el asset: sigue siendo útil para compostera/venta, solo no debe ser comprable.
- Si se crea un predicado compartido (`IngredientSO.IsPurchasable`), usarlo también en el teléfono para evitar divergencia futura.

### Prueba mínima
**EditMode (preferido) + manual.**
1. EditMode: cargar `ing_comida_descompuesta`, llamar `MarketUI.BuyItem(item, 10)` con monedas conocidas; assert de monedas sin cambio e inventario sin el ítem.
2. EditMode: `QuickBuy` con el mismo asset; mismo assert.
3. Manual: abrir mercado, comprobar que no aparece la tarjeta “Comida Descompuesta” en Todos/Procesados.
4. Repetir con un ítem válido de precio > 0 para confirmar que la compra sigue funcionando.

**PASS:** el ítem descompuesto no se lista, no se cobra y no se agrega; un ítem válido sigue comprándose y persistiendo tras save/load.
**Edge cases:** doble compra, ítem con `buyPrice = 0` legítimo, `sellPrice = 1`, inventario lleno, rollback por `AddItem` falso, save/load, teléfono (no debe listarlo).
**Runtime:** `NOT_RUN`.

### Riesgo de regresión
Filtrar todo `buyPrice <= 0` puede ocultar ítems gratuitos legítimos. Preferir una condición explícita de “descompuesto/no comprable” y cubrirla con test. No cambiar el asset ni el balance de precios.

---

## 8. `VDC-UAT-049` — El teléfono cobra y no entrega el producto

### Contrato UAT
- **Resultado esperado:** compra UI real atómica; reinicio y rollback; no basta EditMode.
- **Prueba mínima de la matriz:** compra desde la UI, confirmar débito, entrega, save/load y reintento.
- **Padres:** `VDC-PHONE-QA-001`, `VDC-PHONE-002`.

### Evidencia estática
- `PhoneShopService.cs:49-63`: catálogo solo con `buyPrice > 0`.
- `PhoneShopService.cs:97-173` (`TryOrder`): valida datos, catálogo, nivel, precio y monedas; ejecuta `SpendCoins`; crea la orden; para entrega directa llama `InventoryManager.AddItem`; si falla, remueve la orden y devuelve las monedas (`:145-152`); si `SaveGame` falla, revierte inventario, orden y monedas (`:155-164`).
- `PhoneShopService.cs:182-308` (`TryCheckoutCart`): guardia `checkoutInProgress` (`:185-199`), cobro único, entrega por línea, rollback completo (`:310-325`).
- `PhoneShopService.cs:355-385` (`TryClaim`): agrega el paquete al inventario, marca `Entregado`, guarda; si el guardado falla, revierte el estado y el inventario (`:372-379`).
- `PhoneUIController.cs:1355-1366`: el botón de compra directa llama `Shop.TryOrder`.
- `PhoneUIController.cs:1550-1571`: el carrito llama `Shop.TryCheckoutCart` y muestra la boleta.
- `PhoneUIController.cs:1697-1707`: el botón “Abrir / Recoger Paquete” llama `TryClaim`.
- `PhoneUIController.cs:149-164`: el teléfono se crea en runtime al cargar `02_Restaurant`; no está serializado en la escena.
- Tests existentes: `PhoneCheckoutTransactionEditModeTests.cs:107-274` cubre T1–T8 (carrito, saldo, catálogo, reentrada, fallo de save, paquete, round-trip, navegación). `PhoneShopTests.cs:9-52` cubre precios/paquetes; `:55-82` cubre variante congelada; no hay test de `TryOrder` directo ni de un clic real en la UI.

### Flujo y causa
El camino de servicio revisado **no muestra** un cobro sin entrega:

- compra directa: si `AddItem` falla, hay reembolso; si el save falla, hay rollback;
- carrito: cobro único, entrega por línea y rollback;
- paquete: la entrega ocurre en `TryClaim`, que revierte si no puede guardar.

No se encontró una ruta estática que cobre y descarte el producto. Por eso el síntoma exacto **no se reproduce estáticamente** en el servicio.

Quedan tres brechas reales:

1. **Sin guardia de reentrada en compra directa.** `TryOrder` no tiene un `purchaseInProgress` como `TryCheckoutCart`. Un doble clic rápido puede ejecutar dos compras válidas (dos cobros y dos entregas), no un cobro sin entrega, pero es un riesgo P0 de dinero.
2. **Sin prueba de la ruta UI real.** Los tests cubren el servicio y la navegación, no el botón “Comprar” ni el botón de confirmar carrito. La UAT exige explícitamente “no basta EditMode”.
3. **Sustitución por variante congelada.** `GetFrozenDeliveryVariant` (`PhoneShopService.cs:65-95`) puede entregar un `ingredientID` distinto (por ejemplo, carne congelada) y la orden se crea con ese ID (`:130-141`). El mensaje lo advierte, pero si la UI de inventario no muestra/agrupa la variante, el jugador puede percibir “no entregó”. Es hipótesis de UX, no repro confirmado.

**Estado:** `REQUIERE_UNITY`. Subresultado estático: `NO_REPRODUCIDO` en el camino de servicio; la ruta UI real, el reinicio y el rollback están `NOT_RUN`.

### Parche mínimo propuesto (NO aplicar)
- Añadir una guardia de transacción a `TryOrder` (mismo patrón `checkoutInProgress`) y deshabilitar el botón de compra mientras la llamada está en curso.
- Unificar la compra directa y el carrito en una sola operación atómica, o al menos reutilizar el mismo rollback/telemetría.
- Añadir un `PlayMode` test que instancie el teléfono runtime, pulse el botón real de compra, verifique monedas/inventario/orden, recargue la escena/save y repita.
- Si se confirma la hipótesis de la variante congelada, mostrar en la boleta/inventario el nombre y estado del ítem entregado, sin cambiar IDs de save.

### Prueba mínima
**PlayMode (obligatorio) + manual de reinicio.**
1. Partida limpia, abrir el teléfono desde la escena, seleccionar un ítem y pulsar “Comprar” una vez. Registrar monedas antes/después, `InventoryManager.GetItemCount(itemID)`, `phoneShopOrders`.
2. Repetir con doble clic y con dos clics en frames distintos; verificar una sola compra por confirmación.
3. Guardar, recargar escena/save y verificar que el ítem y la orden siguen.
4. Simular fallo de guardado (ruta inválida o mock) y verificar rollback de monedas, inventario y orden.
5. Comprar en paquete, esperar/accelerar, reclamar, recargar y verificar que no se puede reclamar dos veces.
6. Repetir con un ítem perecedero para comprobar la variante congelada.

**PASS:** cada confirmación produce exactamente un cobro y una entrega; tras reiniciar, el ítem está en inventario y la orden no queda huérfana; el fallo de guardado revierte todo; el paquete no se reclama dos veces.
**Edge cases:** doble compra, rollback, save/load, reinicio de escena, paquete vencido, variante congelada, saldo insuficiente, ítem bloqueado, carrito con varias líneas.
**Runtime:** `NOT_RUN`.

### Riesgo de regresión
La guardia de reentrada puede bloquear compras legítimas si no se libera en `finally`. Unificar rutas puede alterar la boleta o el carrito. La prueba debe cubrir la UI real y no solo el servicio.

---

## 9. Veredicto

| UAT | Veredicto de triaje | Qué falta para cerrar |
|---|---|---|
| `VDC-UAT-017` | Mecanismo de ráfaga confirmado estáticamente; no hay limitador por ventana. | Medición runtime de 5 min, decisión de balance y umbral de PASS. |
| `VDC-UAT-018` | Brecha 30 s vs 22 s confirmada; no hay margen garantizado. | Cronometraje real con cliente impaciente y receta de 22 s; decisión de piso/filtro. |
| `VDC-UAT-021` | Movimiento sin colisión confirmado en peatones; grilla sin props de ciudad. | Ruta grabada y prueba de avoidance; definir si se corrige movimiento o nav grid. |
| `VDC-UAT-037` | 15 props activos sin collider confirmados en escena. | Prueba de bloqueo al jugador y corredor; decidir colliders individuales vs composite. |
| `VDC-UAT-043` | Ítem descompuesto listado, mostrado a 10 y comprado; ruta determinista. | Test EditMode + confirmación manual; parche de predicado de compra. |
| `VDC-UAT-049` | Servicio transaccional; no se reprodujo cobro sin entrega estáticamente. La UI real no está probada. | PlayMode con clic real, doble clic, save/load, rollback y reclamo de paquete. |

**Conclusión:** cinco de las seis UAT tienen un mecanismo estático identificable y acotado (`017`, `018`, `021`, `037`, `043`). `049` no se puede cerrar con lectura de código: el servicio revisado revierte, pero la UAT exige la ruta UI real, reinicio y rollback. Ninguna UAT se declara corregida ni aceptada; no se aplicó ningún parche.

---

## 10. Archivos y referencias consultadas

- `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/ScriptableObjects/CustomerSO.cs`
- `Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs`
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs`
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- `Assets/_Projet/Scripts/Managers/FrenzyManager.cs`
- `Assets/_Projet/Scripts/Save/SaveManager.cs`
- `Assets/_Projet/Scripts/Save/SaveData.cs`
- `Assets/_Projet/Scripts/Utilities/GridPathfinding.cs`
- `Assets/_Projet/Scripts/Building/GridManager.cs`
- `Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs`
- `Assets/_Projet/Scripts/Urban/VicunaCityWorldManager.cs`
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- `Assets/_Projet/Scripts/UI/MarketUI.cs`
- `Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs`
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
- `Assets/_Projet/Scripts/Phone/PhoneCartService.cs`
- `Assets/_Projet/Scripts/Phone/PhoneShopModels.cs`
- `Assets/_Projet/Scripts/Phone/PhoneParcelPickup.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/Core/Editor/PhoneCheckoutTransactionEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/PhoneShopTests.cs`
- `Assets/_Projet/Resources/Customers/*.asset`
- `Assets/_Projet/Resources/Recipes/rec_*.asset`
- `Assets/_Projet/Resources/Ingredients/ing_comida_descompuesta.asset`
- `Assets/_Projet/Scenes/02_Restaurant.unity`
- `Assets/_Projet/Documentation/TAREAS_PENDIENTES_CONSOLIDADAS_20261020.md` (sección 8)
- `Assets/_Projet/Documentation/QA/UAT/20261020/Plan-P0/matriz_reproduccion_p0.md`
- `Assets/_Projet/Documentation/QA/UAT/20261020/Plan-P0/baseline_compile.md`

## 11. Limitaciones de esta pasada

- No se ejecutó Unity, build, EditMode, PlayMode ni prueba humana.
- No se verificó el hash de commit ni un build exacto; el corte es el árbol de trabajo local.
- No se modificó ningún archivo de producto; este informe es el único archivo nuevo.
- Las causas de `017`, `018`, `021`, `037` y `043` son estáticas y acotadas; la magnitud, la experiencia y el PASS runtime siguen pendientes.
- `049` requiere ejecución real; el servicio revisado no muestra el cobro sin entrega, pero la ruta UI y el reinicio no están cubiertos por la evidencia actual.
