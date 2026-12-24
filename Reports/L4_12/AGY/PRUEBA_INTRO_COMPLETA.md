# PRUEBA_INTRO_COMPLETA

La suite de EditMode está en `Assets/_Projet/Scripts/Core/Editor/IntroCompletaEditModeTests.cs`, categoría `PRUEBA_INTRO_COMPLETA`. Contiene cinco casos, contando las dos variantes de uniforme.

## Cobertura

- Partida nueva en 03_Prologue, carta de Don Mateo, nombre, selección circular en ambos sentidos, confirmación, uniforme negro o blanco, bienvenida y destino 02_Restaurant.
- Doble pulsación de salto con las mismas comprobaciones de persistencia y restaurante. Regreso desde la carta a 01_MainMenu sin guardar ni iniciar partida.
- Validación de las fichas del carrusel con el catálogo real. La comprobación exhaustiva se ejecuta aparte para evitar precargar las fichas durante el recorrido.
- El mock captura los campos relevantes en cada SaveGame. La última copia alimenta GetEligibleFriendIds y GetEligibleHelperFriends. Se comprueba que ambos grupos tienen candidatos y excluyen al protagonista. ReleaseAllExcept conserva una sola entrada y la misma referencia del jugador.

Se reutilizan los mecanismos de IntroCargaPerezosaEditModeTests, CharacterCatalogEditModeTests y PrologueSkip. Sus auxiliares privados permanecen intactos. Las pruebas existentes cubren el detalle de la ventana de precarga, la paridad del índice y la caducidad y etiquetas del salto.

## Corrección

El índice y la ficha de Juan lo marcan como jugable. LoadAvailableCharacters aceptaba todos los IDs del filtro Player. En PrologueController.cs se omite a Juan al crear una partida, respetando una identidad ya bloqueada en un guardado anterior. Tomás ya estaba fuera del filtro. Se conserva la carga perezosa sin modificar el índice ni las fichas.

## Verificación

`python Reports/Dispatch/precompila.py` terminó con código 0.

| Configuración | Errores |
| --- | ---: |
| Assembly-CSharp | 0 |
| Assembly-CSharp-Editor | 0 |
| Jugador-PC | 0 |
| Jugador-Android | 0 |

La inspección estática encontró 33 IDs tras excluir a Juan, todos con referencias serializadas de animador y vista previa para al menos un uniforme de chef.

No se ejecutó Unity. Las pruebas quedan compiladas y pendientes de ejecución en EditMode. Se usan objetos inactivos, inicialización por reflexión, botones uGUI y ApplyResponsiveLayout del controlador visual. Se interceptan los destinos sin abrir escenas ni ejecutar fundidos. TearDown destruye los objetos temporales, restaura los estáticos intervenidos y llama a CharacterCatalog.ResetCacheForTests. El mock no escribe archivos de partida.
