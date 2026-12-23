# VDC-L6-04A — Movilidad exterior de Vicuña

2026-12-17 · Codex · ENTREGADA_PARA_REVISION

## Cambios

Rutas relativas a Assets/_Projet/Scripts/.

- Characters/PlayerController.cs:22,113,357 — En 05_Vicuna la velocidad máxima es 7 unidades/s y la aceleración es 42 unidades/s², ambas serializadas. Desde reposo alcanza el máximo en unos 0,17 s con entrada plena. Al soltar el control frena de inmediato. El interior conserva moveSpeed (4,2 por defecto). Margen de 0,5 unidades para los pies respecto del perímetro urbano.
- Input/CameraController2D.cs:26,32,126,176,211,301,310,416 — Seguimiento centrado y tamaño ortográfico inicial 9 limitado por minZoom y maxZoom (3,5 a 12 en la ciudad). Cámara y jugador leen las caras internas de los cuatro BoxCollider2D de WorldBounds_Vicuna2026. Si falta el perímetro completo se conservan los límites de respaldo. Se acota también la posición interpolada al cambiar el zoom. Se protege la entrada con foco de texto o teléfono abierto y se conserva el filtrado táctil de TouchInputManager.
- UI/PauseMenuUI.cs:27,34,114,196 — Botón «Volver al restaurante» junto a Pausa solo en 05_Vicuna. Clic, toque, H o botón superior derecho del mando (RB/R1). Sin modal. Se bloquea durante pausa, transición, escritura o teléfono abierto. Reutiliza NPC/RestaurantDoorTrigger.cs:52 para guardar y llamar a ShopTransitionManager con el retorno frente a la puerta. Si falta la puerta usa el punto exterior predeterminado del gestor.

## Verificación

- Core/Editor/L6_04_MovilidadEditModeTests.cs:12,29,35 — Tres pruebas, seis casos. Comparan las velocidades, verifican la disponibilidad del atajo en la ciudad, restaurante, tienda y escena vacía, y comprueban el zoom con límites normales y restringidos.
- Roslyn externo del SDK 8.0.318 con respuestas de Bee 1900b0aE adaptadas a Temp/L604Roslyn y el archivo nuevo incluido. Assembly-CSharp y Assembly-CSharp-Editor terminaron con código 0, 0 errores y 22 advertencias en total. Ninguna advertencia en los cuatro archivos de esta entrega. git diff --check sin errores.
- No se ejecutó Unity ni EditMode. Queda verificar en juego la respuesta de los tres controles, el encuadre en los bordes y la disposición del botón en móvil. Las pruebas de disponibilidad cubren la condición de creación del botón, sin simular la transición real.
- Sin cambios de escenas, colisionadores, arte ni metadatos. Las rutas peatonales e interacciones de la tarjeta completa quedan fuera de la parte A.
