# COCINA_APOYO · 2026-12-17

## Menú

- AmbientCharacterActor.cs:202 y AmbientCharacterSpawner.cs:179,271 aplican HasMenuFrames sin veto por nombre a Sofía, Elena, Marina, Mauricio y Bruno. Se mantiene el filtro previo de Juan.
- MainMenuAmbientDebugTests.cs:28,52 y AmbientCharacterSystemTest.cs:451 exigen presencia de los cinco en el grupo elegible y las mismas comprobaciones de los demás.
- Lectura independiente de las cinco hojas normales, cuadros 16 a 31. Las 80 celdas cumplen base a 6 px, extremo superior entre 100 y 126 y ancho de cabeza inferior a 32 en la última fila con alfa.

## Cocina

- RestaurantSceneSetupEditor.cs:408,414,2134,2362 instala el componente de presentación y usa el frente del FurnitureSO tanto en ajuste como en generación. Procesador (11,5), molino (21,5), microondas (22,5).
- KitchenRunContinuity.cs:44,56,93,237 recompone al entrar al restaurante y ajusta el área pintada del mesón de acero. El plano TryGetCounterTop queda 0,14 celdas dentro del borde superior. Solo se ofrece en filas 1 y 5, con corte en (13,5).
- KitchenFurniturePresentation.cs:240,305 alinea la base visible de cada aparato al plano. Conserva el montaje explícito y usa un mesón local si todavía no existe la franja. Se eligió el plano compartido, sin agregar muebles persistentes ni cambiar ocupación de grilla.
- KitchenRunContinuity.cs:191,250 mantiene la franja detrás de los renderers de la fila, incluidos hijos. Cada tramo tiene solo Transform y SpriteRenderer, sin colliders ni scripts de interacción.
- FurnitureSocketHost.cs:292-295,486,625,657 y KitchenFurniturePresentation.cs:255-257 sustituyen los seis accesos condicionales por guardas Unity.
- KitchenContinuityEditModeTests.cs:34,70 añade tres casos de apoyo y uno de separación, orden y ausencia de obstáculos en la franja.

## Verificación

Roslyn aislado con referencias y definiciones de Bee, sin analizadores, salida en Temp/CocinaApoyoRoslyn. Runtime correcto. Editor correcto excluyendo solo QAGeometricoRestaurante.cs y QAGeometricoEditModeTests.cs. La pasada completa encontró errores externos en QAGeometricoRestaurante.cs:53,355-358,426,434 entre otros (SaveAssets obsoleto y tipos sin resolver). Registro FullEditor.log. No se editaron esos archivos.

Sin ejecutar Unity ni alterar escenas o arte. Pendientes de la pasada de Claude la regeneración, las pruebas EditMode y la revisión visual de 16_cocina_runtime.png.
