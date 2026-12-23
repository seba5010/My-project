# Correcciones de la revisión 3

**H1.** `InitDirectory` deja la ruta vacía si falla la creación de la carpeta. Solo la asigna cuando `Directory.CreateDirectory` termina correctamente.

**H2.** La poda excluye explícitamente la copia actual y conserva hasta dos anteriores por archivo. Mantiene el orden por nombre porque la fecha de escritura puede heredarse del guardado original.

La prueba pública `CorruptCopies_ClockMovedBack_KeepsCurrentRejection` simula tres copias fechadas en 2099 y comprueba que quedan tres, incluida la del rechazo actual. Usa la API pública.

Roslyn compiló `Assembly-CSharp` con 0 errores y 45 advertencias, y `Assembly-CSharp-Editor` con 0 errores y 0 advertencias. La prueba se compiló sin ejecutarse. No se abrió Unity.
