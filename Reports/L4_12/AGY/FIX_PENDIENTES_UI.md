# FIX_PENDIENTES_UI — 23 de diciembre de 2026

Revisé el diff de CookStationUI y FIX_CARGAS_RUNTIME antes de editar. Conservé las cachés, la navegación y la interfaz móvil de subq.

- CookStationUI de escritorio. Chef y Ayudante ocupan 140 × 44 en Y 549–593. Chef empieza en X 585 y CookDuration termina en X 580. El marco de Comenzar acaba en Y 548. ActorSelection ocupa Y 594–614 y la franja de recetas comienza en 615.
- KitchenStationView. En DishReady y Burnt el tablero pasa de 210 a 248 de alto y se recalcula el ajuste a pantalla. El plato termina en Y 149, ActiveStepLabel ocupa 152–192 y los botones de 124 × 48 ocupan 196–244. Los demás estados recuperan las medidas anteriores.
- AlbumUI y UIInputFocusGuard. El álbum visible bloquea mundo y pausa. EscapeRouter consume Atrás con prioridad Panel. Primero cierra el detalle o la confirmación, después el álbum en otra pulsación. La X se trae al frente al refrescar. Se mantienen los cierres de cocina al frente.

## Verificación

Assets/_Projet/Scripts/Core/Editor/FixPendientesUiEditModeTests.cs verifica geometría, tamaño táctil, orden de cierre y consumo de Escape con ambos submodales. Invoca la construcción explícitamente y simula pulsaciones independientes mediante ResetForTests.

Resultado final de python Reports/Dispatch/precompila.py

- Assembly-CSharp — 0 errores
- Assembly-CSharp-Editor — 0 errores
- Jugador-PC — 0 errores
- Jugador-Android — 0 errores

No ejecuté Unity por el pase concurrente. Quedan pendientes la ejecución EditMode y la inspección visual de glifos, escalado y toque real. Las medidas corresponden a unidades de referencia del Canvas.
