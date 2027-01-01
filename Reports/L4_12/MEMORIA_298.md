# Encargo 298: memoria en Android

precompila.py: 0 errores las 4 veces. No se abrió Unity: ni las pruebas nuevas ni nada en el juego o en el celular está comprobado.
Todos los ahorros son CALCULADOS (ancho x alto x 4, o los datos de MEMORIA_296), no medidos. No se suman sin más.

| Punto | Estado | Ahorro esperado (calculado) |
|---|---|---|
| 1 Atlas de personajes y muebles sin contenido | hecho | hasta 270 MB y 56 MB, menos lo que se use suelto |
| 2 Cargar solo los personajes que salen | hecho, con límites (abajo) | unos 11 MB por personaje que no se carga; al abrir el menú unos 400 MB |
| 3 Vaciar cachés y descargar al cambiar de escena y cerrar el VS | hecho | libera láminas de pelea (9,4 MB c/u) y hojas de la escena anterior |
| 4 isReadable 0 | hecho | copia en RAM, con todo cargado: Pelea 408, Generated 119, Interiores 116, Art/Characters 52, Exterior 15 MB |
| 5 Música del VS en Streaming | hecho (20 audios, solo loadType) | hasta unos 96 MB |
| 6 Utensilios de a uno | hecho | hasta unos 130 MB |

## Qué cambió
- `Atlas_Characters` y `Atlas_Furniture`: `packables: []`. `SpriteAtlasSetupEditor` ya no los rellena.
- `CharacterCatalog`: `TomarAlAzar` (carga solo lo que prueba) y `VaciarCache`.
- `AmbientCharacterSpawner`, `VicunaPedestrianSpawner`, `ShopInteriorController`, `HelperIntroDialogUI`, `StaffMenuUI`: eligen ids del índice. Los candidatos y probabilidades no cambian.
- Tarjetas de ayudante: fichas con retrato y nombre (`RetratosPersonajesSO`, `Resources/Data/RetratosPersonajes.asset`, escrito a mano); la hoja se carga del elegido.
- `Core/LiberadorMemoria` (nuevo) y `VaciarCache` en las clases con caché; `Junta3UI.Cerrar` lo pide.
- `KitchenEquipment.Find` carga por nombre; el equipo inicial es una lista. `PhoneUIController` lo usa.
- 1267 metas de textura (solo isReadable) y 20 de audio (solo loadType); un script comparó línea por línea.
- Prueba nueva: `Core/Editor/MemoriaEditModeTests.cs`.

## Límites y cosas por mirar
- El menú y la ciudad van sumando personajes a medida que salen otros; con mucho rato pueden llegar a cargarse todos. Se sueltan al cambiar de escena.
- El carrusel del prólogo no se tocó: sigue cargando el elegido y sus dos vecinos.
- El panel de ayudantes aún carga unos 220 MB de retratos de cuerpo entero.
- Sin el atlas de muebles, el retoque de la tabla en `KitchenFurniturePresentation` ahora también se aplica en el ejecutable (antes `packed` lo saltaba). Mirarlo.
- Sin atlas puede haber más draw calls.
- Personaje o uniforme nuevo: actualizar el asset de retratos (la prueba avisa). Utensilio nuevo: agregarlo a `EquipoInicial`.
- Unity creará los .meta de los archivos nuevos y de `Resources/Data`.
