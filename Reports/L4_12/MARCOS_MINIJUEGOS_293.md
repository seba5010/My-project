# Marcos y paneles de minijuegos 293

## Dibujos

Copiados de `Reports/Dispatch/arte/minijuegos_v2/casino/salida` a `Assets/_Projet/Resources/UI/Casino`, cada uno con su `.meta` (GUID nuevo, PPU 33.333, Point, sin compresión, Full Rect). Ninguno existía antes. Son **11** archivos, no 12: la lista del encargo y la tabla del informe 291 nombran 11.

| Pieza | Borde (izq, abajo, der, arriba) |
|---|---|
| panel_casino_9slice, panel_pool_9slice, marco_tablero_9slice | 54, 54, 54, 54 |
| barra_superior_9slice | 46, 14, 46, 13 |
| caja_madera_9slice | 22, 22, 22, 22 |
| caja_papel_9slice | 14, 14, 14, 14 |
| surco_9slice | 14, 6, 14, 6 |
| casilla_junta, remate_tablero, remate_panel_casino, remate_panel_pool | sin borde |

## Código (rutas bajo `Assets/_Projet/Scripts`)

| Archivo | Líneas | Cambio |
|---|---|---|
| `UI/Casino/CasinoUICommon.cs` | 135-193 | `CrearMarco` (pieza nueva sin adelgazar; si no carga, la vieja), `Usa`, `PonerRemate` (3 unidades por píxel, sin raycast) |
| `UI/Casino/JuntaYGanaUI.cs` | 93-96 | Barra nueva; el multiplicador 5 queda solo para la pieza vieja |
| | 103-115 | `MarcoTablero` de 828x828 en (-280, -34) con copete; `Mesa` deja de dibujarse |
| | 123-125 | `casilla_junta` teñida con los colores de siempre |
| | 160-195 | `PanelInfo` 640x800 en (460, -46) con copete; textos y botones suben 12; surco de 42 de alto |
| `UI/Pool/PoolUI.cs` | 351-353 | `PlacaEstado` con surco, alto 42 |
| | 416-424 | `CrearPanelCrema`: `panel_pool_9slice` y su copete |
| | 428, 482, 564, 608, 624, 639, 687 | Los 7 paneles crema |
| | 435, 452, 599 | `CajaRival` (madera), `CajaApuestaBot` y `ListaWifiFondo` (papel) |
| `UI/Pool/TiendaTacosUI.cs` | 65, 82, 112 | Panel, filas de tacos y confirmación |
| `UI/Casino/CasinoUICommon.cs` | junto a `CrearMarco` | `CrearPanelCremaCasino`: `panel_casino_9slice` y su copete |
| `UI/Casino/TragamonedasUI.cs` | `BarraSuperior`, `VisorRodillos`, `CajaPremios` | Barra nueva; visor con `caja_papel_9slice`; premios con el panel del casino, 820 de alto (antes 760) |
| `UI/Casino/SuperPichangaUI.cs` | `CajaPremios` | Premios con el panel del casino, 740 de alto (antes 700) |
| `Core/Editor/MarcosMinijuegosEditModeTests.cs` | nuevo | 16 casos: carga, bordes, PPU, Point, ningún panel de las 5 ventanas más chico que sus bordes, y `BtnEmpujar` en su lugar |

## Diferencias con el informe 291 y el montaje

- `CajaApuestaBot` pasa de 76 a 84 de alto, porque sus bordes suman 84. No se mueve ningún texto ni botón.
- La tienda de tacos conserva su panel de 1140x820 en (0, 0) y filas de 1020x136. El montaje lo dibujó de 1130x806 y 20 unidades más abajo; moverlo habría corrido textos y botones.
- El copete del panel de inicio del pool va 10 unidades más arriba que los demás (28 en vez de 18), para no pisar el título.
- El copete del pool va en todos los paneles crema, incluidos los de confirmación y resultado.
- Tragamonedas y Súper Pichanga se agregaron después, por indicación del coordinador.
- El visor de rodillos usa `caja_papel_9slice`: con `panel_casino_9slice` quedaba un marco dentro del marco de la máquina y los rodillos encima del tallado (comparado en un montaje, no en el juego).
- Las dos tablas de premios crecieron en alto para que VOLVER no quede sobre el tallado. Los textos y botones no se movieron.
- Súper Pichanga no tiene barra superior. Su único panel crema es la tabla de premios; la mesa, `BtnEmpujar` y los demás botones no se tocaron.
- `CajaBono` y `CajaGP` del tragamonedas son de madera, no crema, y siguen igual.

## Compilación

```
Assembly-CSharp: 0 errores (137 archivos nuevos)
Jugador-PC: 0 errores (137 archivos nuevos)
Jugador-Android: 0 errores (137 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (259 archivos nuevos)
```

## Sin probar

- No se abrió Unity: no corrieron las pruebas nuevas ni las del casino, pool y pichanga, y no hay captura de las ventanas en el juego.
- La importación de los `.meta` escritos a mano no está verificada.
- 16:9, 20:9 y zona segura se revisaron solo con las medidas del código (canvas en modo Expand, alto mínimo 1080; lo más alto, un copete, llega a unas 473 de 540).
