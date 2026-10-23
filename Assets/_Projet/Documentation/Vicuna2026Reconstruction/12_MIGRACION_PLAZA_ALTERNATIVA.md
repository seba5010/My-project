# 12 — Migración recuperable de la plaza alternativa

Fecha: 2026-10-23.

## Resultado

`02_Restaurant_Plaza.unity` dejó de ser la antigua maqueta horneada sin jugador y
ahora replica la base funcional de `02_Restaurant.unity`, incluida la plaza que el
restaurante construye junto a su acceso mediante el bootstrap existente.

La migración es recuperable:

- Escena activa: `Assets/_Projet/Scenes/02_Restaurant_Plaza.unity`.
- GUID conservado: `f165e67f5fc78ef4aa68a3038dafbd51`.
- Archivo histórico: `Assets/_Projet/Scenes/Legacy/02_Restaurant_Plaza_Legacy_v330.unity`.
- El archivo histórico está excluido de Build Settings.
- `02_Restaurant.unity` no fue modificado.

## Código relacionado revisado

Se cerró el grafo de referencias directo de la escena y su generación:

- `ProjectSettings/EditorBuildSettings.asset`.
- `Assets/_Projet/Editor/BuildWindows.cs`.
- `Assets/_Projet/Editor/BuildAndroid.cs` (sólo inspección; Android sigue fuera de alcance).
- `PlazaRestaurantSceneBuilder`.
- `RestaurantSceneSetupEditor`.
- `VicunaCityBuilderEditor`.
- `VicunaCityWorldManager`.
- `RestaurantBootstrap`.
- `TestVicunaCitySetup`, `SetupVicunaTestScene` y pruebas urbanas EditMode.

El builder de migración valida antes y después de copiar que existan la cámara, el
jugador, la entrada doble y el componente real `RestaurantBootstrap`. La validación
usa el tipo del componente, no el nombre de su GameObject contenedor.

Los comandos editoriales que reconstruyen o limpian la maqueta legacy están
bloqueados en `02_Restaurant`, `02_Restaurant_Plaza` y el prototipo Vicuña 2026.
Las escenas exclusivas de prueba urbana conservan sus herramientas.

## Comparación verificable

| Estado | GameObjects | SpriteRenderers | Núcleo jugable |
|---|---:|---:|---|
| Plaza antigua archivada | 1.188 | 1.164 | No era sustituto funcional completo |
| Plaza activa migrada | 240 | 111 | Cámara, jugador, bootstrap y entrada |

La escena migrada y `02_Restaurant` comparten el SHA-256
`C0D1583BE0FFD17CE069D55057F9CE313C9EC461C1EDE4CCCF4D48F9F833B8B8`.
La escena histórica archivada conserva el SHA-256
`7EEAB976E649E69BCE86C87FEC25AC4F734AEDCC19850A1ECDFDB3E7A029654C`.

## Arte no reemplazable

Esta operación no modifica imágenes. Gabriela Mistral v5 y Torre Bauer v4
mantienen sus hashes canónicos y siguen tratadas como diseños patrimoniales no
reemplazables. Tampoco se tocaron los alimentos blindados de los lotes 01–08.

## Evidencia Unity

- Pruebas focales finales: 11/11 aprobadas, 0 fallos, 0 omitidas.
- Suite EditMode completa final: 394/394 aprobadas, 0 fallos, 0 omitidas.
- La prueba adicional confirma que el generador legacy está bloqueado en ambas
  escenas de restaurante de producción.

## Límite de la afirmación

Esta migración corrige la divergencia entre los dos mapas y deja la escena
alternativa funcional y recuperable. No demuestra todavía que la reconstrucción
visual detallada de Vicuña 2026 esté terminada: terreno, cuatro calles, recorrido,
navegación NPC, iluminación, capturas comparativas y aprobación visual del
propietario continúan como puertas independientes.
