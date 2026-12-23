# QA_CAPTURAS — Nuevas capturas del interior de 02_Restaurant

**Fecha:** 2026-12-17 · **Agente:** subq-savant (SubQ Savant 1.4 Free)
**Archivo único modificado:** `Assets/_Projet/Scripts/Core/Editor/QASceneCaptureTool.cs`

## Qué se agregó

Las capturas existentes (`03_cocina`, `04_comedor_cocina` y las de ciudad/tienda) no se tocaron ni se renumeraron (`QASceneCaptureTool.cs:27-28`). Las nuevas se toman en `02_Restaurant` antes de abrir `05_Vicuna`:

| Captura | Línea | Encuadre (centro, orthoSize) | Para qué |
|---|---|---|---|
| `12_entrada_comedor_norte.png` | `QASceneCaptureTool.cs:33` | `(0, 3)`, `4.5` | `Entrance_DoubleDoors` (posición local `(0, 4.75)`) y la fila superior del comedor completa, que la 04 cortaba. |
| `13_salas_expansion_bloqueadas.png` | `QASceneCaptureTool.cs:36` | `(0, 0.5)`, `8` | Las 4 salas bloqueadas con sus carteles: Huerto `(-8.5, -0.5)`, Terraza `(-5.5, 5)`, Taller `(8.5, 1.25)` y Mercado `(8.5, -4.2)` (posiciones leídas de `02_Restaurant.unity`). |
| `14_rincones_cocina.png` | `QASceneCaptureTool.cs:39` | `(0, -7.8)`, `4.8` | Cocina 16x6 completa con encuadre más cercano que la 04 y centro más al norte que la 03: cubre esquinas y lo que queda detrás de los objetos altos. |
| `15_comedor_fragmentos.png` | `QASceneCaptureTool.cs:43-51` | `(0, -0.5)`, `5.5` | Comedor completo con los fragmentos `pastel_abue_02` `(-7.0, 2.75)` y `pastel_abue_03` `(7.0, -2.0)`. |

Todas usan el mismo `Shot()` de 1920x1080, cámara ortográfica y estilo de las capturas existentes (`QASceneCaptureTool.cs:135-168`).

## Fragmentos en la captura 15 (sin cambiar la lógica del juego)

`RecipeDiscoveryWorldBootstrap` instala los fragmentos de partida desde su `RuntimeInitializeOnLoadMethod` (`RecipeDiscoveryWorldBootstrap.cs:55-61`), que no corre en modo edición. El helper `InstallDiscoverySpotsForCapture()` (`QASceneCaptureTool.cs:106-125`) hace solo lo siguiente, para la captura:

1. Pide el reparto con `GetSpotSpecs("02_Restaurant", cityAccessible: false)` (ciudad bloqueada, igual que la partida por defecto con `CityAccessConfig` en modo `Bloqueada`).
2. Descarta los `fragmentID` ya presentes con `CollectExistingFragmentIDs()` (la caja `pastel_abue_01` ya viene serializada).
3. Instala los que faltan con `InstallMissingSpots(...)` en un contenedor temporal `QA_Temp_RecipeDiscovery`.
4. El contenedor se destruye en el `finally` después de la toma (`QASceneCaptureTool.cs:48-51`). La escena nunca se guarda y no se modifica ningún script de juego.

## Batch

`CaptureOwnerShots` es el único método batch de capturas. No existe una lista aparte de nombres, así que cualquier `Reports/Dispatch/unity_passNN.ps1` que invoque `VillaDelChef.EditorTools.QASceneCaptureTool.CaptureOwnerShots` genera las 12–15 sin cambios.

## Verificación

- Sin ejecución de Unity ni capturas en esta sesión: `NOT_RUN` (las toma Claude, según la tarjeta).
- Revisión estática de firmas: `GetSpotSpecs`, `CollectExistingFragmentIDs` e `InstallMissingSpots` son públicos y ya se usan en `Lanz2EditModeTests.cs`.
- Sin cambios en escenas `.unity`, arte, `.meta`, `SaveData.cs`; sin commit, push ni borrados.
