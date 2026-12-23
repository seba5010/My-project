# Primera sesión en el restaurante · 17 de diciembre de 2026

**PlayMode pendiente.** No ejecuté Unity. El archivo `Reports/L4_12/LANZ/primera_sesion_playmode.txt` se genera al lanzar la prueba. Cada ejecución sustituye el informe anterior.

## Ejecución

Desde Edit Mode, elegir **Tools → Villa del Chef → QA → Primera sesión solo restaurante (PlayMode)**. Para batch, usar el proyecto sin otra instancia de Unity abierta y omitir `-quit` para que termine el escenario asíncrono.

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -projectPath "D:\escritorio\juego creado\My project" -executeMethod VillaDelChef.EditorTools.FirstSessionSoloRestaurantePlayModeRunner.RunFromBatch
```

El runner vuelve a Edit Mode y restaura la escena de inicio anterior. Solo en batch cierra el editor, con código 0 si termina bien o 2 si falla la prueba. Una excepción, error o aserción del log invalida el resultado. Cada etapa tiene 90 segundos de tiempo real.

## Cambios

Rutas relativas a `Assets/_Projet/Scripts/`.

| Archivo y líneas | Cambio |
| --- | --- |
| `Core/Editor/FirstSessionSoloRestaurantePlayModeRunner.cs:25–149` | Entrada por menú y batch, escena de inicio temporal, escucha del log, control de tiempo y registro PASS/FAIL. |
| `Core/Editor/FirstSessionSoloRestaurantePlayModeRunner.cs:152–203` | Comprueba la partida inicial, ciudad y huerto bloqueados. Abre Tienda, compra por TryOrder y verifica el descuento, OnPhoneShopPurchased y el paso guardado. |
| `Core/Editor/FirstSessionSoloRestaurantePlayModeRunner.cs:206–270` | Limita la concurrencia a un cliente. Toma su pedido, solicita al chef preparación, recogida y servicio por mesa. Comprueba el mesón, el consumo, OnCustomerServed y el aumento de saldo. Pulsa Siguiente en los dos pasos informativos. |
| `Core/Editor/FirstSessionSoloRestaurantePlayModeRunner.cs:272–293` | Pulsa Cobrar en la tarjeta de historia del teléfono, comprueba saldo y misión guardada. Intenta salir por la puerta y verifica el texto flotante activo, su contenido y la escena. |
| `Save/SaveManager.cs:131–145,333–337,967–971,1146–1150` | Modo de prueba mediante SessionState desde antes de Awake hasta volver a Edit Mode. Crea los datos predeterminados en memoria, conserva la sincronización y los eventos de guardado y evita leer, escribir o borrar la partida real. |
| `Core/RestaurantBootstrap.cs:2461–2464`, `UI/TutorialUI.cs:40–46` | La preferencia de otro jugador podía impedir crear el banner o desactivarlo en Awake. Ahora se usa la partida como autoridad y la preferencia como respaldo. |
| `Managers/TutorialManager.cs:79,165–193,231–261` | Evita escribir la preferencia de tutorial en QA. El cierre podía premiar de nuevo y guardaba antes del abono. Ahora es idempotente y guarda tras la recompensa. |
| `Managers/TutorialManager.cs:219–224`, `UI/TutorialUI.cs:422,446–450`, `UI/TutorialTargetIndicator.cs:200–204` | Corrige las indicaciones hacia huerto y ciudad bloqueados. Siguiente solo aparece en los pasos explicativos. Se conserva Saltar. |
| `Discovery/RecipeDiscoveryWorldBootstrap.cs:155–156`, `Workers/WorkerController.cs:1297`, `Restaurant/KitchenPropFunctionsInstaller.cs:121` | Sobrecargas de Unity 6 sin FindObjectsSortMode. Se mantiene Include para cachés y transformaciones, y solo trabajadores activos. |

La misión `Assets/_Projet/Resources/Quests/story_01_abrir.asset` exige tres clientes. Se repite el servicio hasta poder cobrar. El runner no inyecta progreso, inventario ni pagos. Usa las comandas del juego y falla si faltan insumos que no consigue comprar. La compra usa el servicio del teléfono y la puerta usa TryExitToVicuna. No se simulan gestos táctiles ni el desplazamiento del jugador a la puerta.

## Verificación

Roslyn compiló ambos ensamblados aislados con cero errores y sin CS0618 en los tres archivos indicados. Respuestas y logs locales en `Temp/FirstSessionCheck/`. Se usaron referencias Bee 1900b0aE, se incluyeron el runner y KitchenRunContinuity, y se omitieron analizadores. La compilación del runtime con las fuentes actuales falló en `UI/MainMenu/AmbientPath.cs:95` por CS0103, identificador bounds inexistente. Para aislar el flujo se usó la copia previa `Reports/L4_12/COCINA/AmbientPath.cs.txt` y se excluyeron MainMenuAmbientDebugTests y QAGeometrico del editor. No se modificaron esos archivos. Esta comprobación no certifica la compilación integral ni el comportamiento en PlayMode.
