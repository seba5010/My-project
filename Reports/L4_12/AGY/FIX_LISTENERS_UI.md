# FIX_LISTENERS_UI · 24 de diciembre de 2026

Revisión estática de AUDIT_SUSCRIPCIONES.md sobre Assets/_Projet/Scripts/UI. Las líneas indican el AddListener actual. Se descartan los diez hallazgos por acumulación. Sin cambios en C#.

| ID | Archivo y línea | ¿Se reutiliza el botón? | Evidencia |
|---|---|---|---|
| M1 | CookStationUI.cs 728 | No | AddFavorite crea un disco con K.Shape en cada tarjeta nueva, también en móvil. |
| M2 | CookStationUI.cs 779 | No | BuildStripItems limpia stripContent (740) y crea Recipe_ con K.Rect (763). |
| M3 | CookStationUI.cs 804 | No | La misma limpieza elimina RecipeBlocked_. Se crea otra tarjeta (794) y la lambda está vacía. |
| M4 | CookStationUI.cs 1037 | No | Se limpia mobileContent (988). MobileCard crea una fila Ingredient_ nueva (1026). |
| M5 | CookStationUI.cs 1078 | No | BuildMobileRecipes crea el carrusel bajo mobileContent y cada tarjeta con MobileRect (1067). |
| M6 | BuildUI.cs 196 | Sí, permanece al repoblar | Start llama a SetupCategoryTabs (138). Cada pestaña nace con su botón (171–177). PopulateCatalog no vuelve a configurarla. |
| M7 | BuildUI.cs 457 | No | PopulateCatalog destruye las tarjetas anteriores (329) e instancia el prefab o crea un objeto por artículo (374). El botón pertenece a esa copia. |
| M8 | BuildUI.cs 655 | Sí | Almacenar se crea y enlaza dentro de la condición contextualBar == null (616). |
| M9 | BuildUI.cs 668 | Sí | Vender tiene la misma condición. Volver a mostrar la barra solo la activa (687–689). |
| M10 | BuildUI.cs 681 | Sí | Cancelar también se enlaza dentro de la condición, una vez por barra. |

KitchenReferenceLayout.Shape usa Rect, que crea un GameObject (15–20). Clear destruye los hijos (67–74). MobileCard usa MobileRect, que también crea un GameObject (1094–1119). La destrucción diferida durante el juego no vuelve a enlazar las instancias anteriores.

## GameEvents

Las altas directas en OnEnable de BuildUI, CookStationUI, DayNightClockUI, PhoneUIController y StaffMenuUI tienen bajas en OnDisable con los mismos eventos y métodos. También se verificaron los métodos auxiliares de QuestHUDTrackerUI, TableOrderNotesUI y OrderBoardService. TableOrderNotesUI protege el doble acceso a RegisterEvents con eventsRegistered y OrderBoardService usa subscribed. No se detectaron bajas pendientes en este ciclo. Los registros únicos de Awake o Start con baja en OnDestroy se revisaron por separado.

## Verificación

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. Por instrucción del usuario no se ejecutó Unity ni se probaron toques en Play Mode.
