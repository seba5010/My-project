# Legibilidad en el restaurante · 19 de diciembre de 2026

## Qué muestra la captura

No encontré un oscurecimiento general del jugador. Dejé intactos el color, la iluminación, el material, la sombra y el orden de los personajes. Hay dos indicios importantes para interpretar `JUEGO_DUENO/captura_dueno_1612_mario.png` (233 × 261 px).

* El registro `JUEGO_DUENO/editor_20261219_1609.log:1577,1590,2160` confirma a Mario como protagonista y a Jorge como ayudante, ambos ChefBlack. Los puños rojos y el calzado gris de la figura visible encajan mucho mejor con Jorge de espaldas. El recorte por sí solo no identifica el GameObject.
* En x = 99…124, las filas y = 141 y 142 son íntegramente RGB (48,37,43), el borde inferior del mesón. Debajo aparecen hombros, torso, manos y piernas. Falta la parte superior que correspondería a la cabeza. Es compatible con una oclusión por el mueble además de la orientación de espaldas. No se puede atribuir a un renderer concreto sin observar la partida.

### Medición RGB

Coordenadas en píxeles desde arriba a la izquierda. Comparé el cuadro 8 de `Assets/_Projet/Generated/CharacterSprites/{mario,jorge}/movimientos_rnchef_reconstructed.png` (x = 0…127, y = 256…383). Para aproximar el tamaño proyectado, muestreé en memoria cada celda de 128 × 128 a 73 × 73 con interpolación bilineal y alineé (23,34) con (99,144) del recorte. No guardé ni modifiqué imágenes. Es una comparación de apariencia y no una reconstrucción exacta del filtro de pantalla.

| Región de la captura | Captura | Mario | Jorge |
|---|---|---|---|
| Torso, mediana x 105…118, y 145…156 | 38,37,39 | 60,5 · 48 · 48 | 37,36,37 |
| Pantalón, mediana x 105…118, y 164…173 | 36,5 · 35 · 37 | 34,31,31 | 34,32,33 |
| Puño izquierdo en (100,158) | 147,28,25 | 244,166,121 | 139,25,21 |
| Suela, media x 106…109, y 177 | 184,179,179 | 134,116,101 | 149,144,144 |

El error absoluto medio por canal en x = 105…118, y = 144…173 fue 11,47 con Mario y 4,16 con Jorge. El pantalón y las suelas superan en brillo a ambas referencias. Un tinte oscuro uniforme no explica esas diferencias ni el cambio de piel a puño rojo.

### Comprobaciones de renderizado, sin cambios

Rutas de código relativas a `Assets/_Projet/Scripts/`. Los números corresponden al árbol local.

* `../Scenes/02_Restaurant.unity:32179,32307–32312` configura PlayerAvatar_Chef con color blanco opaco. `Characters/PlayerController.cs:222–223,289–292` aplica personaje y atuendo y actualiza profundidad según Y. En y = −8 resulta orden 90. `Cooking/KitchenActor.cs:606` usa la misma fórmula. `Managers/WorkerManager.cs:79` inicializa al ayudante creado sin prefab con orden 5. Son rutas distintas.
* `Characters/PlayerController.cs:598–607` crea la sombra de contacto en los pies un orden por detrás al construirla. `Characters/CharacterMiracleAura.cs:195` también sitúa el efecto detrás. `Characters/CharacterAppearanceController.cs:104,125–136` calibra a 1,20 unidades. `../Resources/Characters/mario.asset:94` y `../Art/Animations/Characters/mario/ChefBlack/Idle_Up.anim:24` enlazan el controlador y la hoja de referencia.
* `Environment/DayNightVisualController.cs:188–190,205–214,617–665` desactiva el velo, limita el tinte a fondos y aplica material sin iluminación a renderers de juego protegidos. No encontré una ruta de Light2D o de interior que ennegrezca al protagonista en esta escena.

**Opciones sin aplicar.** Verificar primero a Jorge y Mario juntos frente al molino, comparando sus capas con las del mesón durante la partida. Si se confirma la oclusión, evaluar que el ayudante use la profundidad por pies del jugador. Para mostrar el rostro al terminar una tarea, otra opción es volver a la pose frontal en reposo. También se puede elegir ChefWhite para aumentar el contraste.

## Comida y estaciones

El rectángulo naranja forma parte del dibujo de la cubierta, visible en `../Resources/Furniture/Unidos/kitchen_worktop/kitchen_worktop_solo.png`. Coinciden la tabla, el cuchillo y siete colores muestreados. La tolva y la manivela bajo el temporizador corresponden a `../Art/Furniture/Kitchen/Stations/station_molino.png` y sus cuadros de `../Resources/Furniture/KitchenMotion/station_molino.png` (`Building/KitchenFurniturePresentation.cs:225–246,491–494`). Esos detalles permanecen al tamaño del mueble. El cambio afecta a comida independiente y al resultado listo del molino. No agrandé el temporizador ni alteré arte.

Los tamaños son máximos del lado mayor del sprite en unidades de mundo. La tinta visible puede ocupar menos por transparencias. Con cámara ortográfica 5 y casilla de una unidad, 0,68 equivale al 6,8 % de la altura de la vista, unos 41 px en una vista de 600 px. La altura del recorte no es la de la pantalla completa.

| Archivo | Antes | Después | Motivo |
|---|---|---|---|
| `Cooking/DishInstance.cs` | 35,60–62,82–89,155 · 0,55 general | 35–36,61–66,84,150–152 · 0,68 sobre superficie y 0,55 en mano | Compensa la escala del padre y actualiza la base de animación al cambiar de estado. |
| `Cooking/CookingStation.cs` y `Cooking/ApplianceWorkstation.cs` | 386,398,448 y 307 · 0,55 heredado | Mismas líneas · 0,68 heredado | Las dos rutas de plato listo, la cocción y la salida de aparatos usan el cálculo común. Se mantienen las capas 9/10 de cocción y plato con socket y 20 de la salida de aparato. |
| `Restaurant/FurnitureSocketHost.cs` | 477–482 · apoyo con escala heredada | 479–507 · hasta 0,68, limitado por borde y 94 % de la separación próxima | Ajusta ingredientes y platos antes de apoyar la base, también al restaurar. Conserva los props. |
| `Crafting/CraftingStation.cs` | 290–298 · icono sin ajustar solo si había indicador | 290–314 · producto real hasta 0,68 | El molino tiene indicador nulo en `../Scenes/02_Restaurant.unity:25100`. Si falta, se crea al tener producto listo con el mismo orden 20 de `Core/RestaurantBootstrap.cs:2379–2385`. |
| `Restaurant/Table.cs` | 236–273,1079,1118–1119,1264–1306 · caja 0,21 × 0,18125 | 236–255,1041–1046,1067,1106–1107,1252–1295 · 0,60 lateral o en mesas anchas, 0,32 central en 2×2 | Centra en la vajilla y separa las plazas para cuatro servicios sin superponerlos. En 1×1 se aplica el factor ½. Escala también el bajoplato y ajusta cubiertos y vaso. |
| `Restaurant/DeliveryCounter.cs` | 324–364,425–451,525–585 · 0,23625 × 0,203125 en bandeja, separación fija fuera de ella | 312–337,351–375,436–464,538–576 · hasta 0,68 y 92 % del paso disponible | Reparte el ancho entre al menos tres plazas. En tres casillas caben cuatro platos de 0,68 o seis de 0,46. El bajoplato sigue al plato. Conserva los órdenes y las filas escalonadas. |

No se añadieron halos ni se cambiaron órdenes existentes. No se editaron escenas, PNG, metadatos, tutoriales ni los dos runners reservados.

## Verificación

* `Core/Editor/ServingAndFacadesV2EditModeTests.cs:105,208,287` → 106–141,245–246,326–328. Pruebas de escala con padre no uniforme, transporte, cuatro platos dentro de la cubierta de madera, tamaño lateral y alineación de bandeja de 1,5 unidades.
* `Core/Editor/SurfaceSlotsSystemEditModeTests.cs:267` → 268–269. Comprueba 0,68 al restaurar el ingrediente y mantiene la prueba de apoyo.
* `Core/Editor/TableSurfaceSlotsEditModeTests.cs:263–264` → 263. Distancia mínima entre cuatro platos de 0,55 a 0,68.
* Compilación externa con Roslyn de .NET SDK 10.0.401, referencias y símbolos del proyecto, sin lanzar Unity. `Assembly-CSharp` y `Assembly-CSharp-Editor` devolvieron código 0 antes de aplicar y con las fuentes finales. Se usaron salidas auxiliares en `Temp`, sin analizadores de Unity.
* Cálculo independiente de cajas y separaciones para mesas de ancho 1, 2, 3 y 4 y mostradores de 1,5 y 3 con uno a seis platos. Se corrigió el borde inferior del bajoplato sur de madera y se repitió el cálculo con éxito. Es una comprobación geométrica de las configuraciones de referencia. No se ejecutaron EditMode ni PlayMode ni se verificó el resultado visual en vivo.
