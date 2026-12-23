# CLIENTES_COMEDOR — Corrección de burbuja, clientes sentados y colliders del comedor

- **Tarjeta:** L4-12 / REST / CLIENTES_COMEDOR
- **Agente:** SubQ Savant 1.4 Free vía opencode
- **Fecha:** 2026-12-17
- **Capturas del propietario:** `Reports/QA_Capturas/comedor_clientes_dueno_2026-12-17.png`, `Reports/QA_Capturas/comedor_collider_dueno_2026-12-17.png`
- **Regla respetada:** no se ejecutó Unity. Todo el diagnóstico es lectura de código/YAML + tests EditMode escritos para que los ejecute la dirección.
- **Prohibiciones respetadas:** sin tocar escenas `.unity` a mano, sin arte, sin `.meta`, sin `SaveData.cs`, sin git.

---

## 1. Burbuja de pedido: ícono fuera de la nube y nube vacía

### Diagnóstico (código previo)

| Síntoma | Causa | Evidencia (archivo:línea, estado previo) |
|---|---|---|
| Ícono del plato flotando **arriba** de la nube | El ícono se colocaba en `y = 2.10` locales de la burbuja, pero la nube (`bubble_thought_customer`) mide apenas unas pocas unidades locales de alto y su centro está en 0. Cualquier valor ≥ 2.0 cae fuera del borde superior. | `CustomerController.cs:453` (`iconTransform.localPosition = new Vector3(0f, 2.10f, 0f)`) |
| Nombre y receta aún más afuera | Etiquetas en `y = 3.45` y `y = 2.80`, muy por encima del alto real de la nube. | `CustomerController.cs:519,525` |
| Barra de paciencia “junto” al ícono y no pegada a la nube | Barra en `y = 1.25` local, dentro del área de la nube/en su borde, con relleno en `x = -0.625` fijo sin importar el ancho real de los sprites. | `CustomerController.cs:468,503` |
| Nube **enorme** respecto al personaje | Escala mundial fija `0.48` para la nube, independiente del tamaño del chibi (1.20 u de alto). Una nube de 4 u de ancho × 0.48 = 1.92 u ≈ 3× el ancho del personaje. | `CustomerController.cs:113` (`OrderBubbleWorldScale = 0.48f`) y `578-581` |
| Nube **vacía** | En `DecidingOrder` se ocultaba el ícono y la barra, y el texto de receta era minúsculo/ilegible; en pedidos sin `finishedDishSprite`/`icon` tampoco había reemplazo. | `CustomerController.cs:1027-1028` (previo), `649-654` |
| Collider en la burbuja | `OrderBubbleRoot` recibía un `CircleCollider2D` (trigger, r = 1.4, offset 1.6). No bloqueaba movimiento, pero no debe existir en UI de mundo. | `CustomerController.cs:419-423` (previo) |

### Corrección

- **Nube proporcional al personaje:** el ancho objetivo es `ancho real del personaje × 1.05`, acotado a `[0.55, 1.0]` u (`CustomerController.cs:116-123`, cálculo en `639-643`). Se eliminó la escala mundial fija.
- **Ícono dentro de la nube:** se posiciona en el centro de los bounds del sprite de la nube con un pequeño sesgo vertical (`CustomerController.cs:676-691`) y su tamaño es el `42 %` de la dimensión menor de la nube (`565-589`).
- **Barra pegada debajo, sin tapar:** se calcula la mitad del alto real de `PBarBG` y se coloca justo bajo el borde inferior (`CustomerController.cs:697-740`). El relleno se ancla al borde izquierdo real de la barra y su escala base se preserva con el ratio de paciencia (`720-726`, `353-357`).
- **Textos legibles:** nombre a `0.09` de tamaño de carácter en mundo, con escala local compensada para que no lo encoja la nube (`CustomerController.cs:746-758`); contador `mm:ss` a `0.06` (`736-739`); texto de receta a `0.07` y **solo** se muestra dentro de la nube cuando no hay ícono (`764-777`, `847-856`), eliminando la nube vacía.
- **Burbuja sin collider:** se destruye cualquier `Collider2D` previo de `OrderBubbleRoot` y no se crea ninguno (`CustomerController.cs:439-443`).

---

## 2 y 5. Clientes de pie sobre la silla / quietud sentada

### Diagnóstico (código previo)

| Síntoma | Causa | Evidencia |
|---|---|---|
| Comensal parado sobre la silla | Tras reproducir `Sit` en one-shot con `holdLastFrame: true`, el flujo reemplazaba inmediatamente el frame sentado por bucles `Talk` o `Eat` de la hoja Extended, que son animaciones **de pie**. | `CustomerController.cs:1022` (Talk al decidir), `1238` (Eat al comer), `1269` (Talk al pagar) — líneas previas |
| Personaje encogido / desproporcionado al sentarse | `CharacterAppearanceController.LateUpdate` recalibra la escala de **cada** sprite a 1.20 u de alto. La celda Extended es 128×128 px a PPU 16 = 8×8 u, mientras que los frames normales son menores: el mismo contrato encoge al comensal a la mitad durante `Sit`/`Talk`/`Eat`. | `CharacterAppearanceController.cs:111-139` |
| Silla mal orientada | `Table.RegisterChair` retornaba temprano si la silla ya estaba serializada en la lista, sin volver a llamar `UpdateChairFacing`. Las sillas de `02_Restaurant` quedaban con `rotationDegrees: 0` (mirando al sur, de espaldas a la mesa). | `Table.cs:516-535`; escena `02_Restaurant.unity` (p. ej. `Chair_Right` `rotationDegrees: 0` en `1173`) |
| Collider sólido junto a la mesa | Los miembros de grupo sentados quedaban con `Rigidbody2D.simulated = false` y collider **no-trigger**: colisión estática invisible que bloquea al jugador. | `CustomerController.cs:1007-1009` (previo) |

### Corrección

- **Pose sentada persistente:** al sentarse se entra en `EnterSeatedPose` (`CustomerController.cs:2389-2400`), se conserva el último frame de `Sit` (`2369-2382`) y se repone con `EnsureSeatedIdlePose` antes/después de comer y mientras paga (`1236`, `1452`, `1482`, `2419-2423`). Ya no se llama a los bucles `Talk`/`Eat` de pie.
- **Escala congelada durante la pose:** se desactiva temporalmente `CharacterAppearanceController` mientras está sentado y se restaura al levantarse (`2389-2417`), con guarda en `LateUpdate` (`2561`). Los frames Extended dejan de recalibrar la escala.
- **Silla vuelve a orientar:** `Table.RegisterChair` ahora reorienta siempre hacia la mesa, incluso si la silla ya estaba en la lista (`Table.cs:516-535`). `Chair.UpdateChairFacing` mapea mesa arriba/abajo/derecha/izquierda a 180/0/90/270 (`Chair.cs:65-86`), y `CustomerController` deriva la dirección del clip (`CharacterExtendedAnimationPlayer.DirectionFromChairRotation`).
- **Profundidad correcta:** `UpdateSeatedSortingOrder` deja al comensal **detrás** de la mesa si la silla está al norte (`tableOrder - 1`), **delante** si está al sur (`tableOrder + 4`) y ligeramente delante en sillas este/oeste (`tableOrder + 1`) (`CustomerController.cs:2425-2452`).
- **Sin bloqueo:** los comensales sentados (solo y grupo) quedan `Kinematic`, `simulated = true` y collider `isTrigger = true` (`CustomerController.cs:1173-1183`, `1212-1222`). Antes de caminar/retirarse vuelven a su collider físico de pies (`2456-2472`, `2272-2275`), preservando el contrato existente del test `NPCIntegrationSuiteEditModeTests.Customer_PhysicsNavigationComponents`.

---

## 3. Nombre y textos pequeños ilegibles

- El nombre (`Jorge`) se dibujaba con `characterSize = 0.075` y además heredaba la escala de la nube (`×(escala burbuja)`), quedando ~4× más chico que un nametag normal.
- El texto de receta usaba `0.052` y estaba fuera de la nube.
- El contador `mm:ss` usaba `0.045` dentro de la barra, también heredando la escala.
- **Corrección:** nombre a `0.09` con escala mundial desacoplada, contador a `0.06` desacoplado, receta a `0.07` y oculta cuando hay ícono (`CustomerController.cs:736-777`, `847-856`). El texto secundario de depuración ya no se apila sobre el personaje.

---

## 4. Colliders del comedor (inventario y correcciones)

> Fuente estática: `Assets/_Projet/Scenes/02_Restaurant.unity` (62 `Collider2D` serializados: 61 `BoxCollider2D` + 1 `CircleCollider2D`; no hay Capsule/Polygon/Edge/Composite/Tilemap) + creación en runtime. Sin ejecución de Unity.

### 4.1 Colliders serializados dentro de la huella del restaurante

| # | Objeto | Posición mundo | Tamaño / offset | Enabled | Trigger | Veredicto |
|---|---|---|---|---|---|---|
| 1 | `Wall_Left` (`20469`) | (−8.5, −3.5) | 1×15 | sí | no | Muro; coincide con el dibujo |
| 2 | `Wall_Right` (`4178`) | (8.5, −3.5) | 1×15 | sí | no | Muro; coincide |
| 3 | `Wall_Bottom` (`14216`) | (0, −11.5) | 18×1 | sí | no | Muro; coincide |
| 4 | `Wall_Top_Left` (`21973`) | (−5.5, 5) | 7×2 | sí | no | Muro; el SpriteRenderer también dibuja 7×2 (`m_Size` tiled) |
| 5 | `Wall_Top_Right` (`21672`, collider `21694`) | (5.5, 5) | 7×2 | sí | no | Muro; coincide con el dibujo |
| 6 | `Wall_Kitchen_Partition_Left` (`7285`) | (−5.5, −5.5) | 5×1 | sí | no | Muro interior; deja vano de puerta |
| 7 | `Wall_Kitchen_Partition_Right` (`15069`) | (3, −5.5) | 10×1 | sí | no | Muro interior |
| 8 | `Entrance_DoubleDoors` (`2484`) | (0, 4.75) | 2.4×1.4 | sí | **sí** | Trigger de puerta; no bloquea (el bloqueo por tutorial es lógico) |
| 9 | `Door_Kitchen` (`25100`) | (−2.5, −5) | 1.2×1.8, offset (0, −0.15), escala 0.548/0.551 → ≈0.66×0.99 mundo | sí | **sí** | Único con offset ≠ 0; trigger de puerta |
| 10 | `Spot_Caja_Restaurante` (`3005`, collider `3043`) | (6, 2.5), escala 0.5 | Círculo r = 0.85 → 0.425 mundo | sí | **sí** | Trigger de interacción de la caja de recetas (`pastel_abue_01`) |
| 11 | `Table_18_8` (`10263`) | (3, −3) | 2×2 | sí | no | Mesa sólida; coincide con sprite 2×2 |
| 12 | `Table_18_12` (`10677`) | (3, 1) | 2×2 | sí | no | Mesa sólida |
| 13 | `Table_10_12` (`11807`) | (−5, 1) | 2×2 | sí | no | Mesa sólida |
| 14 | `Table_10_8` (`18672`) | (−5, −3) | 2×2 | sí | no | Mesa sólida |
| 15 | `ExpansionSign_exp_crops` (`11031`) | (−8.2, −0.5), escala 0.55 | 3.5×3 → ≈1.93×1.65 mundo | sí | **sí** | Trigger; solapa `Wall_Left` (el clic puede quedar tras el muro) |
| 16 | `ExpansionSign_exp_terrace` (`5669`) | (−5.5, 4.15), escala 0.55 | ≈1.93×1.65 mundo | sí | **sí** | Trigger; solapa `Wall_Top_Left` |
| 17 | `ExpansionSign_exp_crafting` (`3243`) | (8.2, 1.25), escala 0.55 | ≈1.93×1.65 mundo | sí | **sí** | Trigger; solapa `Wall_Right` |
| 18 | `ExpansionSign_exp_market` (`20048`) | (8.2, −4.2), escala 0.55 | ≈1.93×1.65 mundo | sí | **sí** | Trigger; solapa `Wall_Right` |
| 19 | `Station_Fregadero Doble` (`3530`) | (−6, −6.5) | 1.8×0.82 | sí | no | Base de estación (sprite más alto) |
| 20 | `Station_Mesa de Preparacion` (`4803`) | (1, −6.5) | 1.8×0.82 | sí | no | Base |
| 21 | `CraftingStation_Mesa de Amasado` (`5210`) | (−1, −6.5) | 1.8×0.82 | sí | no | Base |
| 22 | `Station_Arcón Congelador` (`11628`) | (2.5, −6.5) | 0.9×0.82 | sí | no | Base |
| 23 | `Station_Refrigerador Alto` (`17294`) | (4, −6.5) | 1.8×0.82 | sí | no | Base (sprite 4×4) |
| 24 | `CraftingStation_Molino de Grano` (`22678`) | (5.5, −6.5) | 0.9×0.82 | sí | no | Base |
| 25 | `CraftingStation_Procesador Culinario` (`25507`) | (−4.5, −6.5) | 0.9×0.82 | sí | no | Base |
| 26 | `Station_Microondas Gourmet` (`26583`) | (6.5, −6.5) | 0.9×0.82 | sí | no | Base |
| 27 | `Station_Horno a la Piedra` (`3988`) | (2, −10.5) | 1.8×0.82 | sí | no | Base (sprite 4×4) |
| 28 | `Station_Cocina a Gas` (`15778`) | (−6, −10.5) | 1.8×0.82 | sí | no | Base |
| 29 | `DeliveryCounter` (`24351`) | (5, −10.5) | 1.8×0.82 | sí | no | Base (sprite 3×2.5) |
| 30 | `Station_Horno Industrial` (`24549`) | (0, −10.5) | 1.8×0.82 | sí | no | Base |
| 31 | `Station_Freidora Profesional` (`28178`) | (−4.5, −10.5) | 0.9×0.82 | sí | no | Base |
| 32 | `Station_Parrilla de Hierro` (`28973`) | (−3, −10.5) | 1.8×0.82 | sí | no | Base |

**Sillas del comedor (8):** `Chair_Left/Right` de cada mesa, en `±1.5, −0.5` respecto al centro de su mesa. **No tienen `Collider2D`** en la escena (solo `SpriteRenderer` + `Chair`), igual que `Floor_Dining` y `Floor_Kitchen` (pisos).

### 4.2 Colliders serializados fuera de la huella del comedor (expansiones/exterior)

Resumen de los 30 restantes, todos fuera del comedor jugable o en el perímetro:

- `WorldBounds_North/South/East/West` (2 u de grosor, sólidos, **invisibles por diseño**: contención perimetral R23).
- Muros de las 4 habitaciones de expansión (`Room_Huerto/Taller/Terrazas/Mercado`), sus triggers de puerta (deshabilitados hasta comprar) y sus `LockedDoorBlocker` sólidos.
- `CropPlot` del huerto exterior y carteles de expansión adicionales.

### 4.3 Colliders creados en runtime (comedor)

| Origen | Objeto | Posición / tamaño | Trigger | Veredicto / acción |
|---|---|---|---|---|
| `CustomerController.cs:439-443` | `OrderBubbleRoot` | Burbuja sobre la cabeza | — | **Eliminado** (antes había un Circle r 1.4, offset 1.6) |
| `CustomerController.cs:550-559` | Comensal (interacción) | Círculo r 0.6, offset (0, 0.6) | **sí** (forzado) | No bloquea |
| `CustomerController.cs:2456-2472` | Pies al caminar | Círculo r 0.16/esc, offset (0, −0.14/esc) | no | Físico mientras camina (contrato existente); visible |
| `CustomerController.cs:1173-1183` | Comensal sentado solo | En la silla | **sí** | Corregido: Kinematic + trigger |
| `CustomerController.cs:1212-1222` | Miembro de grupo sentado | En la silla | **sí** | **Corregido**: antes `simulated=false` + sólido |
| `CustomerManager.cs:367-368` | Fallback de cliente | Círculo r 0.35 | (lo normaliza `CustomerController`) | Sin bloqueo tras la corrección |
| `Chair.cs:35-46` | Silla construida (`BuildManager.cs:941-945`) | Box 1×1 | **sí** (forzado) | **Corregido**: la silla ya no bloquea |
| `BuildManager.cs:934-939` | Mesa construida | Box 2×2 | no | Correcto (mueble grande) |
| `BuildManager.cs:1078-1095` | Decoraciones / objetos de socket (p. ej. frasco grande) | Box por defecto 1×1 | no | **Fuera de alcance**: otro agente edita `BuildManager`; recomendación: trigger para `FurnitureCategory.Decoracion` |
| `RecipeDiscoveryWorldBootstrap.cs:203-216` | `Spot_Caja` (`pastel_abue_01`), `Spot_Tarro_Despensa` (frasco grande, (7, −2)), atril | Box 1.2×1.2 × escala 0.5 = 0.6×0.6 | **sí** | No bloquea |
| `KitchenPropFunctionsInstaller.cs:99-115` | Especiero, plantas, papelera, carrito | 0.45–0.9 u | **sí** | No bloquea |
| `RestaurantBootstrap.cs:1804-1822` | `Entrance_DoubleDoors` | 2.4×1.4 | **sí** | Puerta; no bloquea |
| `RestaurantBootstrap.cs:1505-1513` | `Blackboard_ChefSpecial` (14, 6.2) | 2.2×1.8 | **sí** | Fuera del comedor; no bloquea |
| `RestaurantBootstrap.cs:2094-2150` | Muros/suelos (fallback de escena vacía) | 1 u de alto | no | **No se ejecuta** en la escena autoral: `RegisterExistingSceneObjects` retorna en `1206-1213` |
| `RestaurantBootstrap.cs:1836-1902`, `2353`, `2513` | Estaciones/mesas/carteles (fallback) | — | según objeto | **No se ejecuta** en la escena autoral (misma guarda) |

### 4.4 Hallazgos y corrección

1. **Collider que bloquea sin coincidir con un dibujo claro:** el candidato real dentro del comedor eran los **comensales sentados** (grupo: `simulated=false` + collider sólido) y las **sillas construidas** con `BoxCollider2D` sólido. Ambos corregidos (`CustomerController.cs:1212-1222`, `Chair.cs:35-46`).
2. **Burbujas/etiquetas:** la burbuja tenía collider (trigger) y se eliminó; ahora ninguna burbuja ni etiqueta de mundo tiene collider.
3. **Los 4 carteles de expansión** son triggers, pero solapan los muros sólidos: no bloquean el paso; sí pueden dificultar el clic (pendiente de escena/UI, no se tocó la escena).
4. **Los muros superiores** tienen collider 7×2, igual que su dibujo tiled 7×2: no es un collider invisible.
5. **`Door_Kitchen`** es el único con offset distinto de cero; es trigger y no bloquea.
6. **Muebles de cocina:** el collider corresponde a la base (0.82 u de alto), no al sprite completo (2–4 u). Es intencional para permitir el tránsito frontal; no genera bloqueos invisibles porque la base está dibujada.
7. **Pendientes fuera de alcance:** colliders sólidos de decoraciones colocadas por `BuildManager` (recomendación: trigger para decoraciones/objetos de socket), collider físico del ayudante/NPC y del jugador. No se tocaron.
8. **`RestaurantBootstrap.cs`:** se auditó completo y no requirió cambios. En la escena autoral solo garantiza el trigger de la puerta de entrada, instala los triggers de los props de cocina (`KitchenPropFunctionsInstaller`) y registra objetos existentes; los bloques que crean colliders sólidos (muros, estaciones, mesas) son del camino de escena vacía y no se ejecutan en `02_Restaurant` por la guarda de `RestaurantBootstrap.cs:1206-1213`.

---

## 5. Tests EditMode

Archivo actualizado: `Assets/_Projet/Scripts/Core/Editor/CustomerOrderBubbleTests.cs`

| Test | Qué fija |
|---|---|
| `OrderBubble_IsAboveCharacter_WithProportionalWorldScale` | Nube separada 0.12 u sobre la cabeza y ancho proporcional al personaje |
| `OrderBubble_ShowsCanonicalNames_AndFinishedDishSprite` | Nombre canónico, receta y sprite del plato; tamaño del ícono proporcional a la nube |
| `OrderBubble_IconStaysInsideCloudBounds` | **Ícono completamente dentro de los límites de la nube** |
| `OrderBubble_PatienceBarHangsBelowCloudWithoutCoveringIt` | Barra contigua por debajo, sin tapar la nube |
| `OrderBubble_NameTextIsLegibleInWorldSpace` | Nombre con tamaño legible y escala mundial 1 |
| `Chair_SitPosition_AnchorsCustomerWhenNoAuthoredAnchor` | Anclaje a `sitPosition` o a la silla |
| `Chair_CollidersNeverBlockThePlayer` | La silla fuerza `isTrigger` |
| `SeatedCustomer_UsesSitFrames_AndDoesNotRecalibrateToExtendedCell` | **Cliente sentado usa el clip `Sit` y no recalibra su escala con la celda Extended** |
| `SeatedCustomer_SortingOrder_IsBehindNorthChair_AndInFrontOfSouthChair` | Profundidad: atrás al norte, adelante al sur |

QA visual actualizado: `CustomerOrderBubbleVisualQA.cs` (valida ancho proporcional e ícono dentro de la nube; ya no exige la escala fija 0.48).

---

## 6. Pendiente de arte (para Codex)

La pose sentada se resuelve hoy con el **último frame de `Sit`** (frame fijo, sin oscilación). Falta arte para que coma y converse sentado:

- **Personajes (los 29 de `Resources/CharacterExtendedAnimations`):** la hoja `Extended/movimientos_extended_reconstructed.png` (4 columnas × 16 filas, celdas 128×128) tiene `Sit` en las **filas 0–3** (existe y se usa), pero `Eat` (**filas 8–11**) y `Talk` (**filas 12–15**) están dibujados **de pie**. Se requieren variantes sentadas de esas filas para las 4 direcciones.
- Opcional: una fila extra de “sentado idle” en bucle (hoy `Sit` es una transición one-shot de 4 frames que se congela en el último).

---

## 7. Supuestos y limitaciones

- No se ejecutó Unity (regla del brief): no hay compilación ni corrida de tests en esta entrega. Los archivos se escribieron completos y se releyeron buscando errores de compilación.
- El inventario de colliders estáticos se obtuvo del YAML de la escena; las posiciones son las de los `Transform` sumando padres (todos los grupos relevantes están en (0,0) salvo las habitaciones de expansión).
- No se pudo reproducir en tiempo real el punto exacto donde el propietario quedó bloqueado. Se corrigieron los únicos colliders sólidos de runtime que podían bloquear junto a las mesas (comensales sentados de grupo y sillas construidas) y se documentan los que quedan fuera de alcance.
- No se modificó ningún `.png`, `.meta`, escena, `SaveData.cs` ni se hizo ninguna operación git.

---

## 8. Seguimiento NULLSAFE_CLIENTES (continuación, 2026-12-17)

Revisión completa de `Assets/_Projet/Scripts/Restaurant/Table.cs` tras la pasada global de Codex (`Reports/L4_12/LANZ/NULLSAFE.md`, sección "Pendientes por coordinación"). Se reemplazaron los operadores `?.`/`??` aplicados a objetos de Unity por comparaciones explícitas con `!= null` (semántica Unity), capturando la llamada en una variable local cuando corresponde para no evaluar dos veces la propiedad.

### Cambios realizados (líneas actuales tras la edición)

| Línea | Antes | Después | Receptor |
|---|---|---|---|
| 1381-1382 (`MarkSlotEaten`) | `Save.SaveManager.ExistingInstance?.MarkDirty();` | `var eatenSaveManager = Save.SaveManager.ExistingInstance; if (eatenSaveManager != null) eatenSaveManager.MarkDirty();` | `SaveManager` (MonoBehaviour) |
| 1397 (`TransitionSlotToEmptyDirty`) | `socketHost?.ReleaseItem(...)` | `if (socketHost != null) socketHost.ReleaseItem(...)` | `FurnitureSocketHost` (Component) |
| 1505-1506 (`MarkDirty`) | `Save.SaveManager.ExistingInstance?.MarkDirty();` | `var dirtySaveManager = ...; if (dirtySaveManager != null) dirtySaveManager.MarkDirty();` | `SaveManager` |
| 1532-1533 (`FinishCleaning`) | `Save.SaveManager.ExistingInstance?.MarkDirty();` | `var finishSaveManager = ...; if (finishSaveManager != null) finishSaveManager.MarkDirty();` | `SaveManager` |
| 1546 (`ClearAllPlacedDishes`) | `socketHost?.ReleaseItem(d.gameObject);` | `if (socketHost != null) socketHost.ReleaseItem(d.gameObject);` | `FurnitureSocketHost` |
| 1556 (`ClearAllPlacedDishes`) | `socketHost?.ReleaseItem(servedDish.gameObject);` | `if (socketHost != null) socketHost.ReleaseItem(servedDish.gameObject);` | `FurnitureSocketHost` |
| 1571 (`ClearAllPlacedDishes`) | `socketHost?.Release(slot.slotId);` | `if (socketHost != null) socketHost.Release(slot.slotId);` | `FurnitureSocketHost` |
| 1795-1796 (`TryRestoreServingFromSaveManager`) | `var save = Save.SaveManager.ExistingInstance?.CurrentSave;` | `var restoreSaveManager = Save.SaveManager.ExistingInstance; var save = restoreSaveManager != null ? restoreSaveManager.CurrentSave : null;` | `SaveManager` |

### Casos previstos en NULLSAFE.md ya resueltos antes de esta pasada (verificados)

- Líneas 104-110 (`Interact`): `FloatingTextManager.Instance` y `AudioManager.Instance` ya estaban capturados en variables locales con `!= null`, y `KitchenActor.DefaultActor` ya usa guarda explícita.
- Líneas 1007-1011 y 1109-1113: `dish.motionAnimator` ya se captura en variable y se compara con `!= null` antes de `RecalibrateOrigin`.

### Operadores conservados a propósito (no son objetos de Unity)

- Línea 783: `pendingDinerOrders.Find(...)?.recipe` — `Find` devuelve `DinerOrderInfo`, clase C# pura (`[System.Serializable]`, no `UnityEngine.Object`); el `?.` no sufre el falso-null de Unity.
- Línea 995: `matchingOrder?.customer` — `matchingOrder` es `DinerOrderInfo`, clase C# pura.
- Líneas 1616, 1642, 1643, 1645, 1677, 1678: `??` sobre `string` (`instanceID`, `slotId`, `recipeID`, `appliedDressingID`, `servedRecipeID`, `servedDressingID`) — tipo C# puro.

### Verificación

- Sin compilación (regla del brief). Se releyó el archivo completo tras las ediciones: llaves balanceadas, sin `#if` nuevos, y sin nombres de variable repetidos en el mismo ámbito (`eatenSaveManager`, `dirtySaveManager`, `finishSaveManager`, `restoreSaveManager` son únicos en sus métodos).
- Quedan 8 coincidencias de `?.`/`??` en `Table.cs`, todas sobre tipos C# puros (2 sobre `DinerOrderInfo`, 6 sobre `string`).

