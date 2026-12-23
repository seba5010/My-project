# Villa del Chef · Restauración de mobiliario y cocina R15

**A. Platos al continuar.** En `DeliveryCounter.cs`, los platos del chef pasan a la cola guardada del mostrador detrás de los que ya había, con sus datos originales. `BuildManager.cs` restaura esa cola en el mostrador definitivo antes de habilitar el guardado. La llamada posterior de `Start` no duplica platos.

**B. Catálogo incompleto.** El constructor avisa con el ID y la casilla de cada mueble desconocido, reconstruye los demás y habilita comensales y guardado. La siguiente captura conserva las piezas válidas y omite las desconocidas. Si ningún ID se resuelve, conserva el mobiliario de escena. Un plano vacío explícito sigue vaciando el recinto.

**C. Revisión de módulos.** El mostrador reconstruido en (20,1) hereda los tres puntos de bandeja de su catálogo. La base queda en orden 7, la bandeja en 8, la loza en 9 y la comida sobre la loza en 10. En (14,5) se vuelven a enlazar tabla y cuchillo a la mesa de amasado con orden relativo +1. Siguen ocultos para evitar duplicar el arte integrado.

El mesón sur (17,1) no tiene adornos de escena dependientes. El escurridor de (19,1) conserva su base independiente y orden +1. El carrito, la planta de despacho y el especiero (8,1) tampoco dependen de muebles reemplazados. Sin cambios de escena, posiciones R15 ni arte.

**Verificación.** Roslyn compiló `Assembly-CSharp` (383 fuentes) y `Assembly-CSharp-Editor` (303 fuentes) con 0 errores. Una advertencia UAC1015 en `SaveData_CharacterAffinity.cs:19`, ajena al cambio. `git diff --check` pasó en los tres archivos C#.

En `BuildSystemEditModeTests.cs`, `FurnitureRecoveryEditModeTests` cubre cuatro casos mediante API pública. Incluye reemplazo con cero o un plato previo, capas de despacho, plano parcial y catálogo totalmente desconocido. No se ejecutó Unity. Quedan pendientes la ejecución EditMode y la comprobación visual en PlayMode.
