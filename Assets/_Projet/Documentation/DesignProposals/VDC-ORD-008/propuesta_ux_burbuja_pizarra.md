# Propuesta UX — burbuja de pedido y pizarra de comandas (`VDC-ORD-008-DEL`)

**Fecha/hora UTC:** 2026-10-19 06:49 UTC
**Baseline de referencia:** `91d471121462fa263889e31c4a6cc24ad090fa3b`
**Tarjeta:** `VDC-ORD-008-DEL` (épica `VDC-ORD`, delegación de diseño, protocolo §12 del análisis de distribución)
**Estado:** PROPUESTA DELEGADA (subagente OpenCode – dirección interina); revisión/aceptación PENDIENTES
**Historias cubiertas:** HU-003, HU-005, HU-006, HU-008, HU-015

## 0. Alcance y límites (leer primero)

- Este documento es **solo diseño**: no integra escena, no modifica `CustomerController`, `Table`, `HUDController`, `RestaurantHUDPresentation`, prefabs, prefab-instances ni `Resources/`.
- **No reemplaza arte original.** La burbuja ya corregida (`VDC-BUG-CUST-001`: posición, nombre de cliente, nombre de receta y prioridad de `finishedDishSprite`) se toma como base cerrada; todo lo nuevo es **aditivo** (nodos hijos nuevos).
- Nada de este documento autoriza C#. La implementación corresponde a `VDC-ORD-005-NV` (contador `mm:ss` en el personaje), `VDC-ORD-003-OC`/`VDC-ORD-009-OC` (proyección y estados) y `VDC-ORD-010-NV` (pizarra y responsive).
- Todo nombre de campo, nodo o estado que no pude verificar en el código real aparece marcado **`PENDIENTE_CONFIRMAR`**. No se inventan campos nuevos de gameplay.
- Arte gráfico nuevo (iconos, 9-slices) no se produce aquí: se declara como **`PENDIENTE_ARTE`** con su especificación.

### 0.1. Base real verificada (solo lectura)

| Elemento | Evidencia en el repositorio (baseline) |
|---|---|
| Burbuja | `CustomerController.EnsureOrderBubbleVisual()` crea/reutiliza `OrderBubbleRoot` con hijos `BubbleBG` (sorting 20), `OrderIcon` (y=0.78, sorting 22), `PatienceBarRoot` con `PBarBG` (sorting 21) y `PBarFill` (localPosition x=-0.625, sorting 23), `CustomerNameText` (y=2.12) y `RecipeNameText` (y=1.48). Escala de globo `OrderBubbleWorldScale=0.48`, separación sobre la cabeza `0.12`, icono normalizado a `0.46` |
| Icono del plato | `GetOrderDisplaySprite()` = `finishedDishSprite != null ? finishedDishSprite : icon` |
| Nombre del cliente | `GetCustomerDisplayName()` = `characterAppearance.displayName` → `customerData.customerTitle` → fallback por nombre de objeto |
| Nombres y textos de burbuja | `UpdateOrderBubbleText()` escribe nombre de cliente y `orderedDish.recipeName`. No existe aún etiqueta `mm:ss` |
| Paciencia | `currentPatience` / `maxPatience` (60 s por defecto); descuento único `currentPatience -= Time.deltaTime` dentro de `OrderAndEatRoutine` mientras `currentState == WaitingForFood`; a 0 se retira la orden de la mesa, se aplica una penalización de reputación y el cliente se va |
| Barra de paciencia | `Update()` interpola el color del relleno de forma continua: ratio>0.5 amarillo→verde; ratio<=0.5 rojo→amarillo. Es color continuo, **no** comunica umbrales discretos |
| Visibilidad de la burbuja | Visible en `DecidingOrder` (icono y barra apagados) y en `WaitingForFood`; se apaga al comer, al agotarse la paciencia y al devolver el cliente al pool (`OnSpawnFromPool`) |
| Mesa | `Table.pendingDinerOrders` (`DinerOrderInfo` con `customer`, `recipe`, `isServed`, `isDeliveryReserved`, `deliveredDish`), `RegisterDinerOrder`, `FindPendingOrderForRecipe`, `FulfillDinerOrder`, `RemoveDinerOrder`, `HasUnservedOrders()`. **No existe campo de número/etiqueta de mesa** |
| Grupos | `CustomerController.isPartyMember`, `partyController`, `isParty`; `CustomerPartyController.partyName`, `DisbandPartyAndLeave()`, `NotifyMemberServed()` |
| HUD | `HUDController` expone `buildModeButton`, `inventoryButton`, `questButton`, `marketButton`, `openCloseButton`, `staffButton`, `masteryButton`. **No existe botón «Comandas»** |
| Layout del HUD | `RestaurantHUDPresentation.ApplyLayout()` trabaja en **píxeles físicos** (`unitsPerPixel = 1/canvas.scaleFactor`): top bar 82 px (horizontal) / 140 px (apilado), botones de 48–54 px de alto, `actionDock` de 4 botones (164×54 px) en la franja derecha horizontal y 2×2 (108 px de alto) en la franja inferior izquierda cuando `width < 1100 || width < height`, dejando libre la esquina inferior derecha para el teléfono (comentario explícito en el código) |
| Teléfono | `PhoneUIController.ApplySafeArea()` ancla el tab del teléfono abajo a la derecha con desplazamientos de 24 px y 22 px sobre el área segura; el panel del teléfono aparece con `bottomOffset` mínimo de 110 unidades de canvas del teléfono. El tab mide ~215 unidades de ancho por ~62 de alto antes de escalar |
| Canvas | Canvas principal del restaurante: `ScaleWithScreenSize` con `referenceResolution = 1920×1080` y `matchWidthOrHeight = 0.5`; `CookStationUI` cambia a `ConstantPixelSize` (escala 1) cuando la pantalla es vertical |
| Safe area | `SafeAreaFitter` reajusta anclas cuando cambia `Screen.safeArea` |
| Avisos de umbral | `VDC-ORD-007-OC` define avisos 60/30/10 **una sola vez** por pedido; la UX de urgencia debe ser compatible (sin parpadeo repetido) |
| Pizarra | No existe equivalente; `ADR-ORDER-05` fija que sea **modal compacto del HUD**, separado del dock del teléfono, con cierre inmediato y sin pausar la simulación |

---

## 1. Burbuja de pedido sobre el personaje

### 1.1. Anatomía aditiva (no se reemplaza nada)

Se conservan `BubbleBG`, `OrderIcon`, `PBarBG`, `PBarFill`, `CustomerNameText` y `RecipeNameText` tal como están. Se agregan, como hijos nuevos de `OrderBubbleRoot`:

1. `PatienceCountdownLabel` — etiqueta `mm:ss` (responsable: `VDC-ORD-005-NV`). Se sugiere `characterSize` igual al de `RecipeNameText` (≈0.052) para no alterar la escala autorada del globo y `sortingOrder` 24–25, dentro del rango que ya usa la burbuja.
2. `UrgencyBadge` — icono de forma + texto corto del estado (`!`, `!!`, `!!!` legibles o glifo propio). **`PENDIENTE_ARTE`**.
3. `GroupChip` — chip de pertenencia a grupo con contador de subpedidos. Solo aparece si `isParty` es verdadero.

**Qué se muestra SIEMPRE durante `WaitingForFood`** (regla inviolable, HU-003):

- Nombre del cliente (`CustomerNameText`, ya existente).
- Nombre exacto de la receta (`RecipeNameText`, ya existente; nunca un texto genérico).
- Sprite del plato pedido con prioridad `finishedDishSprite` y respaldo en `icon` (ya existente).
- Tiempo restante `mm:ss` calculado como `CeilToInt(max(0, currentPatience))` desde la **misma** variable `currentPatience` (nunca un segundo temporizador).

No se agrega collider ni raycast nuevo a la burbuja: el toque sobre el comensal sigue resolviéndose con el `CircleCollider2D` existente de `CustomerController` (`PENDIENTE_CONFIRMAR` si el propietario quiere además tocar la burbuja).

### 1.2. Los tres estados

Los estados del globo son `Normal`, `Urgente` y `Grupo`. `Normal`/`Urgente` son excluyentes entre sí; `Grupo` es un **modificador simultáneo** (un miembro de grupo puede estar en `Normal` o en `Urgente`).

| Estado | Disparador (sobre `currentPatience/maxPatience`) | Globo | Icono/forma (no solo color) | Etiqueta del estado |
|---|---|---|---|---|
| `Normal` | > 60 % y 60 %–30 % | Marco de madera claro, barra verde/amarilla (ya existente) | Sin badge | `Tranquilo` (>60 %) / `Esperando` (60–30 %) |
| `Urgente` | 30 %–10 % y 10 %–0 % | Marco con bisel ámbar y sombra de contacto marcada | Badge naranja de 1 trazo (30–10 %) y badge rojo de 2 trazos + borde dentado (10–0 %) | `Apurado` / `Por irse` |
| `Grupo` | `isParty == true` | Igual al estado de fase, más `GroupChip` | Chip con silueta de dos cabezas y contador `n/N` | `Mesa compartida` |

**Regla anti-parpadeo (compatible con 60/30/10 una sola vez):** el paso a `Urgente` produce **una** animación de entrada de 0.6 s (destello suave + escala 1.0→1.06→1.0) y luego el globo queda **estático** en el nuevo estado. No hay pulso continuo, no hay parpadeo por frame, y cruzar el mismo umbral dos veces en el mismo pedido no vuelve a animar.

**Transiciones:** la detección es por **cruce** de umbral (se recuerda el último umbral notificado), no por comparación de igualdad de floats, de modo que un frame lento que salte del 32 % al 8 % produzca un único cambio de estado visible (`Apurado` → `Por irse`) y un único aviso.

**Regla de urgencia no basada en color (HU-006, HU-015):** el estado siempre se comunica por al menos dos canales simultáneos — forma del badge (0, 1 o 2 trazos + dentado) y texto (`Tranquilo`, `Esperando`, `Apurado`, `Por irse`). El color es el tercer canal, nunca el único.

### 1.3. Wireframe — burbuja en desktop 16:9 (1600×900)

```text
   patrón de lectura del globo (izquierda -> derecha, arriba -> abajo)

     +-----------------------------------------+
     |   Paulina                     !         |   CustomerNameText  + UrgencyBadge (1 trazo)
     |   +-------------+        00:47          |   OrderIcon        + PatienceCountdownLabel
     |   |  PLATO 64px |   Completo italiano   |   RecipeNameText
     |   +-------------+                       |
     |   [#################>          ]        |   PBarBG / PBarFill (existentes)
     |                   \/                    |   cola del globo (BubbleBG existente)
     +-----------------------------------------+
                 (  o o  )
                  \ | /
                   / \
              ======+=======                     sombra de contacto del comensal (existente)
```

- El globo completo está escalado a `0.48` en unidades de mundo (`OrderBubbleWorldScale`), por lo que **no** se declara un tamaño en píxeles: la legibilidad se valida en pantalla (**`PENDIENTE_CONFIRMAR`**: tamaño ortográfico de la cámara y encuadre por defecto, para medir la etiqueta `mm:ss` contra el objetivo de ≥14 px físicos).
- El orden de lectura vertical ya existe: nombre arriba, icono al centro, receta bajo el icono, barra abajo. La etiqueta de tiempo va a la **derecha del icono** para que no compita con el nombre de la receta.

### 1.4. Wireframe — burbuja en portrait 20:9 (1080×2400)

```text
   (aS1) en pantalla vertical el globo se acerca al borde superior del personaje;
         el ancho de pantalla es estrecho: el globo no debe cortarse ni solaparse
         con el HUD superior.

     +---------------------------+
     |  Paulina        !         |
     |  +--------+    00:47      |
     |  | PLATO  |  Completo     |
     |  |  64px  |  italiano     |
     |  +--------+               |
     |  [###########>     ]      |
     |            \/             |
     +---------------------------+
            ( o o )
             \|/
             / \
        ======+======
```

- **Nombre de receta a dos líneas como máximo** (`Completo` / `italiano`); nunca truncar a una sola palabra.
- Si el personaje queda junto al borde lateral, el globo se desplaza horizontalmente para no salir del área segura, pero **conserva** el anclaje vertical sobre la cabeza (`visualRenderer.bounds.max.y + 0.12`).
- La regla de validación obligatoria es 540×960 (9:16). Las mismas restricciones aplican sin cambios; en ese tamaño, con la escala documentada del canvas (0.5), las tipografías del HUD se declaran en píxeles físicos, por lo que la etiqueta `mm:ss` debe medirse ≥14 px reales.

### 1.5. Wireframe — burbuja en estado `Grupo` (aplica a 16:9 y 20:9)

Cuatro comensales sentados en la misma mesa: **un globo por comensal** (no se fusionan relojes), con desplazamiento vertical escalonado para evitar el solape total y un chip compartido en el globo del primer asiento.

```text
        [ Mesa compartida 3/4 ]                 <- GroupChip, se dibuja una vez por mesa
     +---------------------+
     |  Diego      !       |    00:41        <- asiento 0 (globo principal, +0.00)
     |  +------+ cazuela   |
     |  |PLATO |           |
     |  +------+ [#####>  ]|
     +---------------------+
         +--------------------+
   +0.10 |  Camila         |  | 00:12        <- asiento 1 (globo desplazado +0.10)
   |     |  +------+ Charq. |  |
   |     |  |PLATO |        |  |
   |     |  +------+ [##> ] |
   |     +--------------------+
   |         +--------------------+
   +0.20  ...|  Andrés        |  | 00:33     <- asiento 2 (globo desplazado +0.20)
            +--------------------+
```

Reglas del estado `Grupo`:

- **No se colapsa información:** cada subpedido conserva su propio `mm:ss` y su propio icono, porque cada comensal tiene su propio `currentPatience`.
- El desplazamiento escalonado es de **+0.10 unidades de mundo por asiento**, aplicado sobre el anclaje natural del globo; con 4 asientos el apilado total es de 0.30 unidades, verificable contra la altura del personaje (`CharacterAppearanceController.TargetWorldHeight`) al momento de la integración.
- El chip `n/N` cuenta subpedidos activos (no servidos) de la mesa. Se deriva de `Table.pendingDinerOrders` (campo existente) y de `isParty`; **la fuente de proyección la define `VDC-ORD-003-OC`** y su forma exacta queda **`PENDIENTE_CONFIRMAR`**.
- Si un integrante del grupo agota su paciencia, la política vigente (`ADR-ORDER-02`) retira al grupo completo y cancela los subpedidos de forma atómica; la UX debe mostrar el globo saliente y **desaparecer todos** los globos de esa mesa sin dejar restos.

---

## 2. Pizarra de comandas (modal compacto del HUD)

### 2.1. Contrato de comportamiento (`ADR-ORDER-05`)

1. **Punto de entrada:** botón `Comandas · N` en el dock de acciones del HUD, con el mismo tamaño y tratamiento que los botones existentes (`164×54 px` en horizontal; celda del dock 2×2 de `48 px` de alto en apilado). El contador `N` es el número de pedidos aún válidos. Señal de urgencia del propio botón cuando alguna comanda está ≤30 %.
2. **Modal compacto**, no pantalla completa. Nunca cubre el 100 % del alto ni del ancho.
3. **Cierre inmediato:** botón `X` en el encabezado, botón de entrada (alterna) y tecla `Esc`/botón atrás en móvil. El cierre **no pausa** la simulación, no altera tiempos, no cancela pedidos y no reordena la cola.
4. **No invade el dock del teléfono:** el modal respeta la franja inferior derecha reservada por `PhoneUIController` y la franja del dock de acciones.
5. **Un solo modal con foco:** si el modal de cocina (`CookStationUI`) está abierto, el toque en `Comandas` primero cierra ese modal; nunca se apilan dos modales. Igual criterio para cualquier panel que ya tenga foco.
6. **Refresco por eventos** (`OnCustomerOrdered`, `OnCustomerServed`, `OnCustomerLeft`, `OnDishReady`, `OnDishDelivered`) y refresco del texto `mm:ss` a frecuencia visual acotada (no por frame). Cada apertura/cierre vuelve a proyectar desde las fuentes reales: sin tarjetas duplicadas ni suscripciones repetidas.
7. **Cero registros huérfanos:** si el cliente se desactiva o vuelve al pool, su tarjeta desaparece en el mismo refresco.
8. **Orden de la lista:** menor paciencia primero (los pedidos sin reloj, al final).

### 2.2. Estructura por tarjetas

Encabezado fijo del modal:

- Título `COMANDAS PENDIENTES`, botón `X`, y resumen `3 platos · 2 mesas`.
- Contador visible en todo momento, derivado de la proyección central (no del número de tarjetas dibujadas, para que no mienta si hay recortes).

Tarjeta individual (pedido de un comensal):

```text
+-------------------------------------------------------+
| Mesa 01                       [ ICONO ]  URGENTE 00:12 |
| Completo italiano                                     |
| Estado: En preparación                                |
| [ Ver mesa ]                                          |
+-------------------------------------------------------+
```

Campos de la tarjeta, en orden de lectura:

1. **Mesa** — etiqueta de mesa. Hoy no existe campo de número/etiqueta en `Table` (**`PENDIENTE_CONFIRMAR`**; alternativa provisional: usar `FurnitureSO.furnitureName` o un índice estable asignado por el servicio de proyección, nunca un `GetInstanceID`).
2. **Comensales** — solo en tarjeta grupal (`Mesa 03 — 3 comensales`).
3. **Receta** — nombre desde `RecipeSO` (dato autoritativo), con el sprite del plato (`finishedDishSprite` → `icon`).
4. **Estado del plato** — uno de los estados definidos por HU-007: `Recibido`, `Faltan insumos/estación`, `En preparación`, `Listo en mostrador`, `En reparto`, `Servido`, `Cancelado/Abandonado`. La derivación es responsabilidad de `VDC-ORD-003-OC`/`VDC-ORD-009-OC`; su representación visual se especifica aquí. **`PENDIENTE_CONFIRMAR`**: fuente exacta de `Faltan insumos/estación` y de `En reparto`.
5. **Paciencia `mm:ss`** — solo cuando el pedido está en espera (`WaitingForFood`). Si el estado no tiene reloj aplicable se muestra `--:--` (nunca `00:00` falso, que significa abandono inminente).
6. **Acción `Ver mesa`** — resalta la mesa (HU-008). No teletransporta NPCs, no interrumpe cocina ni servicio, no roba foco si hay otro modal abierto.

Tarjeta grupal: una tarjeta con encabezado de mesa y **una subfila por comensal**; el plato entregado resuelve solo su subfila; la tarjeta desaparece cuando no quedan subfilas activas.

### 2.3. Wireframe — pizarra en desktop 16:9 (1600×900)

```text
+--------------------------------------------------------------------------------+
| [ ZONA DE JUEGO / COCINA                              ] |  +--------------------+ |
|                                                         |  | COMANDAS       X  | |
|                                                         |  | 3 platos · 2 mesas| |
|                                                         |  +--------------------+ |
|                                                         |  | Mesa 01      ! 00:12| |
|                                                         |  | [ICONO] Completo   | |
|                                                         |  | italiano           | |
|                                                         |  | Estado: En prepar. | |
|                                                         |  | [  Ver mesa  ]     | |
|                                                         |  +--------------------+ |
|                                                         |  | Mesa 03 - 2 comens.| |
|                                                         |  |  [ICONO] Cazuela   | |
|                                                         |  |  Estado: Recibido  | |
|                                                         |  |        --:--       | |
|                                                         |  |  [ICONO] Charquican| |
|                                                         |  |  Estado: Listo     | |
|                                                         |  |        en mostrador| |
|                                                         |  +--------------------+ |
|                                                         |  | Menor paciencia 1o | |
|                                                         |  +--------------------+ |
|                                                         |   (dock de acciones) | |
|                                                         |   [Const][Inv]       | |
|                                                         |   [Misiones][Mercado]| |
+--------------------------------------------------------------------------------+
```

Notas del layout horizontal:

- El modal se ancla **a la derecha pero desplazado 188 px** desde el borde derecho, para no tocar el `actionDock` (que ocupa 164 px + 12 px de margen).
- Ancho objetivo: `min(460, width × 0.34)`. En 1600×900 → 460 px (28.8 % del ancho).
- Alto objetivo: `min(620, height − top − 12)`, con `top = 82 px` (top bar) `+ 12 px`. En 1600×900 → 620 px (68.9 % del alto).
- El modal deja libres la zona de juego, el top bar y el dock de acciones: **no es pantalla gigante**.

### 2.4. Wireframe — pizarra en portrait 20:9 (1080×2400)

```text
+--------------------------------------+
| TOP BAR (nivel / oro / reloj)        |  <- 140 px, siempre visible
+--------------------------------------+
| +----------------------------------+ |
| | COMANDAS                      X  | |  <- cabecera pegajosa del modal
| | 4 platos - 3 mesas               | |
| +----------------------------------+ |
| | Mesa 01            !  URGENTE    | |
| | [ICONO] Completo italiano  00:12 | |
| | Estado: En preparacion           | |
| | [        Ver mesa        ]       | |
| +----------------------------------+ |
| | Mesa 03 - 3 comensales    grupo  | |
| |  [I] cazuela          00:49      | |
| |      Estado: Recibido            | |
| |  [I] Charquican       00:35      | |
| |      Estado: Listo en mostrador  | |
| |  [I] Pastel de choclo 00:08      | |
| |      Estado: En reparto          | |
| +----------------------------------+ |
| |  (scroll interno si hay mas)     | |
| +----------------------------------+ |
+--------------------------------------+
|  FRANJA RESERVADA (no se dibuja aqui)|
|  [dock de acciones 2x2]   [telefono] |
+--------------------------------------+
```

Notas del layout vertical:

- Modal tipo **hoja superior compacta**: borde superior en `top = 140 + 12 = 152 px`; borde inferior en `height − 132 px`.
- En 540×960 → ocupa y 152..828 (676 px = 70 % del alto), ancho = `min(520, width − 24)` = 516 px.
- **Franja inferior reservada de 132 px** que no puede recibir contenido ni hitboxes del modal: cubre el dock de acciones (120 px) y el tab del teléfono (~63 px desde el borde inferior, con su desplazamiento sobre el área segura).
- Contenido con **scroll interno** cuando hay más de 2 tarjetas; la cabecera y el resumen permanecen fijos para que el `X` esté siempre accesible.
- Con un solo pedido el modal se acorta a la altura de su contenido (mínimo 2 tarjetas de alto), evitando una sábana vacía.

### 2.5. `Ver mesa` — selección y resaltado (HU-008)

- Toque en la tarjeta o en el botón `Ver mesa` → la mesa objetivo se resalta con un contorno pulsante **de una sola pasada** (0.9 s) y un pin de 1.2 s sobre la mesa; el resaltado no altera la simulación.
- **Centrado de cámara opcional y no invasivo:** solo si no hay otro modal activo y solo con desplazamiento suave; la cámara no debe quedar bloqueada ni impedir el paneo del jugador (`CameraController2D` existente).
- No hay teletransporte de NPCs, no se abren mesas de construcción, no se roba foco al modal de cocina.
- Si la mesa ya no existe (fue vendida o movida en modo construcción), la tarjeta se marca `Mesa no disponible` y la acción se deshabilita; el pedido sigue visible hasta que el cliente salga (HU-017 / QA-17).

### 2.6. Accesibilidad del modal (HU-015)

- **No solo color:** cada estado del plato lleva texto literal + icono propio; cada nivel de urgencia lleva badge de forma distinta + etiqueta (`Apurado`, `Por irse`). Un usuario con deuteranopia debe distinguir todos los estados sin ver el matiz.
- **Contraste:** texto oscuro sobre tarjeta clara (la paleta actual del HUD usa `ColorTextLight` sobre madera; en la pizarra se propone tarjeta crema con texto oscuro, y encabezado en madera con texto claro). Objetivo de contraste ≥4.5:1 en textos y ≥3:1 en bordes/iconos.
- **Tamaños táctiles:** el **objetivo mínimo es 44–48 px físicos** para todos los controles del modal y de la burbuja interactiva; texto mínimo 14 px físicos, con 18 px para `mm:ss` y 16–18 px para nombres de receta.
- **Sin parpadeo insistente:** ninguna animación del modal se repite en bucle; el único movimiento es el refresco del reloj y el resaltado puntual de `Ver mesa`.
- **Scroll:** arrastre libre dentro del panel, sin competir con el paneo de cámara (el panel consume el gesto cuando el puntero está dentro de su rect).
- **Aviso del contador:** el botón `Comandas · N` anuncia urgencia con icono + texto, no solo cambiando de color.

---

## 3. Adaptación 540×960 (9:16) y 1600×900 (16:9)

| Aspecto | 1600×900 (16:9, horizontal) | 540×960 (9:16, apilado) |
|---|---|---|
| Escala del canvas del HUD | `ScaleWithScreenSize` 1920×1080, match 0.5 → 1 unidad ≈ 0.833 px; el layout coloca en píxeles y convierte con `unitsPerPixel` | Misma convención en píxeles; **verificar** si el HUD conmuta a `ConstantPixelSize` como hace `CookStationUI` en vertical (**`PENDIENTE_CONFIRMAR`**) |
| Controles | 48–54 px de alto (regla del dock actual) | 48 px de alto mínimo; celdas del dock 2×2 |
| Pizarra | Columna derecha, 460×620 px, desplazada 188 px del borde derecho | Hoja superior ancha (516 px) y 676 px de alto, con scroll |
| Burbuja | Globo de 0.48 unidades de mundo, icono 0.46 | Mismo globo; receta a 2 líneas; desplazamiento lateral para no salir del área segura |
| Zonas prohibidas | Franja derecha 188 px (dock de acciones) + top bar 82 px | Franja inferior 132 px (dock 120 px + teléfono ~63 px) + top bar 140 px |
| Textos | 14–18 px físicos | Idénticos; no se reducen fuentes, se reduce contenido por tarjeta (estado a 2 líneas) |

**Reglas de “no pantalla gigante”:**

1. El modal nunca ocupa el 100 % del ancho ni del alto; siempre quedan visibles el top bar y el punto de entrada.
2. Ancho máximo 460 px en horizontal y `width − 24 px` en vertical; alto máximo 620 px en horizontal y `height − 152 − 132 px` en vertical.
3. Si el contenido excede el alto, se resuelve con **scroll**, nunca encogiendo la tipografía por debajo de 14 px ni las tarjetas por debajo de 72 px de alto.
4. Ninguna tarjeta se dibuja sobre las franjas reservadas del dock, del teléfono o del modal de cocina.
5. El modal no se redimensiona por “match” a pantallas ultrapanorámicas: en 20:9 se usan las mismas cotas que en 16:9 (el ancho de la hoja se limita por `min(520, width-24)`), dejando el excedente como zona de juego.

---

## 4. Cumplimiento de criterios de aceptación

| Criterio de la tarjeta | Estado | Evidencia en este documento |
|---|---|---|
| Burbuja/pizarra en desktop + portrait | Cumple | §1.3, §1.4, §2.3, §2.4 (wireframes 16:9 y 20:9) y §3 |
| Estados normal / urgente / grupo | Cumple | §1.2 (tabla de estados del globo), §1.5 (grupo con subfilas y chip), §2.2 (tarjeta grupal), §2.4 |
| Safe area | Cumple | §1.4 (desplazamiento lateral y anclaje superior), §2.4 y §3 (franjas reservadas derivadas de `PhoneUIController.ApplySafeArea` y `RestaurantHUDPresentation`, que ya operan sobre `Screen.safeArea`) |
| 44–48 px táctiles | Cumple | §2.6 y §3: 48 px mínimo para controles (regla del dock existente), 48–54 px en las acciones del modal, texto ≥14 px |
| Sin reemplazar arte original | Cumple | §0 y §1.1: nodos aditivos (`PatienceCountdownLabel`, `UrgencyBadge`, `GroupChip`), sin tocar `BubbleBG`, `OrderIcon`, `PBar*`, `CustomerNameText`, `RecipeNameText`; arte nuevo declarado `PENDIENTE_ARTE` |
| Sin integrar escena | Cumple | §0: no se abre Unity, no se edita C#, escenas, prefabs, `Resources/` ni originales |

Cobertura de historias: HU-003 (§1.1), HU-005 (§2.1–§2.4), HU-006 (§1.2, §2.6), HU-008 (§2.5), HU-015 (§2.6, §3).

---

## 5. `PENDIENTE_CONFIRMAR` (no verificado en el baseline)

1. **Etiqueta/número de mesa:** no existe campo en `Table`; `FurnitureSO.furnitureName` es lo único cercano. Definir en `VDC-ORD-003-OC` antes de dibujar `Mesa NN`.
2. **Fuente de `Faltan insumos/estación` y `En reparto`:** los estados provienen de HU-007; su derivación no está cerrada.
3. **Escala real del canvas del HUD en portrait:** si en vertical sigue siendo 1920×1080/match 0.5, la equivalencia px→unidades cambia; `CookStationUI` ya conmuta a `ConstantPixelSize` en vertical, pero no pude verificar el HUD principal sin abrir Unity.
4. **Tamaño en pantalla de la burbuja:** falta el encuadre/zoom por defecto de la cámara del restaurante para medir `mm:ss` en píxeles físicos.
5. **Existencia previa de un botón «Comandas»:** `HUDController` no lo declara hoy; confirmar que no exista en un prefab de escena antes de agregarlo en `VDC-ORD-010-NV`.
6. **Chip de grupo `n/N`:** su fuente exacta (proyección de `pendingDinerOrders` vs. proyección de sesión) la define `VDC-ORD-003-OC`.
7. **Radio de apilado de globos en grupo:** el desplazamiento propuesto (+0.10 por asiento) debe validarse contra `CharacterAppearanceController.TargetWorldHeight` en la escena real.
8. **Comportamiento en `DecidingOrder`:** la burbuja se muestra sin icono ni barra durante los 2 s de decisión; confirmar si el chip de grupo debe aparecer ya en esa fase.

## 6. `PENDIENTE_ARTE` (mockups y sprites nuevos, no producidos aquí)

1. Iconos de urgencia 16×16 px (0 trazos, 1 trazo ámbar, 2 trazos rojos con dentado), PPU 16, `FilterMode = Point`, sin compresión.
2. Chip de grupo 24×12 px con silueta de dos cabezas.
3. Icono de la entrada `Comandas` para el dock (mismo contrato que los iconos `ui_icon_*` existentes del HUD).
4. Marco 9-slice del modal con bordes ≥8 px (madera del HUD) más tarjeta crema interior; el `pixelsPerUnitMultiplier` lo normaliza `RestaurantHUDPresentation.SetSkin`, por lo que el PPU exacto no es bloqueante (**`PENDIENTE_CONFIRMAR`** el PPU usado por los 9-slice actuales de `Resources/UI`).
5. Iconos de estado del plato 16×16 px (recibido, en preparación, listo en mostrador, en reparto, servido, bloqueado).
6. Pin/contorno de resaltado de mesa (mundo, PPU 16).

Todos los artefactos nuevos deberán cumplir el contrato de importación del proyecto (`Sprite (2D and UI)`, `PPU 16` cuando aplique, `Point`, `Compression = None`) y no reemplazar ningún PNG existente.

---

## 7. Fuentes consultadas y trazabilidad

- `Assets/_Drop/Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md` — HU-003, HU-005, HU-006, HU-008, HU-015 y §3 completo (HUD, panel de ejemplo, reglas móviles), §4 y §4.1.
- `Assets/_Projet/Documentation/ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md` — §1 (estado real de burbuja/paciencia/UI), §3 (`ADR-ORDER-05`), §4 fila `VDC-ORD-010-NV` (aceptación de destino).
- `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/ACTUALIZACION_GIT_19_OCT_2026.md` — corrección ya aplicada de la burbuja y prioridad de `finishedDishSprite`.
- `Assets/_Projet/Documentation/DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md` — avisos 60/30/10 una sola vez (`VDC-ORD-007-OC`).
- Lectura de solo lectura en `Assets/_Projet/Scripts/`: `Customers/CustomerController.cs`, `Customers/CustomerPartyController.cs`, `Restaurant/Table.cs`, `UI/HUDController.cs`, `UI/RestaurantHUDPresentation.cs`, `UI/PhoneUIController.cs`, `UI/CookStationUI.cs`, `UI/SafeAreaFitter.cs`, `Core/Editor/RestaurantSceneSetupEditor.cs`.
- Prohibiciones respetadas: no se abrió Unity, no se editó nada fuera de `Assets/_Projet/Documentation/DesignProposals/VDC-ORD-008/`, no se tocaron `_Drop`, bitácoras, documentos de análisis/distribución, C#, escenas, prefabs, `Resources/` ni partidas. Sin commit ni push.
- Entry estilo de fecha en UTC según el formato observado en `AI_SESSION_LOG.md`, sin escribir en esa bitácora.

**Fin del documento.**
