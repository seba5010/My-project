# Revisión QC-05 y Mensajes · 20-12-2026

- El cierre al salir ya conservaba el ID hasta el evento. StoryEpisodeService ahora descarta clientes destruidos, estados nulos y asociaciones obsoletas. La desuscripción usa ExistingInstance para evitar crear un SaveManager durante la destrucción.
- OnLoadGame ahora usa la partida recibida. Los episodios activos sin una comanda de espera coincidente pasan a Failed, sin diálogos ni recompensas. CustomerManager también descarta las comandas que no pudo restaurar, por ejemplo por falta de silla. Las reanudadas siguen activas.
- Mensajes ya ocultaba la lista vacía y permitía el ajuste de líneas. No encontré un recorte que justificara modificar la interfaz en la revisión estática.
- Añadí dos pruebas EditMode para carga con comanda válida y huérfana, salida duplicada y estado vacío sin servicio a 280 × 420. La prueba de interfaz comprueba la altura de ambos textos.
- Roslyn con los .csproj del proyecto dio **0 errores en Assembly-CSharp y 0 en Assembly-CSharp-Editor**, con advertencias. Registros en Temp/QC05Rev/. Sin ejecutar Unity ni las pruebas. Quedan sin verificar visualmente el diseño y en ejecución la restauración de mesas.
