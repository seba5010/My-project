# Ayudante · H02, H04 y H09

- **H02.** La selección de `SaveData.selectedHelperCharacterID` se resuelve con `CharacterSO.ResolveByID`. El contrato y el 20 % de CH04 se derivan de un Friend válido, distinto del protagonista y con uniforme de chef disponible. El antiguo booleano del JSON se ignora. La contratación del capítulo usa el mismo flujo que los menús.
- **H04.** Al cambiar de Friend se retira el worker anterior y se crea uno con ID, nombre, apariencia y política propios. El filtro existente de clientes lee la nueva selección, por lo que el anterior vuelve a ser elegible según la regla 4.5. El relevo se aplica antes de guardar.
- **H09.** WorkerManager reconcilia la partida actual al iniciar y cada carga posterior. Repetir la carga conserva al mismo ayudante, actualiza uniforme y política, y evita duplicados. Si la selección está vacía o es inválida se retira al anterior. Se conserva el guardado de bloqueos de H13.

## Verificación

Roslyn con SDK 10.0.401 compiló Assembly-CSharp (0 errores, 48 advertencias) y Assembly-CSharp-Editor (0 errores, 0 advertencias). Dos pruebas EditMode en `FirstHelperEditModeTests.cs` cubren el indicador antiguo, el progreso, la recarga, la política, el relevo, la elegibilidad como cliente y la baja mediante miembros públicos. Se compilaron sin ejecutar Unity. No se modificaron WorkerController.cs, CustomerManager.cs ni arte en esta tarea.
