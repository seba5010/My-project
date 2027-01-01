# Revisión móvil 285 (solo lectura de código)

No se cambió código ni se probó nada en teléfono o Unity. Rutas relativas a `Assets/_Projet/Scripts`. No se reportan cosas a medias de los archivos que se están editando ahora.

Dato común: el botón Atrás de Android llega como Escape. `EscapeRouter.Register` por sí solo no cierra nada, porque `EscapeRouter.HandleBackPress` (UI/EscapeRouter.cs:95) no se llama desde ningún script del juego. Cada ventana tiene que consultar Atrás en su `Update`.

## Fallas confirmadas (de más a menos grave)

### 1. Atrás no cierra los menús de taxi y colectivo de la calle
- `Urban/ParaderosCiudad.cs:263` (taxi) y `Urban/TraficoCiudad.cs:1065` (colectivo).
- Caso: el jugador toca el taxi o colectivo, se abre la lista de destinos y aprieta Atrás.
- Qué pasa: ninguno de los dos consulta Escape y no están en `UIInputFocusGuard.IsModalBlockingWorld`, así que se abre la pausa encima. Al reanudar, el menú sigue ahí.
- Debería: cerrar el menú (en el colectivo, además liberar el vehículo detenido).
- Arreglo mínimo: en cada `Update`, si el menú está abierto y `EscapeRouter.TryConsume(EscapePriority.Panel)`, ejecutar el mismo cierre que ya se registra. Agregar también los dos menús a `IsModalBlockingWorld`; sin eso la pausa puede consumir Atrás antes, según el orden de los scripts.

### 2. Intercambio de recetas: Atrás no cierra y la X es muy chica
- `UI/Multiplayer/RecipeTradingUI.cs:103` (X de 36×36, referencia 1920×1080), `:332` (rótulo de 13).
- Caso: Teléfono > Multijugador > Intercambio de Recetas, y luego Atrás.
- Qué pasa: se abre la pausa y la ventana queda abierta. La X de 36 queda bajo el mínimo de 44.
- Arreglo mínimo: X de 64×64, rótulo a 15, y el mismo arreglo de Atrás del punto 1 llamando a `Hide()`.

### 3. Panel cooperativo: botón y textos bajo el mínimo
- `UI/Multiplayer/CoopSessionHUD.cs:119` (botón «Desconectar Coop» de 200×30), `:105-127` (textos de 15, 13, 12 y 13; referencia 1920×1080). `ScaleFontSize` no sube los 12 y 13 con la escala normal.
- Caso: abrir «PANEL COOPERATIVO» desde el teléfono.
- Qué pasa: cuesta leer y tocar. Además cuelga de `ModalOverlay_Canvas` sin zona segura, a 14 del borde izquierdo (`:94`), donde en horizontal puede caer la cámara.
- Arreglo mínimo: botón de 56 de alto (subir la tarjeta a unos 164), textos de 15 o más y `SafeAreaFitter` en el objeto raíz del panel.

### 4. Súper Pichanga: empujar la mesa solo existe con teclado
- `UI/Casino/SuperPichangaUI.cs:684` y `:709` (flecha arriba, `_fisica.Empujar`).
- Caso: jugar en el teléfono y querer remecer la mesa para salvar la bolita.
- Qué pasa: hay botones de equipos, paletas y TIRAR, pero ninguno llama a `Empujar`. Con mando tampoco.
- Arreglo mínimo: un botón «EMPUJAR» junto a las paletas (`:326-345`) que llame a `_fisica.Empujar(0f)`.

### 5. Pantalla de apuesta del VS: Atrás abre la pausa (menor)
- `UI/Multiplayer/ApuestaUI.cs:50-231`: no consulta Escape.
- Qué pasa: la pausa se abre encima de la apuesta. Con el dedo sí se puede salir (botón SALIR), y el VS sigue bloqueado al público.
- Arreglo mínimo: en `Update`, consumir Atrás igual que SALIR (o con confirmación) y contar `ApuestaUI.Activa` como modal.

### 6. Controles de la pausa algo bajos (menor)
- `UI/PauseMenuUI.cs:830` (deslizadores de volumen de 32), `:555` (fila de opacidad de 42); referencia 1920×1080.
- `UI/MobileTouchControlsUI.cs:572-580` (GUARDAR, POR DEFECTO y ✕ de 38 de alto al mover el pad).
- Arreglo mínimo: subir a 44 o más (48 recomendado).

### 7. Pool: arma textos en cada cuadro (muy menor)
- `UI/Pool/PoolUI.cs:1860-1877`, llamado desde la actualización de la mesa.
- Qué pasa: durante la partida genera cadenas nuevas cada cuadro (estado, pozo, reloj) aunque no cambien.
- Arreglo mínimo: refrescar solo cuando cambie el suceso, el monto o el segundo.

## Dudosas (no confirmadas)
- Pelea del VS: el pad y los botones de `UI/Multiplayer/ControlesPelea.cs:127-135` se anclan a las esquinas sin zona segura. Por los números, el borde izquierdo del pad queda a unas 75 unidades y una cámara grande podría taparle la orilla. Conviene mirarlo en un equipo con muesca.
- Mapa del teléfono: al pellizcar y cruzar el umbral de agrupación se reconstruye toda la vista (`UI/PhoneUIController.Mapa.cs:1051-1057`); podría cortar un arrastre en curso.

## Revisado sin fallas claras
Teléfono (fuerza letra mínima y área táctil de 44 en lo mirado, y Atrás navega), cocina (zona segura y Atrás), pausa, casino (canvas con zona segura, X de 68, Atrás), pool (confirma antes de salir con apuesta), tienda de tacos. La revisión fue por búsquedas y lectura de las partes relacionadas, no línea por línea de las 32.000.

## ARREGLOS

1, 2 y 5. **Atrás**: nuevo `UIInputFocusGuard.TomarAtras()` con la misma regla del casino (no en pausa, sin consumir, Atrás apretado; consume y cierra). Lo usan el menú de taxi, el de colectivo (igual que la X: suelta el vehículo), el intercambio de recetas y la apuesta (igual que SALIR, misma regla de plata). Las cuatro ventanas entran en `IsModalBlockingWorld`, para que la pausa no se abra antes. Con eso, mientras están abiertas el jugador ya no camina por debajo. Si el teléfono está encima de taxi, colectivo o intercambio, Atrás es del teléfono; la apuesta se atiende antes que la sala y el teléfono que quedan debajo. `EscapeRouter` no se cambió y `PauseMenuUI` solo cambió en tamaños.
3. **Panel cooperativo**: botón de 48 (52 en móvil), textos de 16-17 en móvil, tarjeta más alta y `SafeAreaFitter`.
2. **Intercambio**: X de 64 en móvil (48 en PC), Confirmar y Cancelar de 56/48, filas de receta de 52/48, textos de 16 o más en móvil y `SafeAreaFitter`.
4. **Súper Pichanga**: botón EMPUJAR a la derecha de la mesa (120×90), visible solo en modo táctil. Con mando: cruceta arriba.
6. **Pausa**: deslizadores de 48 en móvil (32 en PC), filas de opacidad y modo de 48, textos de 16; barra para mover el pad con botones de 48, más ancha (de paso, ✕ ya no se monta sobre POR DEFECTO).
7. **Pool**: estado, pozo y reloj se arman solo cuando cambian.

Dudosas: el pad de la pelea no se tocó. El mapa tampoco: no se pudo confirmar que la reconstrucción corte el pellizco (la vista nueva vuelve a leer los dos dedos).

Pruebas: `Core/Editor/MovilAtrasYToquesEditModeTests.cs` (6 casos). Compilan, pero no se ejecutaron. La apuesta, el botón de la Pichanga y el pool no tienen prueba. Nada se probó en Unity ni en teléfono.
