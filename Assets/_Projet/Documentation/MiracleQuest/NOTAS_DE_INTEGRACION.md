## Precauciones

- `QuestSO`, `QuestManager`, `PhoneUIController`, `SaveManager`, `IInteractable`, `GameEvents` se revisaron en el repositorio público para adaptar nombres y estructuras; scripts empaquetados NO sustituyen esos archivos originales.
- Es fundamental añadir el requisito de nivel a `CanAcceptArcQuest` antes de publicar. El gate de visibilidad NO reemplaza esa validación de misión.
- Si el juego usa ensamblados asmdef diferentes para SaveData, el nuevo `partial class SaveData` debe compilar en el MISMO assembly que la clase original. De lo contrario mover los campos directamente a la definición original y eliminar el archivo parcial.
- Mantener `questID` y los IDs de fragmentos estables. Nunca usar `PlayerPrefs` para omitir el guardado de partida.
- El `QuestManager` actual carga misiones de arco únicamente cuando están aceptadas o con progreso guardado: es vital poner `isPartOfArc = true`.
- El gate puede construirse en cada escena independiente; registrar solamente los pickups reales de esa escena. Los IDs recogidos se comparten mediante SaveData. No clonar escondites entre escenas.
- Los 'escondites cerrados' son sprites EXCLUSIVOS de la misión. Objetos ordinarios del mapa, como plantas y edificios, siguen visibles.
- Colocar `visualRoot` con `SetActive(false)` desde el prefab para no tener 1-frame flash incluso si Unity inicializa scripts en otro orden.
- El `QuestManager` puede necesitar exponer un evento de misión aceptada para actualización instantánea; el gate realiza polling ligero de 0.25s como respaldo.
- El ejemplo de pickup usa un `QuestType.CollectIngredients` virtual con target exclusivo. Cuando se añada `QuestType.CollectMiracleFragment`, actualizar tanto el QuestSO como el evento para evitar confusión semántica.
