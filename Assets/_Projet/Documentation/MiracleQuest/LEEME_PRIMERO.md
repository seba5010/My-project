# Villa del Chef — Misión de Nico: Los Tres Fragmentos del Valle

**Paquete de assets y scripts de visibilidad, preparado para integrar. No está instalado ni probado en Unity/Android.**

## Regla innegociable

1. Hasta que el jugador **alcance el nivel 12 Y acepte personalmente la misión de Nico**, NINGUNO de los tres escondites exclusivos puede verse, brillar, aparecer en minimapa, emitir sonido, tener collider activo ni responder al botón de interacción.
2. Llegar al nivel 12 **NO** hace visibles los objetos; únicamente habilita que Nico ofrezca la misión.
3. Al aceptar `quest_nico_tres_fragmentos`, se muestran los tres escondites donde corresponda, y solo aquellos que no hayan sido recogidos.
4. Tras recoger un fragmento, desaparecen TODOS sus elementos exclusivos (cofre/caja/maceta de misión y efectos), se guardan los IDs y el objeto no vuelve a aparecer tras cargar la partida.
5. Tras finalizar o abandonar la misión, los objetos quedan ocultos; al retomarla, se muestra únicamente lo pendiente. La desactivación o abandono debe reflejarse en el diario de misiones.
6. Árboles, veredas, monumentos y otros recursos de decoración ordinarios del mapa **NO deben ocultarse**. Solo se ocultan los objetos exclusivos de esta misión.

## Contenido

- `Assets/_Projet/Resources/MiracleQuest/Sprites/Fragmentos/`: 3 sprites individuales RGBA de cristales.
- `.../Collar/`: 4 estados de reconstrucción (0,1,2,3 fragmentos) + collar original de la conversación en PNG transparente.
- `.../Escondites/`: 3 escondites distintos con versión cerrada y vacía.
- `.../Efectos/`: 3 tiras 4x64, animación visual de colección.
- `.../UI/`: iconos de inventario, icono app Milagros, botón HUD y marcador conceptual.
- `Assets/_Projet/Scripts/MiracleQuest/`: gate de visibilidad, pickup interactivo y campos de guardado.
- `Assets/_Projet/Scripts/Core/Editor/`: pruebas de la regla de visibilidad.

## Integración paso a paso (sin modificar escenas por scripts externos)

1. Copiar la carpeta `Assets` a la carpeta `Assets` del proyecto Unity (primero revisar rutas/GUIDs y conflictos); no sobrescribir assets previos.
2. En Unity, crear un `QuestSO` llamado `quest_nico_tres_fragmentos` en `Resources/Quests/` con:
   - `questID = quest_nico_tres_fragmentos`
   - `title = Los Tres Fragmentos del Valle`
   - `isPartOfArc = true`, `merchantID = nico`, `parentArcID = nico`
   - `questType = CollectIngredients`, `targetID = nico_fragmento`, `requiredAmount = 3`
   - `rewardCoins = 0`, `rewardXP = 60`, `rewardReputation = 0` (collar como recompensa especial gestionada al finalizar).
   **IMPORTANTE:** este reuso del tipo CollectIngredients es un adaptador temporal del manager actual; preferir un tipo de misión específico durante integración definitiva.
3. Implementar `minLevel = 12` en `QuestSO` y agregar la verificación en `QuestManager.CanAcceptArcQuest`: `if (ProgressionManager.Instance == null || ProgressionManager.Instance.CurrentLevel < quest.minLevel) { reason = ...; return false; }` (importar el namespace). Sin ese cambio, el bloqueo de aceptación por nivel no estará garantizado: **no publicar** hasta hacerlo.
4. Registrar a Nico como NPC que puede dialogar y ofrecer la misión. El `CharacterSO` encontrado en GitHub (`Characters/nico.asset`) es actualmente seleccionable y no es comerciante. NO convertirlo a comerciante. Crear un `NPCSO` dedicado y una oferta especial mediante diálogo, con alternativa narrativa si Nico fue seleccionado como protagonista. No poner una segunda copia de Nico sin revisar la escena.
5. En cada escena jugable con hallazgos, crear un **GameObject activo** `NicoMiracleFragmentWorldRoot` y añadir `NicoMiracleFragmentWorldGate`. Añadir los tres `NicoMiracleFragmentPickup` como hijos, cada uno con su ID único, `Collider2D` trigger y un hijo `VisualRoot` que contiene TODO lo exclusivo del objeto: sprite, luz, partículas, marcador, etc. Asignar `VisualRoot` al campo correspondiente. NO desactivar el GameObject del gate.
6. Verificar desde el editor que cada `VisualRoot` comienza INACTIVO (checkbox desmarcado en escena/prefab); el gate lo habilita al aceptar la misión. Esto evita incluso flashes visuales antes de `Awake`.
7. Colocar solo en caminos accesibles del mapa con `VicunaWorldCoordinateSystem`, sin atravesar muros ni sobreponer objetos patrimoniales protegidos. Las coordenadas del JSON son **sugerencias relativas NO validadas**, no pegarlas sin probar navmesh, colisiones y cámara.
8. Conectar `QuestManager.AcceptArcQuest` con el diálogo de Nico para que se active SOLO por decisión del jugador; la visibilidad se actualiza automáticamente al cabo de hasta 0.25 s.
9. La recompensa del collar debe entregarse UNA sola vez al hablar de nuevo con Nico tras 3/3; ajustar `QuestManager.CompleteQuest` y otorgar `nicoThreeCrystalsCollarGranted = true` de forma transaccional (no al recoger el tercer fragmento). Añadir equipamiento y activación al sistema actual de `MiracleManager`/`PhoneUIController`, no como sistema paralelo.
10. Correr los tests EditMode y el checklist en `PRUEBAS_QA.md`. Luego probar en el APK Android.

### Nota sobre interfaz

- El teléfono muestra el catálogo y permite **equipar/desequipar** en `Teléfono > Milagros`.
- El botón de HUD solo se ve si el collar está equipado y permite activar un cristal, jamás equipar o comprar.
- Marcadores de misión y pistas sobre las ubicaciones siguen la MISMA regla de visibilidad: escondites y pistas NO visibles antes de aceptar.
- Mostrar al jugador 0/3, 1/3, 2/3, 3/3 en el diario; no marcar la misión como cobrada al llegar a 3/3.

## Configuración de imágenes Unity

- `Texture Type: Sprite (2D and UI)`; `Sprite Mode: Single`; `Filter Mode: Point`; `Compression: None`; transparencias RGBA.
- Pixel sprites nativos se entregan ampliados por nearest-neighbor, sin filtros suaves. Se recomienda ajustar `Pixels Per Unit` según destino: mundo 16 o escala indicada por el atlas existente; UI dimensionada con RectTransform.
- Efectos 4x64: 4 frames horizontales, cada celda 64x64, 8–12 fps sugeridos.

**No incluye integración automática en GitHub, scene/prefab real, ni validación de navegación de Nico; requiere integración final y QA.**
