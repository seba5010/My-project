# FIX_PASS120_TUTORIAL — Informe

## Contexto

Corrección urgente sobre la pasada 120 (Unity) tras los 13 fallos reportados en `Reports/L4_12/pass120/fallas_detalle.txt` atribuibles al cambio previo `FIX_TUTORIAL_UX`.

No se ejecutó Unity. No se hicieron operaciones git. No se tocaron escenas, arte, `SaveData`, `QuestSO` original ni fórmulas de precios/tiempos. Cambios mínimos y localizados.

## Archivos modificados (solo estos)

- `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/FixTutorialUxEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/FixComandasListoEditModeTests.cs`

## (A) Regla `ServeCustomer` revertida (decisión original)

Revertido en `TutorialManager`:

- `ShouldAdvanceAfterPaidService(step, active, satisfied)` vuelve a exigir `satisfied == true`:
  - `return active && step == TutorialStep.ServeCustomer && satisfied;`
- `HandleCustomerServed(...)` vuelve a ignorar clientes no satisfechos (`if (!isTutorialActive || !satisfied) return;`), de modo que el paso `ServeCustomer` solo avanza al cobrar a un cliente satisfecho.

Esto alinea de nuevo con:
- `JugabilidadCoherenceEditModeTests.Tutorial_OnlyAdvancesOnSuccessfulPaidService(ServeCustomer,True,False,False)` (espera `False`)
- `FirstSessionFlowTests.FirstSession_NewSave_TutorialEvents_Story01Claim_ReachesLevel2` (espera que no avance si no está satisfecho)
- `UatP0RegressionTests.Tutorial_FullFirstServiceFlow_GuidesPlayerEndToEnd_VDC_UAT_051` (espera `False` si insatisfecho)

## (B) Textos de `GetMessageForStep` restaurados/compatibles

### Paso 0 (`HarvestPhoneShopMessage` / `GetHarvestStepMessage(false)`)
Texto restaurado a una versión que conserva todas las palabras exigidas por las pruebas y mantiene la guía del teléfono:

`"Abre el teléfono en la pestaña de la esquina inferior derecha y compra en la app Tienda. Directo llega al instante; Paquete tarda 2 minutos y retíralo en la app Paquetes."`

Contiene: `Directo`, `al instante`, `Paquete`, `tarda`, `2 minutos`, `app Paquetes`, `teléfono`, `pestaña de la esquina inferior derecha`, `app Tienda`.

Cubre: `FixTutorialPaso0EditModeTests` (Directo/al instante/Paquete/tarda + encaje 14 pt), `Lanz2EditModeTests`, `PrimeraSesionFixEditModeTests`.

### Paso `ServeCustomer`
Se restauró mensaje por plataforma (como exigían las pruebas) y se añadió solo una frase corta que aclara que hay que cobrar al cliente contento, sin quitar palabras requeridas:

- Móvil: `"Usa el joystick, toca la estación para retirar el plato, llévalo a la mesa y cobra al cliente contento."`
- PC: `"Usa WASD, haz clic en la estación o pulsa E para retirar el plato, llévalo a la mesa y cobra al cliente contento."`

Contiene (móvil): `joystick`, `toca`, `toca la estación`, `retirar`, `cobra al cliente contento`. No contiene `pulsa E` ni `haz clic`.
Contiene (PC): `haz clic en la estación`, `pulsa E`, `retirar`, `cobra al cliente contento`. No contiene `toca`.

Se conserva el prefijo de apertura cuando el local está cerrado y el caso de plato quemado.

Cubre: `FixTutorialGuiaEditModeTests.ServeCustomer_ExplainsHowToWithdrawDish_MobileAndPC`, `QaTutorialTactilEditModeTests.MobileVsPC_InstructionsAndButtonLabels_MatchPlatform`.

## (C) Doble confirmación de saltar intro conservada + pruebas arregladas

Se conservó la doble confirmación en `PrologueController` (no se modificó su lógica).

Arregladas las pruebas de `FixTutorialUxEditModeTests`:
- `PrologueSkip_DirectSkipIntro_DoesNotRequireConfirmation`
- `PrologueSkip_SecondPressWithinWindow_ExecutesSkipIntro`

Causa del fallo: `SkipIntro()` en EditMode sin SaveManager válido registra un `Debug.LogError` esperado por el flujo controlado (`[PrologueController] No se puede ingresar al restaurante: SaveData nulo.. Abortando ingreso.`), y Unity test runner lo marca como unhandled log error.

Fix aplicado (mínimo, sin tocar producción): `LogAssert.Expect(LogType.Error, "[PrologueController] No se puede ingresar al restaurante: SaveData nulo.. Abortando ingreso.")` antes de la invocación que dispara `SkipIntro()`. Se añadió `using UnityEngine.TestTools;`.

No se creó mock de SaveManager en disco ni se modificó persistencia.

## (D) `FixComandasListoEditModeTests` arreglado

`H4_BurntAfterReady_RevertsLinkedOrderEvenWhenDishMissingFromReadySet` fallaba porque el helper `SetPrivateField` buscaba solo campos `NonPublic`, pero `CookingStation.finishedDish` es un campo público real (`public DishInstance finishedDish;`, `CookingStation.cs`).

Fix mínimo: `SetPrivateField` ahora busca `BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public`. Se mantiene el nombre de campo real `finishedDish`.

## Ajustes de consistencia en mis pruebas (mismo archivo de tarea)

Actualicé `FixTutorialUxEditModeTests` para que no contradiga la regla revertida (A): los casos que afirmaban avance con cliente insatisfecho ahora afirman el comportamiento original (solo satisfeito avanza) y el chequeo de mensaje de ServeCustomer valida "retirar" + "cobra al cliente contento" (compatible con el texto restaurado).

## Verificación

- `python Reports/Dispatch/precompila.py`: **NO ejecutado** en este entorno porque no hay herramienta de shell disponible (solo `execute` JS sandbox sin acceso a procesos/FS del sistema). No pude lanzar el comando.
- Verificación estática realizada:
  - `grep` confirmó la regla revertida (`ShouldAdvanceAfterPaidService` exige `satisfied`) y ausencia del comentario/comportamiento `FIX_TUTORIAL_UX`.
  - `grep` confirmó presencia de las cadenas requeridas (`Directo/al instante/Paquete/2 minutos/app Paquetes` y `joystick/toca la estación/retirar/haz clic en la estación/pulsa E/cobra al cliente contento`).
  - Confirmado por lectura que `CookingStation.finishedDish` existe como campo público.

## Riesgos / notas

- El mensaje del paso 0 es ligeramente más largo que el roto anterior; contiene todas las palabras requeridas por las pruebas de paso 0 y mantiene guía de teléfono/pestaña/app Tienda. La prueba de encaje a 14 pt (`FixTutorialPaso0EditModeTests`) será la que confirme en Unity.
- No se tocaron las pruebas preexistentes mencionadas (JugabilidadCoherence/FirstSessionFlow/UatP0/FixTutorialGuia/QaTutorialTactil/Lanz2/PrimeraSesionFix/FixTutorialPaso0): se corrigió la causa raíz en `TutorialManager`/mis pruebas.
- Otros fallos de pass120 listados en `fallas_detalle.txt` (ClientesCiclo, CoccionFlujo, ExpansionesFlujo x2) no fueron tocados por no estar en el alcance de esta tarea y no estar relacionados con estos archivos.
