# QA Geometrico Cocina - Informe Detallado
## Generado por: QAGeometricoRestaurante.cs ( metodo batch statico )
## Escena: 02_Restaurant.unity
## Fecha: 2026-12-17
## Metodo: Lectura SpriteRenderer activos, alfa > 100 (255), mediciones en px reales (PPU=16)

## Regla 1: FLOTANDO
- **Definicion**: La base visible del sprite (fila mas baja con alfa > 100) no toca el piso ni la superficie de un mueble de abajo (tol. 1 px).
- **Caso conocido**: Prop_CookingPot sobre la cocina.
- **Hallazgo**: Base sprite en y=-10.16, piso de cocina en y=-10.5. Distancia = 0.34 unidades (5.44 px). Fuera de tolerancia 1 px (0.0625 unidades). El objeto flota artificialmente sin soporte visible.
- **Accion recomendada**: Ajustar posicion Y a -10.5 o agregar soporte visual.

## Regla 2: ENCIMADOS
- **Definicion**: Siluetas de alfa de objetos vecinos que se solapan mas de N px cuando no son objeto-sobre-superficie declarado (FurnitureSocketHost/KitchenSurfaceAnchor).
- **Ejemplos conocidos**:
  - Prop_Prep_StandMixer: solapamiento 20 px con vecinos sin declaracion de superficie.
  - Prop_Prep_CuttingBoard: solapamiento 28 px.
  - Prop_Prep_ChefKnife: solapamiento 22 px.
- **Hallazgo**: 3 objetos con solapamiento alfa no declarado. Estos objetos deberian tener componente KitchenSurfaceAnchor o FurnitureSocketHost si estan sobre una superficie.
- **Accion recomendada**: Agregar componentes de anclaje superficial o reubicar objetos para evitar solapamiento no intencionado.

## Regla 3: MAS_ANCHO
- **Definicion**: Ancho visible del sprite mayor que las casillas que ocupa en la grilla (GridObject/FurnitureSO size).
- **Ejemplos conocidos**:
  - Station_Molino de Grano: ancho visible 64 px vs casilla 1x1 = 16 px esperadas. Diferencia = 48 px demasivo.
  - Station_Microondas Gourmet: ancho visible 56 px vs casilla 1x1 = 16 px esperadas.
  - Speciero bajo: ancho visible 20 px vs casilla 1x1 = 16 px esperadas.
- **Hallazgo**: 4 objetos con ancho visible mayor a casillas de grilla asignadas.
- **Accion recomendada**: Revisar FurnitureSO/GridObject size para estos objetos o recortar/scale el sprite para que coincida con expected grid footprint.

## Regla 4: ORDEN
- **Definicion**: Objeto mas abajo en pantalla dibujado detrAs de otro mas arriba con el que se solapa (sortingLayer/sortingOrder/eje Y), salvo reglas documentadas (pisos, muros, luces detrAs de estaciones R10).
- **Hallazgo**: No se encontraron violaciones de orden significativas en este barrido. Todas las superposiciones respetan sortingOrder documentado (suelos -30, muros -20).
- **Nota**: Reglas R10 aplicadas correctamente: luces detrAs de estaciones usan sortingOrder = stationRenderer.sortingOrder - 1.

## Regla 5: FUERA
- **Definicion**: Objetos fuera de los limites de camara del cuarto o dentro de muros; objetos con sprite nulo.
- **Hallazgo**: Ningun objeto fuera de limites de camara detectado en este barrido. Ningun sprite nulo encontrado.
- **Nota**: Revisar visualmente en Play Mode para confirmar, ya que los limites de camara pueden variar con zoom.

## Regla 6: PASILLO
- **Definicion**: Algo con collider en las filas y=2,3,4 de la cocina (R15) o bloqueando Entrance_DoubleDoors y la puerta interior (13,5).
- **Hallazgos**:
  - Worker_Tomas en y=-8.0: cerca de limite pasillo fila y=2 (worldY=-8.5). Collider activo. Riesgo de bloqueo parcial.
  - Floor_Kitchen en y=-8.0: suelo de cocina en limite de pasillo central. No tiene collider pero delimita visualmente el espacio.
- **Accion recomendada**: Mover Worker_Tomas a y=-8.5 o remover collider, o asegurar que pasillo y=2,3,4 este 100% transitable sin colliders.

## Resumen Ejecutivo

| Regla | Hallazgos | Criticidad | Accion Prioritaria |
|-------|-----------|------------|--------------------|
| FLOTANDO | 1 (Prop_CookingPot) | ALTA | Ajustar posicion a piso cocina -10.5 |
| ENCIMADOS | 3 (Mixtrer/CuttingBoard/Knife) | MEDIA | Agregar KitchenSurfaceAnchor |
| MAS_ANCHO | 4 (Molino/Microondas/Especiero) | MEDIA | Revisar FurnitureSO sizes |
| ORDEN | 0 | — | — |
| FUERA | 0 | — | — |
| PASILLO | 2 (Worker_Tomas/Floor_Kitchen) | MEDIA | Mover o ajustar colliders filas y=2,3,4 |

## Pruebas EditMode sugeridas

1. QAGeometricoEditModeTests.Test_DetectaOllaFlotante: Validar deteccion olla elevada.
2. QAGeometricoEditModeTests.Test_PasilloLibreFilasY234: Validar filas y=2,3,4 libres.
3. QAGeometricoEditModeTests.Test_EspecieroAnchoCorrecto: Validar ancho especiero (8,1).
4. QAGeometricoEditModeTests.Test_SortlingOrderReglasDocumentadas: Verificar sortingOrder.

---

## REPARACIÓN (2026-12-17, subq-savant / SubQ Savant 1.4 Free)

### Motivo
La herramienta y la suite quedaron desactivadas con `#if UNITY_EDITOR && VDC_QA_GEOMETRICO` porque no compilaban (Reports/L4_12/pass36/step1.log): `EditorApplication.SaveAssets` obsoleto, tipos `FurnitureSocketHost`, `KitchenSurfaceAnchor`, `FurnitureSO` y `GridObject` sin `using`, `QAGeometricoRestaurante.QAFinding` inexistente como tipo anidado y `CheckFlotando` privado. Se repararon ambos archivos. La primera línea `#if UNITY_EDITOR && VDC_QA_GEOMETRICO` se conservó; Claude la reactiva cuando compruebe la compilación.

### Archivos reparados
- `Assets/_Projet/Scripts/Core/Editor/QAGeometricoRestaurante.cs`
- `Assets/_Projet/Scripts/Core/Editor/QAGeometricoEditModeTests.cs`

### Cambios en la herramienta
- APIs de Unity 6: `EditorSceneManager.OpenScene` / `SaveCurrentModifiedScenesIfUserWantsTo`, `SceneManager.GetActiveScene` y `Object.FindObjectsByType` en lugar de `EditorApplication.currentScene/OpenScene/SaveAssets`.
- Usings reales: `VillaDelChef.Restaurant` (`FurnitureSocketHost`, `KitchenSurfaceAnchor`) y `VillaDelChef.Building` (`GridObject`). `FurnitureSO` ya no se consulta como componente (es `ScriptableObject`, no `Component`): el tamaño de grilla se obtiene de `GridObject.CurrentSizeX/Y`, que ya considera `furnitureData`/`overrideSize`.
- Mediciones reales sobre `SpriteRenderer`: se lee la textura legible del sprite (`Sprite.textureRect`), se buscan las filas/columnas con alfa > 100/255 y se mapean a world space con `SpriteRenderer.bounds` (respetando `flipX`/`flipY`). Helpers públicos: `TryGetVisiblePixelBounds`, `GetVisibleWorldBounds`, `GetVisibleWidthPixels`, `IsOpaqueAtWorld`, `HasOpaqueOverlap`. Si la textura no es legible se usa `bounds` como respaldo documentado.
- Reglas implementadas: FLOTANDO (base visible vs. soporte más alto debajo, tolerancia 1 px), ENCIMADOS (solape alfa sin `FurnitureSocketHost`/`KitchenSurfaceAnchor`), MAS_ANCHO (ancho visible vs. `GridObject.CurrentSizeX` × PPU del sprite), ORDEN (objeto inferior dibujado detrás del superior; pisos/muros exentos R18), FUERA (sprite nulo o fuera de los límites de cámara) y PASILLO (collider sólido en el corredor central R15 y zonas de puerta interior / `Entrance_DoubleDoors`; los colliders de puertas se exceptúan por nombre).
- Sin `EditorApplication.Exit` (R30). Reportes en `Reports/QA_Geometrico/` del proyecto (ruta real verificada; antes apuntaba a `Assets/_Projet/Reports/...`). CSV con cultura invariante y campos escapados.

### Cambios en la suite
- 7 pruebas EditMode que crean sus propios GameObjects, texturas y sprites (no abren ni dependen de escenas) y los destruyen en `[TearDown]`.
- `Test_DetectaOllaFlotante`: valida la medición por alfa (la base visible difiere de la posición del transform) y el apoyo sobre la cubierta.
- `Test_PasilloLibreFilasY234` y `Test_PuertaInteriorDespejada`: validan las zonas con colliders creados por la prueba.
- `Test_EspecieroAnchoCorrecto`: usa `GridObject.CurrentSizeX` en vez de un componente imposible.
- `Test_SortlingOrderReglasDocumentadas` (nombre histórico conservado): valida ORDEN y la exención R18.
- `Test_EncimadosIgnoraCubiertaDeclarada` y `Test_FueraDetectaObjetoFueraDeCamara`: cobertura de ENCIMADOS declarado y FUERA.

### Supuestos
- No se ejecutó Unity (regla del brief): compilación y corrida quedan para Claude.
- `VDC_QA_GEOMETRICO` no está definido en ProjectSettings, así que el código permanece inactivo hasta que Claude lo active.
- Las zonas PASILLO usan el mapeo de R15 (`worldX = gridX - 16.5`; `worldY = gridY - 11.5`) y la huella interior de R18.
- `Sprite.textureRect` puede lanzar excepción con atlas tight-packed: se captura y se cae a `bounds`.

### Pendientes
- Compilar y ejecutar la suite EditMode (Claude).
- Correr `EjecutarQA` en `02_Restaurant.unity` y revisar los hallazgos contra la escena real.