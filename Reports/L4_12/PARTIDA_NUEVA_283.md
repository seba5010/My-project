# PARTIDA_NUEVA_283: casino y pool ya no heredan datos

Rutas dentro de `Assets/_Projet/Scripts`.

| Archivo | Líneas | Cambio |
|---|---|---|
| `Casino/CasinoLimites.cs` | 207-220 | `ReiniciarParaPartidaNueva()`: día actual, topes del día en cero y pozo inicial. Conserva los récords y guarda. |
| `Pool/PoolRegistro.cs` | 110-124 | `ReiniciarParaPartidaNueva()`: limpia entrada, equipo, tacos y apuestas. Conserva rivales y guarda. |
| `Save/PartidaNuevaLimpieza.cs` | nuevo | `LimpiarDatosDeMinijuegos()`: no hace nada fuera de Play y cada limpieza tiene su try/catch. |
| `Core/Editor/PartidaNuevaMinijuegosEditModeTests.cs` | nuevo | Dos pruebas con rutas temporales, incluida la relectura desde disco. |

`PoolCuenta`, `PoolApuestaBot` y las ventanas no guardan copias de estos datos: los leen del registro cada vez.

Pendiente: agregar la llamada en `SaveManager`, después de asignar la partida nueva.

No se compiló ni se probó.
