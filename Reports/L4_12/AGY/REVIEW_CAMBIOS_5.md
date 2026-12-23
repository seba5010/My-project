# Revisión 5 · Cierre de jornada y restauración de comensales

21 de diciembre de 2026. Revisión estática del árbol de trabajo y los cambios descritos en `FIX_FIN_DE_DIA_2.md`, `FIX_REVIEW4_CIERRE.md` y `CHECK_CLOSING_LATEUPDATE.md`. Las rutas parten de `Assets/_Projet/Scripts/`. No ejecuté Unity, compilación ni pruebas.

Encontré dos problemas de jugabilidad y dos en la preparación de las pruebas de cierre. No identifiqué errores de compilación ni nombres de reflexión inexistentes en los archivos revisados.

## Jugabilidad

### 1. Media · Una restauración tardía registra dos cierres del mismo servicio

`Managers/RestaurantOperatingManager.cs:78-83, 142-168, 176-189` y `Managers/CustomerManager.cs:133-141, 158-174`.

Al cargar con admisión cerrada y una mesa válida pendiente, el gestor inicia el plazo de 10 segundos en tiempo real. Si el primer frame se demora más de ese plazo después de iniciar el reloj, o si el mobiliario sigue pendiente al vencerlo, `LateUpdate` ve cero clientes y publica `Closed`. La corrutina de restauración sigue vigente. Cuando recupera al cliente, la reevaluación vuelve a publicar `Closing`. Al retirarse ese cliente se publica un segundo `Closed`.

Cada transición desde `Closing` a `Closed` agrega una entrada al historial y muestra el panel. El primer resumen queda registrado antes de atender al cliente y puede desplazar otra jornada del historial de siete entradas (`Managers/DayStatsTracker.cs:264-280`, `UI/DaySummaryUI.cs:441-457`). El primer guardado conserva los comensales pendientes gracias a `Managers/CustomerManager.cs:120-124`. El problema es el doble cierre.

La prueba de vencimiento termina al comprobar el primer `Closed` (`Core/Editor/FinDeDiaRegressionEditModeTests.cs:295-325`). Para reproducir el fallo hay que continuar con un cliente activo, reevaluar, retirarlo y contar los cierres. El plazo debería distinguir una restauración que todavía puede completarse de una que ya se abandonó.

### 2. Baja · Un intento fallido de guardado bloquea el reintento del mismo frame

`Managers/RestaurantOperatingManager.cs:157-160, 209-215` y `Save/SaveManager.cs:1009-1012, 1066-1067, 1141-1150`.

Si el jugador cierra cuando el último cliente está saliendo y falla la escritura al entrar en `Closing`, `SaveGame()` devuelve `false`. Aun así, `PersistState()` marca el frame como guardado. Si el cliente sale antes de terminar ese frame, el paso a `Closed` omite el guardado final. El gestor ya está cerrado y no vuelve a intentarlo en el siguiente `LateUpdate`. Si no hay otro guardado exitoso, la partida conserva la versión anterior.

La deduplicación debería registrar solo guardados exitosos. Contar `OnSaveGame` tampoco acredita éxito porque se notifica antes de escribir el archivo.

## Pruebas EditMode

### 3. Media · Las dos pruebas de cierre crean el cliente fuera del gestor consultado

`Core/Editor/FinDeDiaFix2EditModeTests.cs:105, 149-160, 173-183, 199-220`, `Managers/CustomerManager.cs:15, 59-64` y `Managers/RestaurantOperatingManager.cs:117, 135`.

La preparación llama a `TearDown()`, que deja `CustomerManager.Instance` en nulo. Después añade un componente y llena su lista local. En EditMode, este MonoBehaviour ordinario no ejecuta automáticamente el `Awake()` que asigna la instancia. La prueba tampoco invoca ese método ni asigna la propiedad. Por ello `HasActiveCustomers` da falso y el cierre pasa directamente a `Closed`. Fallan las expectativas de `Closing` de las líneas 159 y 182 antes de comprobar la deduplicación.

La utilidad de reflexión del propio test puede asignar la instancia al crear el gestor. Conviene verificar que la instancia consultada tiene un cliente activo antes de cerrar.

### 4. Media · El doble de SaveManager no alimenta el campo que lee SaveGame

`Core/Editor/FinDeDiaFix2EditModeTests.cs:20-35, 55-63, 160-169, 183-189` y `Save/SaveManager.cs:77-80, 1009-1012, 1066-1067`.

Incluso corrigiendo la instancia anterior, las pruebas esperan una notificación al iniciar el cierre y reciben cero. El setter sobrescrito de `CurrentSave` solo escribe en `mockData`. El método heredado `SaveGame()` no es virtual y consulta directamente el campo privado `currentSaveData`, que sigue nulo en este montaje. Retorna antes de emitir `OnSaveGame`. La ruta temporal no cambia ese retorno.

El doble debería utilizar el almacenamiento de la clase base. El mismo patrón aparece en `Core/Editor/FinDeDiaRegressionEditModeTests.cs:18-34, 51-54`. Allí las pruebas de fase pueden pasar aunque se omita la persistencia. Si se habilita el guardado real en esa suite, también hay que aislar su ruta.

## Compilación y reflexión

Revisé las firmas públicas, tipos, eventos y accesos por reflexión de `FinDeDiaFix2EditModeTests.cs`, `FinDeDiaRegressionEditModeTests.cs` y el cambio en `DayStatsTrackerEditModeTests.cs`. Los nombres y las modalidades de acceso coinciden.

| Miembro buscado | Declaración |
| --- | --- |
| `SaveManager._instance` | `Save/SaveManager.cs:13`, campo estático privado |
| `CustomerManager.Instance` | `Managers/CustomerManager.cs:15`, propiedad estática con setter privado accesible con `GetSetMethod(true)` |
| `RestaurantOperatingManager.lastPersistFrame`, `awaitingWaitingDinersRestoreSince` y `Start()` | `Managers/RestaurantOperatingManager.cs:22, 24, 63`, miembros privados de instancia |
| `GameEvents.OnCustomerServed` y `OnQuestProgressMade` | `Core/GameEvents.cs:121, 141`, eventos estáticos con campo de respaldo |
| `MiracleManager.OnMiracleActivated` y `EconomyManager.OnCoinsEarned` | `Managers/MiracleManager.cs:55` y `Economy/EconomyManager.cs:88`, eventos estáticos con campo de respaldo |

No encontré duplicación de los cuatro manejadores al repetir `DayStatsTracker.Initialize()` (`Managers/DayStatsTracker.cs:63-80`). En el flujo normal, la espera evita el cierre prematuro hasta la señal de restauración. Con clientes restaurados sigue en `Closing` y sin clientes completa el cierre.
