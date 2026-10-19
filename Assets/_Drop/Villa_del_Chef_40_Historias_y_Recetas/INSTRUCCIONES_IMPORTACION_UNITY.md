# Instalar en Unity (sin sobrescribir el proyecto)

1. Abrir una copia o rama del proyecto. Comprobar que NVIDIA/OpenCode liberaron las rutas y el turno Unity.
2. Copiar el contenido de `IMPORTAR_EN_UNITY/Assets/_Projet/` a `Assets/_Projet/` de la copia, preservando `.meta`. **No** copiar una carpeta `Assets` encima de raíz equivocada.
3. Abrir Unity 6000.6.2f1, esperar importación y verificar errores de consola antes de usar el Editor.
4. Ejecutar `Tools > Villa del Chef > Validar 40 historias y recetas` para comprobar 40 historias, recetas por ID, y arte referenciado.
5. Ejecutar Test Runner EditMode de `StoryRecipeCatalog40EditModeTests` y suite completa; conservar XML/log y capturas.
6. Consumir por código con `StoryRecipeCatalog40.TryLoad(out var pack)` o `StoryRecipeCatalog40.FindByRecipeId("rec_completo_italiano")`. Resolver icono con `StoryRecipeCatalog40.ResolveDishArt(episode)`.
7. NO añadir estos episodios aún al juego como misiones con recompensa, NO duplicar `QuestManager` ni `OnCustomerOrdered`, NO introducir un segundo temporizador de paciencia. La integración debe esperar las tareas canónicas `VDC-ORD` y `VDC-ATR` con política de guardado aprobada.

## Qué NO hizo este paquete

No ejecutó Unity, no verificó Android, no cambió Unity escenas/prefabs/quest SO y no hizo commit/push. El código es un módulo NUEVO, no un parche aplicado al repositorio.
