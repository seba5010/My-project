# FIX_COSECHA — 23 de diciembre de 2026

Corregido el hallazgo de REV_GLOBAL_HOY.md en `Assets/_Projet/Scripts/Farming/CropPlot.cs`. Este cambio actualiza el orden descrito en el punto 3 de QA_HUERTO.md. Se conservan los ajustes de siembra, cobro, fertilizante y desbloqueo.

`Harvest` comprueba que quepa el lote completo antes de llamar a `AddItem`, que puede saturar el contador. Durante la entrega bloquea la reentrada desde `OnInventoryUpdated`. El bloqueo se libera en `finally`.

Si falla la entrega, conserva el cultivo listo, la fecha de siembra y el fertilizante. Muestra un aviso en español o registra una advertencia si falta la interfaz. Solo tras aceptar la entrega se vacía la parcela, se emiten los eventos de cosecha y progreso y se muestra el éxito. El guardado sigue la ruta existente de `OnCropHarvested` en FarmingManager y SaveManager.

## Verificación

En `Assets/_Projet/Scripts/Core/Editor/QaHuertoEditModeTests.cs` se agregaron cuatro casos para inventario ausente, ingrediente ausente, ID rechazado y espacio insuficiente. Cada caso comprueba la conservación de la parcela sin eventos de éxito y un reintento con llamada desde el evento de inventario y doble toque.

`python Reports/Dispatch/precompila.py` terminó con código 0.

| Compilación | Errores |
| --- | --- |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

`git diff --check` pasó en ambos archivos C#. Por instrucción del usuario no se ejecutó Unity. Quedan sin ejecutar los casos EditMode y la comprobación de guardado y recarga en partida.
