# Villa del Chef · Cocina y HUD móvil

22 de diciembre de 2026. Las referencias parten de `Assets/_Projet/Scripts/`. Revisión estática y compilación con Roslyn. La ejecución en Unity queda a cargo de Claude.

## Cocina

| Hallazgo | Verificación y corrección | Archivo y línea |
|---|---|---|
| 1 | El recetario abría sin selección. Ahora asigna foco a la tarjeta, enlaza botones dentro del libro y permite subir a Comenzar. uGUI procesa Submit. Se complementa la cruceta en StandaloneInputModule. Se bloquean los atajos e interacciones del mundo y el tutorial mientras el libro tiene la entrada. Cada paso manual disponible puede recibir foco. | `UI/UIInputFocusGuard.cs:34-72`, `UI/CookStationUI.cs:427-458`, `UI/KitchenStationView.cs:160-173`, `Characters/PlayerController.cs:245,456`, `Input/TouchInputManager.cs:645`, `UI/TutorialUI.cs:117` |
| 2 | ESC llegaba tanto al panel como a CancelTask. La guarda comprueba el panel visible y el fotograma de cierre, en cualquier orden de Update. También impide que esa pulsación abra pausa. | `UI/UIInputFocusGuard.cs:11-31`, `UI/CookStationUI.cs:399-402`, `Cooking/KitchenActor.cs:721`, `UI/PauseMenuUI.cs:167` |
| 3 | El fondo del libro recibe el clic interior. RestaurantDim conserva el cierre exterior. | `UI/CookStationUI.cs:132-142` |
| 4 | Experimentar solo cerraba con X. Comparte cierre por X, ESC, B y fondo exterior. El libro captura el interior y se centra en el canvas. Si se abrió desde el recetario, vuelve a la estación cuando su estado lo permite. | `Discovery/RecipeExperimentUI.cs:75,102-148,165-180`, `UI/CookStationUI.cs:725-730` |
| 5 | Con cinco ingredientes el borde inferior del último nombre quedaba en 789 sobre 770. Ahora queda en 932 sobre 940, con cajas de 260 × 28, filas de 188 y máscara conservada. | `UI/CookStationUI.cs:642-643,665-683` |
| 6 | La vista habilitaba el paso antes de acabar la espera. Estación, aparato, botón, flecha, anillo y texto consultan la misma disponibilidad. Se mantienen los 0,4 s. | `Cooking/ProductionContracts.cs:73`, `Cooking/CookingStation.cs:289-294`, `Cooking/ApplianceWorkstation.cs:296-297`, `UI/KitchenStationView.cs:152-184` |
| 8 | La estación y el actor avisaban por separado. La solicitud devuelve la causa y la estación muestra un aviso único, con segundos restantes si el plato puede deteriorarse. Se mantiene la firma pública RequestCollect y la reserva antes del retiro. | `Cooking/KitchenActor.cs:177-198`, `Cooking/CookingStation.cs:361-366` |
| 9 | DepositRoutine terminaba en silencio si fallaba el trayecto o el depósito. Ahora comparte el aviso de reintento con la entrega inicial. Se mantiene la liberación de reserva en finally. | `Cooking/KitchenActor.cs:223,482,548-561` |
| 10 | El microondas excluía la porción en espera. El libro añade una tarjeta informativa con cuenta atrás UTC y bloquea el inicio. Al vencer vuelve a consultar las operaciones y selecciona Recalentar por storageID si está disponible. Operations() sigue excluyendo la espera, como exige la prueba existente. | `UI/CookStationUI.cs:305-335,356-372,407-423,703-722,822,884`, `Managers/PreservationManager.cs:474-506`, `Core/Editor/DespachoPersistenciaEditModeTests.cs:465-468` |
| 11 | El descarte solo estaba en una pestaña antigua. Refrigerador y congelador muestran el total conjunto de porciones caducadas incluso sin recetas. La primera pulsación pide confirmación y la segunda revalida la cantidad, llama al descarte existente e informa el total retirado. | `UI/PreservationUI.cs:74-83,207-228`, `UI/CookStationUI.cs:309-319,374-394,650-657,803-810`, `Managers/PreservationManager.cs:545-555` |

## HUD móvil

| Hallazgo | Verificación y corrección | Archivo y línea |
|---|---|---|
| 3 | La reserva era 116 unidades a escala del HUD. Se reservan 104 de ancho más 16 de margen a escala del canvas de pausa y se recalcula si cambia esa escala. La fila compacta distribuye el espacio restante. | `UI/PauseMenuUI.cs:22-27,202-204`, `UI/RestaurantHUDPresentation.cs:104-107,142-148,169-170` |
| 4 | PAUSA quedaba anclada al borde físico. PauseSafeArea aplica SafeAreaFitter a los accesos de esquina, incluido el regreso en Vicuña para conservar su separación. Se mantiene el orden 5000 y la cobertura completa del fondo modal. | `UI/PauseMenuUI.cs:181-185,199-216` |
| 6 | Saltar pasa de 12 a 15 puntos base. Se conserva el cálculo de altura por preferredHeight de ambas etiquetas y el mínimo táctil. | `UI/TutorialUI.cs:523,575-583` |

## Decisiones excluidas

- **Cocina 7.** El límite acumulado de 90 s sigue vigente en `Cooking/KitchenActor.cs:153-157,433-437`. No se reinicia al avanzar.
- **Cocina 12.** El mensaje «Ultracongelador (Detenido al 100%)» sigue pendiente de decisión editorial. El plato congelado vence a los siete días según `Managers/PreservationManager.cs:19,597,606`. Se conservan texto y plazo.
- **HUD 1.** Se mantiene Construir, Almacén e Inventario, con Misiones fuera del dock. La diferencia con R11/R12/R28 queda para decisión de diseño en `UI/RestaurantHUDPresentation.cs:74-81,172-183` y `UI/HUDController.cs:232-246`.
- **HUD 2.** La descripción del generador en la auditoría está desactualizada. `Core/Editor/RestaurantSceneSetupEditor.cs:1248-1255` crea StorageBtn y deja QuestBtn inactivo. El bloque actual no crea MarketBtn.
- **HUD 5.** La posición inicial fija existe en `UI/HUDController.cs:748-758`. El código ya asigna storageButton en la línea 763. Start crea el botón en la línea 88 antes de Configure en la 212, que lo incorpora al dock en `UI/RestaurantHUDPresentation.cs:76`. Queda sin cambios.

## Comprobaciones

- `Core/Editor/UiCocinaHudFixEditModeTests.cs:34-159` contiene ocho casos EditMode. Cubren las dos implementaciones del paso, navegación, cierre, altura, cuenta atrás, descarte con confirmación y reserva de pausa. La limpieza usa DestroyImmediate en edición, también en `UI/KitchenReferenceLayout.cs:65-74`.
- Roslyn de .NET SDK 10.0.401 con referencias y símbolos de `Reports/L4_12/AGY/RoslynHorno`. Las copias de los archivos de respuesta y las DLL están en `Temp/RoslynUiCocina`. Se actualizaron las listas de fuentes conservando los originales. Se verificaron 699 archivos C# únicos de `Assets/_Projet` y la presencia de la clase de pruebas en la DLL del editor.
- `Assembly-CSharp` y `Assembly-CSharp-Editor` terminaron con código 0 y cero errores. No se ejecutó Unity ni se corrieron las pruebas. Quedan por comprobar en el motor la navegación con mando, el cierre sin cancelación, el flujo de frío y el HUD en ambas orientaciones con recorte de pantalla.
