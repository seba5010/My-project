# TEST_RUNTIME_LIFECYCLE

## Propósito
Validar el comportamiento de `RuntimeLifecycle.IsQuitting` y `MarkQuitting` en modo editor, asegurando que los caminos normales de reparenting (ObjectPoolManager.Despawn, devolución de cliente al pool) no se ven afectados cuando `IsQuitting` es `false`.

## Casos de prueba verificados
1. **IsQuitting falso por defecto**: El campo estático `quitting` inicia en `false`; la propiedad `IsQuitting` devuelve `false` antes de llamar a `MarkQuitting`.
2. **MarkQuitting pone IsQuitting en true**: Invocar `RuntimeLifecycle.MarkQuitting()` cambia el valor a `true` y la propiedad refleja este cambio.
3. **IsQuitting false preserva reparenting normal**: Cuando `IsQuitting` es `false`, `ObjectPoolManager.Despawn` reparaenta el objeto al contenedor del pool y lo desactiva, manteniendo la lógica de juego normal sin interrupciones por salida de PlayMode.
4. **IsQuitting true corta reparenting**: Cuando `IsQuitting` es `true`, `ObjectPoolManager.Despawn` salta la reparentación y la desactivación para evitar afirmaciones de Unity durante la destrucción de la escena.
5. **Estado aislado entre pruebas**: El campo privado `quitting` se reinicia a `false` en `TearDown` mediante reflexión, garantizando pruebas edit-mode independientes y sin efectos colaterales.

## Arquitectura de prueba
- Clase: `RuntimeLifecycleEditModeTests` en `Assets/_Projet/Scripts/Core/Editor/RuntimeLifecycleEditModeTests.cs`
- Métodos de setup/teardown usan `BindingFlags.NonPublic | BindingFlags.Static` para acceder y reiniciar el campo `quitting`.
- No se modificó ningún archivo de juego (.cs de runtime, arte, PNG, SaveManager, SaveData, Table, Chair, etc.).