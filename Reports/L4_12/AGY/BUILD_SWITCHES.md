# BUILD_SWITCHES — Villa del Chef

Sin argumentos ni variables de firma se conserva el comportamiento anterior. Android genera APK con target SDK Auto, min SDK 26, Gradle y ARMv7 + ARM64. Windows genera `VillaDelChef.exe` x64. Ambos incluyen todas las escenas habilitadas en el orden de Build Settings.

## Decisiones de lanzamiento

Los parámetros se añaden a la invocación existente de Unity. Para cambiar el valor habitual desde código, basta con editar la constante correspondiente en `Assets/_Projet/Editor/BuildSwitches.cs`.

| Decisión | Valor inicial | Opción por ejecución | Cambio permanente |
|---|---|---|---|
| Escenas de Android y Windows | `Completo` | `-scope SoloRestaurante` o `-scope Completo` | `DefaultScope = LaunchScope.SoloRestaurante` |
| Formato Android | APK | `-aab` | `DefaultAab = true` |
| Target SDK Android | Auto | `-targetSdk 35` | `DefaultTargetSdk = 35` |

El nivel 35 es solo un ejemplo. Debe elegirse un entero de al menos 26 compatible con el entorno de compilación. Para volver a Auto se deja la constante en 0 y se omite el argumento. Para APK se deja la constante en `false` y se omite `-aab`. El nombre de salida es `Builds/Android/VillaDelChef_1.0.0.apk` o `.aab`, con sufijo `_Dev` antes de la extensión en desarrollo.

### Ejemplos de argumentos para release

Android con las tres opciones combinadas

```text
-executeMethod VillaDelChef.EditorTools.BuildAndroid.BuildFromBatch -scope SoloRestaurante -aab -targetSdk 35
```

Windows con cuatro escenas

```text
-executeMethod VillaDelChef.EditorTools.BuildWindows.BuildReleaseFromBatch -scope SoloRestaurante
```

Para desarrollo se usan `BuildAndroid.BuildDevelopmentFromBatch` y `BuildWindows.BuildFromBatch` en el mismo espacio de nombres.

## Selección y validación de escenas

- **Completo** conserva las siete escenas de la auditoría en su orden habilitado actual, incluidas Plaza, tienda y Vicuña. Se exigen las seis históricas. Vicuña sigue siendo opcional. Las escenas adicionales habilitadas también se incluyen.
- **SoloRestaurante** exige y empaqueta únicamente `00_Boot` → `01_MainMenu` → `03_Prologue` → `02_Restaurant`. Las cuatro deben estar habilitadas. Se excluyen `02_Restaurant_Plaza`, `04_ShopInterior` y `05_Vicuna` aunque estén habilitadas.

La selección se pasa a `BuildPlayerOptions.scenes` sin reordenar Build Settings. El alcance solo controla el empaquetado. Antes de distribuir la versión reducida queda por comprobar en el juego que ningún acceso intente cargar escenas excluidas.

## Firma Android

Configurar en el entorno del proceso de compilación las siguientes variables. Inyectar las contraseñas desde el gestor de secretos del entorno, sin incluirlas en argumentos, archivos del proyecto ni registros.

| Variable | Contenido |
|---|---|
| `VDC_KEYSTORE_PATH` | Ruta al archivo de keystore existente, preferiblemente absoluta |
| `VDC_KEY_ALIAS` | Alias de la clave |
| `VDC_KEYSTORE_PASSWORD` | Contraseña del almacén |
| `VDC_KEY_PASSWORD` | Contraseña de la clave |

Sin ruta ni alias se usa la configuración existente de Unity. Si se indica alguno de los dos, se requieren los cuatro valores y un archivo existente. Si falta algún dato, el build se detiene con un error genérico. El script aplica la firma durante `BuildPlayer` y restaura los valores anteriores en `finally`. No registra ni guarda las contraseñas.

## Verificación sin Unity

Roslyn recompiló `Assembly-CSharp` y `Assembly-CSharp-Editor` con las referencias de Bee y salidas aisladas en `Temp/BuildSwitches/`. Hubo 0 errores y 34 advertencias, ninguna en los archivos cambiados.

Los cuatro métodos de `BuildSwitchesEditModeTests` pasaron al invocarlos directamente con .NET y NUnit. Se probó la lista de la auditoría como entrada fija, el orden personalizado sin Vicuña, las cuatro escenas con y sin extras, los valores Android y los errores de argumentos. No se ejecutaron Unity, el Test Runner de Unity ni builds de plataforma. La firma real y la disponibilidad del SDK quedan pendientes de validación en el entorno de build.
