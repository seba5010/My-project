# Arte de minijuegos 291: casino (partes B, C y Súper Pichanga)

- Dibujos nuevos: `Reports/Dispatch/arte/minijuegos_v2/casino/salida/`
- Generadores: `Reports/Dispatch/arte/minijuegos_v2/casino/` (`motor.py`, `muebles.py`, `maquinas.py`, `fondo.py`, `pichanga.py`, `paneles.py`, `ventanas.py`, `lamina.py`)
- Hoja de revisión: `Reports/QA_Capturas/minijuegos_v2/ANTES_Y_DESPUES_CASINO.png`

No se escribió nada en `Assets` ni sobre los generadores originales. No se probó en Unity: la hoja se armó con el `.json` del juego y las ventanas de la parte C son montajes.

## B. Sala del casino

Cada archivo reemplaza al del mismo nombre en `Assets/_Projet/Resources/Interiores/`. Mismo lienzo; el `.json` no cambia.

| Archivo | Qué cambió |
|---|---|
| `casino_peso_perdido_caja` | Mesón curvo acolchado con fichas en relieve, copete tallado, columnas torneadas, rejas de rizos, pantalla y fichas |
| `casino_peso_perdido_barra` | Frente curvo de terciopelo acanalado con abanicos dorados, cubierta de mármol, apoyapiés, jugos, papas y limones |
| `casino_peso_perdido_repisa` | Tres arcos con vidrio iluminado, botellas de cuatro siluetas y copete |
| `casino_peso_perdido_taburete1`, `taburete2` | Asiento con respaldo bajo, brazos, aro para los pies y base torneada |
| `casino_peso_perdido_mesita` | Mantel con pliegues y fleco, patas de garra, papas y vasos |
| `casino_peso_perdido_silla_este`, `silla_oeste` | Sillón con respaldo enrollado, brazo, cojín y patas |
| `casino_peso_perdido_poste` | Poste torneado con cordón de terciopelo |
| `casino_peso_perdido_maquina1` a `maquina6` | Corona en concha con la comida grande, marco tallado, botonera, vientre de vidrio y bandeja |
| `casino_peso_perdido_gran` | Columnas de luz, copete, marco con hojas, consola curva y zócalo acolchado |
| `casino_peso_perdido_pichanga` | Cabezal con copete, marco de cordón, barandas de madera y patas torneadas |
| `casino_peso_perdido_fondo` | Muro, zócalo, columnas, lámparas, letrero mayor, tapete SUERTE, bordes y entrada |

La alfombra es la instalada: comparada píxel por píxel en las filas 132 a 499, sin los 8 px de cada costado, es idéntica. Más abajo solo se tocaron la zona del tapete, la entrada y los bordes. `mata` y `palma` no se tocaron.

## D. Súper Pichanga

Reemplazan a los del mismo nombre en `Assets/_Projet/Resources/UI/Casino/`: `pinball_tablero`, `pinball_mesa`, `pinball_fondo`, `pinball_boton_0` a `_7`, `pinball_rojo`, `pinball_azul` y sus versiones `_hundido`.

Se tallaron marcos, rieles, aros, visores, madera, carril y botonera. Hoyos, clavos, rebotes, rieles y casillas de la ruleta siguen en las posiciones de `pinball_mesa.json`, que no cambia. Bolita, paleta, resorte, luz, fichas y vidrio quedan como estaban.

## C. Marcos y paneles

Son archivos nuevos: hay que importarlos y apuntar el código a ellos. Importar con PPU 33.333 (1 px = 3 unidades), filtro Point, sin compresión y malla Full Rect.

Los trozos entre bordes son iguales a lo largo, así que se estiran sin manchas. Los cuadrados beige que se ven hoy en los paneles crema son la textura del centro de `ui_parchment_9slice` estirada.

| Archivo | Medida | Borde (izq, abajo, der, arriba) | Uso |
|---|---|---|---|
| `panel_casino_9slice` | 136x136 | 54, 54, 54, 54 | `PanelInfo` de Junta y Gana y paneles crema del casino |
| `panel_pool_9slice` | 136x136 | 54, 54, 54, 54 | Paneles crema de `PoolUI` y `TiendaTacosUI` |
| `marco_tablero_9slice` | 136x136 | 54, 54, 54, 54 | Marco `Mesa` de Junta y Gana |
| `barra_superior_9slice` | 136x28 | 46, 14, 46, 13 | `BarraSuperior`, 84 de alto; no estirar a lo alto |
| `caja_madera_9slice` | 64x64 | 22, 22, 22, 22 | `CajaRival`, `FilaTaco_*` |
| `caja_papel_9slice` | 48x48 | 14, 14, 14, 14 | `CajaApuestaBot`, `ListaWifiFondo` |
| `surco_9slice` | 48x14 | 14, 6, 14, 6 | `MarcoBarra`, `PlacaEstado`; alto 42 |
| `casilla_junta` | 31x31 | sin borde (Simple) | Opcional: casilla blanca que se tiñe con los colores actuales |
| `remate_tablero` | 150x38 | sin borde (Simple) | Copete del tablero, 450x114 |
| `remate_panel_casino`, `remate_panel_pool` | 112x30 | sin borde (Simple) | Copete de los paneles, 336x90 |

Ajustes de código que supone el montaje de Junta y Gana:

1. El marco del tablero va en una imagen aparte de 828x828 detrás de las casillas, centrada en (-280, -34). En los 734 actuales las casillas tapan casi todo el tallado.
2. `PanelInfo` pasa a 640x800, centrado en (460, -46). Con 620x730 el botón PRACTICAR GRATIS pisa el marco. Los textos y botones conservan su lugar en pantalla: suben 12 unidades respecto del nuevo centro.
3. `AdelgazarMarco` achica el borde si pasa de un cuarto del lado menor. Con 54 px (162 unidades) actúa en paneles de menos de 648 de alto o ancho, incluido `PanelInfo`, y también en la barra, las filas y los surcos. Hay que saltarlo en estas piezas y quitar los `pixelsPerUnitMultiplier` 5 y 3 de la barra y los surcos.
4. Un panel de menos de 324 unidades por lado no alcanza para las esquinas de `panel_*`: usar `caja_papel_9slice`.

## Lo más débil

- El cordón del poste es chico y cuesta leerlo a tamaño real.
- El 8 de la bola en `remate_panel_pool` apenas se distingue.
- Los íconos de los rodillos y del tablero de la sala siguen siendo los de 9 px de antes.
- La tienda de tacos se montó sobre otra imagen de fondo y sin el texto "Disponible"; `caja_papel_9slice` no está en ningún montaje.
