# Uniformes de chef y selector del prólogo

22 de diciembre de 2026

## Fichas

Las siete referencias de `FIX_FICHAS_CHEF.md` usaban el sufijo histórico `_0`. La tabla de nombres aún conserva esos identificadores. En las hojas actuales, el primer sub-sprite de `spriteSheet.sprites` tiene sufijo `_00` y su `internalID` coincide con la clave inicial de `Idle_Down.anim`.

Se cambiaron solo los siete `fileID` de vista previa en `Assets/_Projet/Resources/Characters/`. Cada referencia conserva el GUID de la hoja del personaje y su tipo.

| Uniforme | Fichas .asset | fileID anterior | fileID activo |
|---|---|---|---|
| Negro, rnchef | camilo, seba, sebas, tori | 5217634670185682067 | 2823290622376834213 |
| Blanco, rbchef | camilo, seba, sebas | 1883819793918107746 | 1738759832176682133 |

Tori conserva la vista blanca independiente. Los cuatro siguen habilitados como jugador y deshabilitados como ayudante.

## Resolución en juego

- `Scripts/ScriptableObjects/CharacterSO.cs` prioriza la vista asignada. Si falta, obtiene el sprite de `Idle_Down` en el instante cero del controlador propio, verifica el prefijo de la hoja reconstruida de ese color y guarda el resultado en memoria por controlador. El clip mantiene la referencia a la hoja fuera de Resources. Para ropa normal usa el primer sprite de movimiento normal.
- `HasCompleteOutfit` exige animador propio y vista propia, asignada o recuperada. Un sprite por sí solo no reemplaza un controlador. Las consultas con `allowCrossOutfitFallback: false` devuelven null si falta el recurso propio. No generan avisos al sondear opciones.
- Si se permite el cruce y falta el recurso, se conserva el orden de respaldo del juego. Para chef se busca primero el otro uniforme y luego ropa normal. Para normal se busca negro y luego blanco. `Debug.LogWarning` informa una vez por instancia de ficha y traje pedido, compartido entre vista y animador, e indica si no queda respaldo.
- `Scripts/Characters/CharacterAppearanceController.cs` limpia el sprite anterior al aplicar un uniforme. Si la evaluación inicial no produce un sprite válido o produce uno gigante, usa el reposo del traje del controlador aplicado. Se mantiene la elección original del jugador.

## Selector y pruebas

`PrologueController` ya comprueba cada traje con `HasCompleteOutfit` y pide vistas estrictas. No requirió edición. `StreetClothesPlayerSelectionTests.cs` elimina la lista obsoleta `StreetClothesOnlyIds`, verifica la confirmación estándar de las cuatro fichas y conserva el caso de ropa de calle con una copia temporal sin uniformes.

`Scripts/Core/Editor/FichasChefEditModeTests.cs` añade 12 casos para referencias directas, recuperación de ambos colores en jugador y ayudante, animador ausente, aviso único, respaldo normal, apariencia en el mundo y aislamiento del cliente.

## Verificación

- Comprobación estática de 29 fichas seleccionables y 58 combinaciones. Para cada combinación se verificaron el GUID del controlador, su enlace a Idle_Down y la coincidencia de la primera clave con el GUID e internalID activos de la hoja. Las siete vistas corregidas coinciden con esa clave.
- Roslyn mediante dotnet SDK 10.0.401 y csc.dll. Se tomaron referencias, símbolos y analizadores de los archivos Bee de `900b0aE.dag`. Sus listas de fuentes estaban desactualizadas, por lo que se enumeraron las fuentes actuales de `Assets/_Projet` y `Assets/VillaDelChef` separando las carpetas Editor. El Editor enlazó la nueva DLL de referencia. Respuestas y registros en `Temp/FichasChefRoslyn/`.

| Ensamblado | Fuentes | Errores | Advertencias |
|---|---:|---:|---:|
| Assembly-CSharp | 386 | 0 | 8 |
| Assembly-CSharp-Editor | 331 | 0 | 0 |

Las advertencias pertenecen a RestaurantBootstrap, CustomerController, DayStatsTracker y SaveData_CharacterAffinity. Ambas clases de pruebas están en la DLL del Editor. No se ejecutó Unity ni se corrieron pruebas EditMode o validaciones visuales.

Observación fuera del cambio solicitado. La prueba manual `SocialCastIntegrationTest.cs` todavía espera que Andrés Arica carezca de uniforme blanco en dos bloques. Su ficha tiene controlador y el clip blanco referencia la hoja reconstruida. Esa expectativa puede fallar. No se modificaron esa prueba ni la ficha de Andrés.

## Correccion 2

Confirmado el hallazgo de `REV_CHARACTERSO.md`. `CharacterAppearanceController.ApplyCharacter` guardaba el traje solicitado aunque el animador y el reposo usaran otro. Ahora asigna `currentOutfit = appliedOutfit` después de resolver el animador. Se conserva la selección original.

`WorkerManager.ReconcileHelper` ya comprueba si el uniforme está completo. Si se usa un respaldo al aplicar la apariencia, la siguiente llamada a `WorkerManager.ApplyHelper` con el traje solicitado detecta la diferencia y puede recuperarlo cuando vuelva a estar disponible. `WorkerSupplyMonitor.Display` consulta la vista estricta del traje aplicado al mostrar el aviso. Ambos consumidores se mantienen sin cambios.

Se añadieron dos casos EditMode en `FichasChefEditModeTests.cs`. Sobre una copia de Alex sin animador negro, comprueban el respaldo blanco o de calle, el controlador activo, el retrato estricto y la recuperación del negro al restaurar el recurso y repetir la comparación del gestor.

Roslyn (SDK 10.0.401) compiló las fuentes actuales. El Editor usó la DLL de referencia recién compilada. Registros en `Temp/FichasChefRoslynCorreccion2/`.

| Ensamblado | Fuentes | Errores | Advertencias |
|---|---:|---:|---:|
| Assembly-CSharp | 386 | 0 | 8 |
| Assembly-CSharp-Editor | 332 | 0 | 0 |

Las ocho advertencias corresponden a archivos ajenos al cambio. Las pruebas quedaron compiladas, sin ejecución de Unity ni de EditMode.
