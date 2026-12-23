# Fin de día · Hallazgos medios

- **2. No se reproduce.** En CustomerController, el único evento con false ocurre al agotar la paciencia antes de recibir el plato. OrderBoardService lo registra como Cancelled y ShiftSummaryService lo cuenta como abandono. Se conserva el contador. DaySummaryUIEditModeTests comprueba que dos entregas y un abandono muestran «Clientes atendidos: 2».
- **6. Confirmado parcialmente.** Ya había reconciliación en Start, pero podía leer el día inicial del reloj antes de su carga y faltaba atender cargas posteriores. QuestManager ahora usa gameDay del guardado (currentDay si gameDay no es válido) en Start y OnLoadGame. FinDeDiaRegressionEditModeTests cubre el cambio sin OnNewDay y la recarga del mismo día sin repetir el sorteo ni reiniciar el bono.
- **Validación.** Roslyn compiló Assembly-CSharp y Assembly-CSharp-Editor con 0 errores en ambos. Pruebas EditMode compiladas, sin ejecutar Unity.
