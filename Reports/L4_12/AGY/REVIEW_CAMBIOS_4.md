# Revisión 4 · Fin de día y tienda del teléfono

21 de diciembre de 2026. Revisión estática del árbol de trabajo, los diffs, las pruebas y los datos de Unity. No ejecuté Unity, compilación ni pruebas. Las rutas parten de `Assets/_Projet/`. No identifiqué errores de compilación en los cambios examinados.

## Fin de día · iceman

### 1. Media · La recuperación del mismo día pierde avance parcial

`Scripts/Managers/QuestManager.cs:1004-1023, 1739-1743, 1760, 1779-1788, 1898-1909`. Problema previo que sigue presente.

Con `dailyQuestsDay` igual al día actual, `dailyQuestIDs` vacío y «Comedor animado» a 4 de 6 en `save.quests`, cargar la partida y volver a sortear la misma misión la deja a 0 de 6. La carga omite las diarias sin ID seleccionado. La regeneración elimina también las activas en memoria y llama a `CreateActiveQuest(qSO, null)`, que inicializa el contador a cero (líneas 871-885). Finalmente, `SyncToSave` reemplaza la lista guardada. La misión existe en `Resources/Quests/Daily/daily_07_serve_6.asset:15-21`.

Se conservan las completadas registradas, el bono y la racha. Las pruebas de `Scripts/Core/Editor/FinDeDiaRegressionEditModeTests.cs:91-137` verifican esos campos y la cantidad de misiones, pero ninguna conserva un contador parcial.

### 2. Media · El servicio de resumen puede quedar desconectado del restaurante

`Scripts/Restaurant/ShiftSummaryService.cs:48-80, 175-185` y `Scripts/Core/RestaurantBootstrap.cs:483-493`. Problema previo de suscripción.

Si se desactiva el objeto durante un turno antes de recibir `Closed`, `OnDisable` quita la suscripción y todavía no hay cierre pendiente que finalizar. Al reactivarlo, solo vuelve a escuchar pedidos. El enlace con el restaurante se hace en [Start, que Unity llama una vez](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.Start.html). El siguiente cierre no genera resumen y pueden mezclarse pedidos de turnos distintos.

También ocurre al salir a Vicuña y volver si se recrea el gestor de la escena (`Scripts/NPC/ShopTransitionManager.cs:381, 408`). El servicio persiste y el arranque reutiliza esa instancia sin enlazarla al gestor nuevo. El efecto alcanza a `LatestSummary` y `OnSummaryReady`. El panel diario tiene su propia suscripción.

### 3. Baja · La restauración publica un cierre antes de recuperar las mesas

`Scripts/Managers/RestaurantOperatingManager.cs:57-68, 133-143` y `Scripts/Managers/CustomerManager.cs:133-141, 158-174`. Corrección parcial respecto de lo descrito en `FIX_FIN_DE_DIA.md`.

Con admisión cerrada y un comensal válido guardado, `Start` consulta únicamente los clientes activos. Como la restauración espera al menos un frame, primero publica `Closed`. Una vez recuperada la mesa, la llamada de la línea 174 sí cambia a `Closing` sin abrir admisión. Cuando se retira el último cliente se publica otro `Closed`.

Si la mensajería ya está suscrita, el primer aviso puede generar mensajes de fin de turno antes de atender al último cliente y consumir parte del cupo diario (`Scripts/Narrative/VillageMessageService.cs:189-195, 219-225, 337-356`). La generación es aleatoria. El panel diario exige una fase activa previa, por lo que esta secuencia por sí sola no demuestra que el panel aparezca dos veces.

### 4. Baja · El cierre por evento puede quedar pendiente en el Editor

`Scripts/Restaurant/ShiftSummaryService.cs:144-162, 200-203`. Limitación introducida por el cierre diferido.

Si una prueba EditMode abre el turno y entrega `Closed` al manejador con el componente activo, consultar inmediatamente `LatestSummary` devuelve null. La condición solo comprueba `isActiveAndEnabled`. No garantiza un frame renderizado en EditMode. Unity documenta que [WaitForEndOfFrame](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/WaitForEndOfFrame.html) no se reanuda en el Editor en modo batch y puede quedar suspendido al cambiar de Game a Scene. No hay garantía de publicación automática en ese escenario.

**Pruebas existentes.** No encontré una que exija el resumen de turno inmediato por evento. `Scripts/Core/Editor/ShiftSummaryServiceEditModeTests.cs:34, 47, 63, 71-72, 86` y `FinDeDiaRegressionEditModeTests.cs:189` llaman directamente a `CloseShift`, que sigue siendo síncrono (líneas 114-118). `Scripts/Core/Editor/DaySummaryUIEditModeTests.cs:155-165` exige cierre y panel inmediatos. `Scripts/UI/DaySummaryUI.cs:441-453` responde directamente a la fase sin esperar la corrutina.

**Objeto inactivo.** Si se invoca el manejador estando inactivo, la línea 154 cierra inmediatamente. Si se desactiva después de programar el cierre, las líneas 80 y 165-170 lo finalizan. En ambos casos se evita iniciar una corrutina sobre un objeto inactivo. La desconexión anterior al evento se describe en el hallazgo 2.

## Tienda del teléfono · DeepSeek

### 5. Media · La cuadrícula y la ficha muestran existencias distintas

`Scripts/UI/PhoneUIController.cs:1795-1798, 1812-1822, 1877, 2095-2107`. Corrección parcial.

Con cero `ing_potato` y tres `ing_papa_congelada`, seleccionar la papa muestra «Despensa: 3 un.» arriba y «Tienes: 0» en la cuadrícula. La suma superior es correcta. La tarjeta de la cuadrícula consulta solo el ID base y obtiene la variante después de pintar el contador, para el icono de frío. El vínculo se verifica en `Resources/Ingredients/ing_potato.asset:27` y `Resources/Ingredients/ing_papa_congelada.asset.meta:2`.

### 6. Media · La cebolla fresca desaparece de Verduras

`Scripts/UI/PhoneUIController.cs:2223-2229, 2244-2248, 2257-2259`. Regresión del filtro.

Al nivel 1, buscar «Cebolla Criolla» en Verduras ya no la encuentra. El rechazo de toda la categoría `Comprable` ocurre antes de evaluar `cebolla`. El ingrediente base tiene categoría 1, etapa 0 y precio positivo (`Resources/Ingredients/ing_cebolla.asset:15-18, 34-40`, `Scripts/ScriptableObjects/IngredientSO.cs:7-9`). Figura en `Resources/Recipes/prep_asar_ing_cebolla.asset:28`, por lo que cumple el criterio del catálogo visible. Sigue disponible en Todos y Despensa.

### 7. Baja · El salmón sigue apareciendo en Condimentos

`Scripts/UI/PhoneUIController.cs:2207-2210, 2234-2239, 2270-2272`. Falso positivo previo.

Al filtrar por Condimentos aparece `ing_salmon` porque contiene «sal». Es pescado de categoría cárnica (`Resources/Ingredients/ing_salmon.asset:15-22, 38-40`). Cada pestaña evalúa su propio caso del `switch`. La nueva exclusión de Verduras y Carnes sí evita que productos con categoría explícita `Procesado` entren en esas dos pestañas, pero deja intacta esta coincidencia.

**Paquete Buzón.** Sin fallo detectado. `Scripts/UI/PhoneUIController.cs:1933-1934` formatea la misma tarifa de 1.500 pesos que aplica `Scripts/Phone/PhoneShopModels.cs:60, 84-86` mediante `Scripts/Economy/ChileanCurrency.cs:18`. No verifiqué visualmente el ajuste del texto.
