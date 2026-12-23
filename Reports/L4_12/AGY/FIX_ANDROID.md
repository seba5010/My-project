# Android y PC · Lanzamiento solo restaurante

22 de diciembre de 2026. Perfil objetivo con `00_Boot`, `01_MainMenu` y `02_Restaurant`. Rutas de código relativas a `Assets/_Projet/Scripts/`.

## Inicio y continuación

- **F1**. `Core/SceneAvailability.cs:8-25` centraliza la elección en `GetInitialGameplayScene()`. Consulta `Application.CanStreamedLevelBeLoaded` para `03_Prologue` y devuelve `02_Restaurant` si falta. `UI/MainMenuController.cs:359-374` valida el destino elegido antes de reiniciar el guardado y pide esa misma escena. También cubre la confirmación de nueva partida (`UI/MainMenuController.cs:283`).
- **F2**. `Save/SaveManager.cs:1160-1165` usa la misma decisión si falta la partida, todavía no comenzó o tiene el prólogo incompleto. Continuar sigue pasando por `UI/MainMenuController.cs:274-277`.
- **Arranque sin prólogo**. La búsqueda de `prologueCompleted` en el código de ejecución de Assets solo encontró referencias en SaveData, SaveManager y PrologueController. `Core/RestaurantBootstrap.cs:394-411` instala misiones y tutorial y `Core/RestaurantBootstrap.cs:554` instala el teléfono sin exigir esa bandera. Si falta la selección del personaje, `Core/RestaurantBootstrap.cs:735-746` y `:802-818` usan el uniforme por defecto y el primer personaje elegible. Se conserva el progreso real del prólogo. Si una versión posterior incluye 03, una partida con la bandera en falso volverá a pasar por el prólogo.
- **F3, solo documentación**. `Save/SaveManager.cs:1168-1175` conserva la rama de ciudad para partidas con prólogo completo. Con `currentSceneName = 05_Vicuna` y acceso permitido, Continuar puede solicitar 05 aunque falte y el menú rechazará la carga. Actualmente `Core/CityAccessConfig.cs:40` usa `Bloqueada` y no se encontró `CityAccessConfig.asset` en el proyecto. Con la ciudad bloqueada se vuelve al restaurante. Antes de habilitarla, revisar esta rama y las expectativas de `Core/Editor/SceneSplitR1EditModeTests.cs:268-286`.

## Transiciones

- **F4**. `NPC/RestaurantExitDoorTrigger.cs:125-141` comprueba 05 tras las restricciones de acceso y antes de guardar o retirar clientes. `NPC/ShopTransitionManager.cs:385-393` también protege las llamadas directas antes de preparar el retorno y escribir en PlayerPrefs y SaveData.
- **F5**. `NPC/ShopTransitionManager.cs:311-320` devuelve false si falta 04, antes de cambiar la tienda o preparar el retorno. Muestra «Proximamente» mediante `UI/FloatingTextManager.cs:147`, instalado por `Core/RestaurantBootstrap.cs:339-341`.
- **F6**. `NPC/ShopTransitionManager.cs:47,99-101,283-309` recupera la escena persistida al reiniciar, sin ocultarla con un valor inicial de ciudad. Descarta el retorno de otra escena ausente y limpia sus coordenadas. Así `Core/RestaurantBootstrap.cs:763-782` sigue el flujo normal de aparición interior. Se mantiene la conducta previa para destinos disponibles, incluso cuando difieren de la escena activa, por compatibilidad con `Core/Editor/SceneCycleAuditD20EditModeTests.cs:336-347`.

## Verificación

- `Core/Editor/AndroidSoloRestauranteEditModeTests.cs:36-61,65-86,88-135` contiene siete casos. Cubren la elección inicial y Continuar con y sin 03, la salida sin 05, la tienda sin 04 y tres retornos persistidos. La simulación de disponibilidad usa reflexión y solo existe en el editor. Las pruebas restauran las preferencias de retorno y emplean DestroyImmediate para el objeto inactivo de prueba.
- Se conservaron las firmas existentes. Se comprobó estáticamente el orden de las validaciones frente al reinicio de partida, el guardado, la retirada de clientes y la preparación de transiciones.
- Roslyn del SDK .NET 10.0.401, con referencias y símbolos de `Reports/L4_12/AGY/RoslynHorno` y listas actualizadas en `Temp/RoslynAndroidSolo/`. `Assembly-CSharp` (385 fuentes) y `Assembly-CSharp-Editor` (324 fuentes) terminaron con código 0 y **0 errores**. Se comprobó la inclusión de los 701 C# de `Assets/_Projet` y la clase nueva en la DLL del editor. Las respuestas originales suprimen advertencias.
- No se ejecutó Unity, EditMode ni una build de dispositivo. Queda por verificar en Unity el recorrido de Jugar y Continuar con tres escenas, la aparición interior, el aviso visible y la ruta con prólogo en el perfil completo. No se modificaron escenas, arte ni EditorBuildSettings.

## Pass77 · F6 y retorno pendiente en EditMode

- `pass77/editmode.xml` registró 1.608 pruebas aprobadas, 5 omitidas y 1 fallida de 1.614. `tests.log` confirma ejecución en batch y salida 2. En `SceneCycleAuditD20EditModeTests.cs:345`, la primera restauración devolvió `false` tras preparar un retorno a `05_Vicuna`. El registro no muestra el valor de `Application.CanStreamedLevelBeLoaded`. F6 podía descartar el retorno si la escena activa era otra y esa consulta daba negativo.
- Se conserva D20_05. El perfil actual incluye `03_Prologue`, `04_ShopInterior` y `05_Vicuna` habilitadas y se verificó que sus archivos existen. En EditMode, `Core/SceneAvailability.cs` consulta las escenas habilitadas de `EditorBuildSettings` y comprueba el archivo. La simulación de perfiles sigue teniendo prioridad. Play Mode y el juego compilado mantienen la consulta de Unity. F6 sigue limpiando los retornos a escenas ausentes.
- `Core/Editor/AndroidSoloRestauranteEditModeTests.cs` añade dos casos con 04 y 05 disponibles. Verifican las coordenadas persistidas, la limpieza del indicador y el rechazo del segundo consumo desde el restaurante. Se mantienen los casos de ambas escenas ausentes y el retorno interior.
- Roslyn 10.0.401 compiló `Assembly-CSharp` (385 fuentes) y `Assembly-CSharp-Editor` (324 fuentes) con código 0 y **0 errores**. Se usaron las opciones y referencias de `RoslynHorno`, las listas de fuentes de Bee y salidas separadas en `Temp/RoslynD20Pass77`. Se incluyeron los 701 archivos C# de `Assets/_Projet`. No se ejecutó Unity. Queda pendiente confirmar D20_05 y los casos nuevos en EditMode.
