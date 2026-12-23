# Economía de la primera hora · 21 de diciembre de 2026

Se aplicaron los ajustes 1, 3 y 5 de la auditoría según la decisión del dueño. Se mantienen el capital inicial de $250.000, los precios de expansión de $220.000 a $550.000 y las fórmulas de ingresos. No se implementó el rescate en especie ni se cambió el límite de clientes. Se conservaron arte, escenas y el asset de la misión.

Revisión del 22 de diciembre de 2026. Se cotejó el informe con los seis archivos actuales. La prohibición de usar Git impidió ejecutar `git diff` y atribuir cada línea al turno anterior. Las referencias indican dónde se implementa cada ajuste. Solo se actualizó este informe.

Las rutas de código de las tablas parten de `Assets/_Projet/Scripts/`.

## 1. Confirmación por riesgo de caja

| Archivo y línea | Cambio |
|---|---|
| `Economy/OperatingCashConfirmation.cs:13-46` | Antes de cobrar, comprueba que sea una compra con costo positivo, pagable y con saldo proyectado inferior a $10.000. Una segunda pulsación en otro fotograma confirma la misma compra con el mismo costo y saldo. |
| `Economy/OperatingCashConfirmation.cs:48-82` | Compara el costo Directo de una ración completa usando precios efectivos y redondeo por línea. Evalúa recetas válidas, visibles, desbloqueadas, con estación disponible e ingredientes comprables. No cuenta como estación un plato listo en el mostrador. Usa el inventario real. En empate basta con poder cocinar una de las más baratas. Si no hay una receta evaluable, omite el aviso. |
| `Managers/ExpansionManager.cs:177-189` | Tras validar los requisitos, la primera pulsación de riesgo retorna antes del débito, la expansión, la XP y los eventos. |
| `UI/ExpansionUI.cs:29-39,123-148,165-170,248-257` | Enlaza el botón al abrir, incluso cuando el bootstrap lo crea después de Awake. Selecciona el botón para Submit, evita confirmar con el gesto de apertura y muestra saldo y riesgo en la descripción. El botón cambia a «Confirmar compra». Cerrar descarta la confirmación. |
| `Building/BuildManager.cs:428-437,755,821-844,1209` | El HUD muestra el saldo y pide repetir la colocación en la misma casilla dentro de 8 segundos. Usa texto flotante si falta el HUD. Cambiar de selección, rotar o cancelar descarta el aviso. |
| `Building/BuildManager.cs:899-900,1847-1849` | El control precede al cobro tanto en el suelo como sobre mesón. Mover y colocar unidades ya pagadas conservan su flujo. |
| `Characters/PlayerController.cs:258-270` | El botón A usa la misma colocación de la vista previa que ratón y táctil. Evita procesar simultáneamente la interacción con el mundo. El envío de expansión usa el botón uGUI y el mapeo existente de Submit. |

## 3. Comparación del carrito

| Archivo y línea | Cambio |
|---|---|
| `Phone/PhoneShopService.cs:359-367` | Reutiliza el total seleccionado y consulta la otra modalidad con PhoneCartService.TryGetTotals. Conserva descuentos, redondeo y envío único. Solo devuelve la comparación si Paquete es más caro y ambos totales están disponibles. |
| `UI/PhoneUIController.cs:2365-2366,2382-2386,2395-2396` | Destaca ambos totales y la espera en la tarjeta de pago, ampliándola de 96 a 140 px cuando corresponde. Usa las constantes de recargo y duración. Ambas modalidades siguen disponibles. |

## 5. Meta diaria

| Archivo y línea | Cambio |
|---|---|
| `Economy/ChileEconomyPrices.cs:336-350,407-408` | Conserva el reajuste de EarnCoins. Para daily_02_earn_5000, genera descripción y pista desde requiredAmount con formato chileno en memoria. Una meta inferior a 15.000 pasa a 25.000 y muestra «Reúne 25.000 monedas en ventas del restaurante». Desde 15.000 se conserva la meta configurada. |

## Verificación

- `Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:18-62` prepara los gestores sin depender de Awake ni Start. Usa reflexión y EditModeStaticScope para aislar y restaurar los campos estáticos, incluidas las propiedades automáticas.
- `Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:64-106` comprueba el umbral, el primer intento sin débito ni desbloqueo, la protección contra una entrada duplicada, la segunda pulsación y el empate entre recetas.
- `Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:108-131` cubre ambas selecciones, el ejemplo de $551 frente a $1.940, la igualdad y el paquete más barato.
- `Core/Editor/EconomiaPrimeraHoraEditModeTests.cs:133-145` comprueba la diaria reajustada y una cantidad ya superior al mínimo.
- Roslyn compiló **Assembly-CSharp y Assembly-CSharp-Editor con 0 errores**, código de salida 0 en ambos casos. Se usaron las referencias de `RoslynHorno` y se actualizó la lista de fuentes. Los dos archivos de respuesta y las DLL quedaron en `Reports/L4_12/AGY/RoslynEconomia/`. La compilación final incluyó todos los .cs de Assets/_Projet, también GuardadoServicio2EditModeTests tras los cambios paralelos de guardado.
- El [XML de EditMode del pase 76](../pass76/editmode.xml) registra **1.599 casos, 1.594 aprobados, 5 omitidos y 0 fallas**. Los cinco casos de economía figuran como aprobados. Se leyó el resultado existente sin ejecutar Unity.

| Caso | Resultado comprobado |
|---|---|
| Caja (líneas 64–106) | Con $10.000 restantes permite seguir. Con $229.999 y una expansión de $220.000 avisa que quedarán $9.999 y conserva el saldo. Rechaza la repetición en el mismo fotograma y consume la confirmación en otro. Si dos recetas cuestan lo mismo, basta tener ingredientes para una. |
| Carrito con Directo seleccionado (108–131) | Para líneas de $101 y $339 muestra Directo $551 frente a Paquete $1.940 con un solo envío. |
| Carrito con Paquete seleccionado (108–131) | Muestra los mismos importes en el mismo orden. En ambas modalidades omite la comparación en empate ($3.000 + $3.000) y cuando Paquete cuesta menos ($3.000 + $4.000). |
| Diaria de 5.000 (133–145) | Ajusta la meta a 25.000 y verifica que descripción y pista coincidan e incluyan «25.000». |
| Diaria de 32.000 (133–145) | Conserva la meta y verifica «32.000» en ambos textos. |

## Limitaciones y comprobaciones pendientes

- La prueba de caja llama a UnlockExpansion en el primer intento. Para el segundo simula otro fotograma y llama directamente a CanProceed. Queda por verificar el cobro único de extremo a extremo y que cerrar y reabrir descarte el aviso.
- Los cinco casos no ejercitan BuildManager ni la presentación uGUI. Probar con ratón, pantalla táctil y mando una compra de suelo y otra sobre mesón con despensa vacía y saldos finales de $9.999 y $10.000. Verificar cambio de casilla, rotación, cancelación y vencimiento de los 8 segundos.
- Comprobar la legibilidad de la tarjeta de pago en pantalla pequeña y la misión en el teléfono. La prueba del carrito comprueba totales y texto sin ejecutar el pago. La diaria usa una misión creada en memoria.
