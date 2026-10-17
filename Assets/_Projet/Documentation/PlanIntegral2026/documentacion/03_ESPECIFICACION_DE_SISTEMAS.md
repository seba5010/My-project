# VILLA DEL CHEF — ESPECIFICACIÓN DE SISTEMAS, CONTRATOS Y ARQUITECTURA
**Tipo:** especificación complementaria, no confirma que cada método ya cumpla el contrato. Los paths documentados son archivos observados en `feature/gravitas-full-integration`; validar nombres y firmas nuevamente antes de editar.

## 1. Arquitectura: datos, ejecución y vista
**Datos persistentes:** `SaveData` es snapshot de partida, `ScriptableObjects` contienen definiciones estables (RecipeSO, IngredientSO, CharacterSO, StationSO, FurnitureSO, NPCSO y demás), `GameEvents` disemina notificaciones; ningún panel UI debe inventar o persistir reglas de negocio. `GameManager`/bootstrap crea servicios en orden explícito. Vista de pantalla escucha eventos y consulta estados de managers; los managers no deberían necesitar instanciar una tarjeta UI para operar.

**Orden sugerido al abrir gameplay:** 1) cargar configuración; 2) cargar SaveData con migración; 3) validar IDs y assets; 4) inicializar inventario/economía/recetas; 5) crear grid y zona; 6) construir escenario físico; 7) restaurar muebles; 8) restaurar estaciones, comidas en mostrador y cultivos; 9) resolver personaje/worker; 10) habilitar clientes y entrada; 11) restaurar progreso narrativo/UI; 12) registrar autosave. Todas las fases deben ser idempotentes. No destruir mesa inicial al restaurar un snapshot vacío; detectar diferencia entre «partida nueva» y «partida con local deliberadamente vacío».

**Invariante de transacciones:** cualquier acción que mueve dinero/ingredientes/platos o paga una recompensa debe tener identificador idempotente o marca de finalización. Validar antes, confirmar de forma atómica, guardar estado, emitir evento una sola vez. En interacciones repetidas o app suspendida no cobrar dos veces.

## 2. Flujo de escenas y estados globales
`00_Boot -> 01_MainMenu -> 03_Prologue -> 02_Restaurant`; Continuar va a prólogo o restaurante de acuerdo con save real. `MainMenu`: Start/Continue/Options/Credits/Quit(PC); `Prologue`: nombre->avatar->confirmación->uniforme->bienvenida; `Restaurant`: tutorial inicial/no tutorial según save. Volver a menú no destruye la partida.

**Estados de partida:** `NotStarted`, `PrologueInProgress`, `RestaurantPlayable`, `StoryCompletedFreeplay`. **Estados de restaurante:** `Closed`, `Opening` (visual opcional), `Open`, `Closing` (sin spawns nuevos), `ClosedWhenEmpty`. En `Closing`, los clientes existentes mantienen contrato de servicio y pagan antes de salir. Evitar que Closing cancele orders o reserve mesas para nuevos grupos.

## 3. Cocina por estaciones — especificación de interacción fundamental
Archivo base observado: `CookingStation.cs` con `Idle`, `Cooking`, `DishReady`; `CookStationUI.cs` existe. Separar estación física, menú de selección y lógica de preparación.

**Ficha de estación (data-driven):** `stationId`, `type`, `acceptedRecipes`, `footprint`, `walkableInteractionPoints`, `spritesFront/Back/Side`, `visualEffect`, `soundLoop`, `capacity`, `maxQueue`, `unlockLevel`, `maintenanceFuture`, `state`, `currentRecipeId`, `startedUtc`, `finishUtc`, `readyDishId`. Prefabs deben estar en `Assets/_Projet/` y registrar GUIDs correctos.

**FSM:**
`Idle --[recipe valid + resources committed]--> Cooking --[timer ended]--> DishReady --[collect + destination capacity]--> Idle`.
`Cooking --[app paused/reloaded]--> Cooking OR DishReady` según timestamp guardado. Si falla iniciar (sin ingrediente/estación no corresponde), permanece `Idle` y no consume. Si destino lleno, permanece `DishReady` y permite reintentar; no desaparece plato. No venta ni movimiento de estación activa sin acción explícita segura.

**Interacción recomendada en panel, pensada para la claridad de las referencias de ChefVille sin copiar arte:**
1. Clic/tap sobre estación de mundo con sprite correcto y feedback visual suave.
2. Se abre ventana contextual con encabezado de estación: nombre, símbolo y botón X ubicado fijo arriba a la derecha.
3. A la izquierda o en carrusel: familias de recetas compatibles; cada tarjeta contiene sprite real del plato, nombre, tiempo, monedas/XP, estrella y disponibilidad.
4. A la derecha: receta seleccionada con ingredientes en iconos individuales y contadores `[tengo / necesito]`, estados crudo/picado/lavado/molido y enlaces al procesamiento faltante.
5. CTA dinámico: `Preparar`, `Comprar ingrediente`, `Ir a procesar`, `En cocción`, `Recoger`; nunca activar dos al mismo tiempo ni usar botón decorativo.
6. Al cocinar: cerrar panel opcionalmente, mostrar progreso tanto sobre la estación (indicador) como en panel. Etapas físicas visuales: preparación, cocción, plato listo; humo/brasas/sonidos solo para estación apropiada.
7. Al terminar: campanita/pequeño destello, objeto preparado, retirar a inventario/mostrador según sistema real. La acción de recoger no debe poder repetirse dos veces.
8. En Android: área táctil usable con pulgar, Safe Area, botones con hitboxes generosas, contraste suficiente, scrolling y no bloquear juego por teclado.

**Contrato visual:** el usuario debe validar un wireframe comparativo con sus pantallazos reales; no sustituirlos con una UI genérica del agente. Mantener estilo pixel art propietario y coherencia con paneles existentes. No usar imágenes de la referencia de juego tercero ni copiarlas exactamente.

## 4. Mise en place, conservación y crafting
`Ingrediente crudo (0) -> Lavado/Pelado/Cortado (1) -> Molido/Procesado (2) -> Sofrito/Preparación intermedia (3) -> Cocción final`. No todas las recetas exigen las cuatro etapas; se modelan como grafo dirigido con requisitos. Una receta puede usar `ing_tomate` fresco o `ing_tomate_picado`, pero no asumir equivalencias silenciosas. `CraftingStation`/`CraftingManager`, `WashStation`, `ColdStorageStation`, `MicrowaveStation`, `PreservationManager` deben coordinar sin duplicar ingredientes.

**Ejemplo formal:** para un completo italiano (ID exacto a confirmar), salchicha + pan + palta procesada + tomate cortado + mayonesa -> ensamblaje -> sprite `prep` -> plato listo -> plato servido. Mostrar qué estación transforma cada ingrediente. Si se cierra app mientras se pica, evaluar timestamp solo para procesos offline permitidos.

**Estados de preservación:** `Fresh`, `Washed`, `StoredCold`, `Frozen`, `Thawing`, `Thawed`, `Spoiled` si el GDD lo confirma y existen datos. El refrigerador no duplica inventario; cambia ubicación/estado con regla explícita. Todo deterioro debe ser razonable para un juego cozy y no destruir la economía offline de un usuario ocasional.

## 5. Servicio y grupos, invariantes de estados
Elenco Friends: protagonista y helper nunca se instancian como clientes con la misma identidad. Customer normal usa `rnormal`; Player/Helper solo un traje completo seleccionado `rnchef` o `rbchef`. Reutilización de pool limpia identidad anterior y Animator.

**FSM de mesa:** `Available -> Reserved -> Occupied -> WaitingFood -> Eating -> Dirty -> Cleaning -> Available`; cancelación de una reserva incompleta libera sillas de manera segura; mesa con un solo cliente de un grupo ocupa mesa completa hasta retiro. `Table.cs` contempla pedidos por comensal y sillas perimetrales. **FSM de cliente:** `Spawned -> Queue/SearchSeat -> Walking -> Seated -> Ordering -> WaitingFood -> Eating -> Paying -> Leaving -> Pooled` con estados de error `UnableToSeat`, `UnableToReach`, salida amigable. **FSM del ayudante:** `Idle -> FindJob -> ReserveJob -> WalkToCounter -> PickUpCorrectDish -> WalkToTable -> DeliverExactOrder -> ReturnIdle`, rama limpiar (`ReserveDirtyTable -> Walk -> Cleaning -> Release`).

**Invariantes críticas:** pedido solo se marca servido al cliente correcto, 1 transacción por pago, platos del mostrador no se pierden por falta de espacio, trabajador despedido libera reservas, limpieza se inicia solo tras terminar grupo, ningún client teleporta ante fallo A*, nadie atraviesa muros, rutas ocupadas deben replanificarse o fallar limpiamente.

## 6. Construcción 2.5D isométrica y navegación
Usar grid 2D como fuente de colisión lógica, aun si la representación es isométrica 3/4. `GridManager` valida footprints y zonas; `BuildManager` confirma capacidad y caminos. Posiciones de lógica (`x,y`) se convierten a mundo por método calibrado; `SortingGroup/SpriteRenderer.sortingOrder` se basa en pie o pivote, no en centro de sprite. Sombra de contacto siempre adherida al suelo. Diferenciar 3 orientaciones visuales a sprites en vez de rotación Z destructiva; `GridObject.ApplyRotationVisuals` existe en el proyecto.

**Muebles:** `front`, `back`, `side`, `flipX`, pivote pies, hitbox y zona; variantes opcionales no llevan a muebles de cabeza. El usuario exige calidad visual alta y diversidad de muros, puertas, pisos, estantes y mesas. No modificar un sprite original sin autorización visual individual. `PPU` debe calibrarse por familia y tamaño físico; discrepancias ya registradas en DEC-006.

**Portales:** puerta doble de entrada y puerta de cocina, animación visual no altera collider hasta frame habilitado; dos agentes no se quedan permanentemente atrapados al cruzarse. Las rutas para player, ayudante y cliente deben tener puntos de entrada/salida accesibles, incluso tras construcción.

## 7. Una cuadra de Vicuña y proveedores
Ubicar restaurante frente a plaza como diseño de la escena, con vecinos de carne, especias y abastecimiento a sus lados. No convertir plaza en cocina ni inventar planta exacta de edificio real. La investigación unificada contiene bordes de plaza, fotografías y mapas; escoger lado concreto requiere aprobación. La escena actual debe ser una cuadrícula operacional **de la cuadra**; la plaza puede verse como fondo o referencia exterior, el mundo abierto es una expansión. Distinguir imagen histórica, hecho observado y arte ficticio.

**Flujo vendedor:** `Approach -> InspectCatalog -> Select -> ValidateCurrency+Stock+Destination -> Commit -> Feedback -> StockPersist`; `restock` ocurre por reloj si permitido. Inventario incluye ingredientes `unit`, `quality`, `state`, `quantity`, `maxStack`, `sourceVendorId` cuando agregue valor. No depender de servicios online para transacciones locales.

## 8. Balance de economía y niveles
Internamente puede existir `gold` histórico, pero UI nombra CLP y lukas. Definir validador de monedas para evitar valores negativos y truncamientos. XP = progresión general; reputación = satisfacción y atracción; estrellas = dominio por receta, no moneda gastable. Las reglas de progreso deben ser auditablemente separadas.

**Maestría implementada según código leído:** 1★ 3 pagos válidos, 2★ 8, 3★ 15, 4★ 25, 5★ 40; valores de bonos en ROADMAP feature: 1★ +5% oro/XP, 2★ -5% tiempo, 3★ +1 porción si existe espacio, 4★ +10% propina/+1 reputación, 5★ insignia. No aplicar un hito de 150 como quinto escalón sin resolver DEC-005: esa cifra pertenece al regalo culinario en otro capítulo. Regla crucial: la maestría se acredita cuando se paga un servicio exitoso, no al iniciar cocción; no duplicar en Frenesí.

**Ficha real al jugar:** propuesta de «Legado culinario 150 servicios» distinta de las cinco estrellas, con datos realistas, PDF/PNG local sin QR falso. PDF requiere recetas domésticas revisadas, licencias de imágenes y exportación soportada. No tratar una receta real como traducción 1:1 de temporizadores de videojuego.

## 9. Tiempo, estaciones, eventos, Frenesí y Milagros
7 franjas documentadas: Madrugada, Desayuno, Prealmuerzo, Almuerzo, Once, Cena, Noche. Hora modifica peso de spawn y sugerencia de menú; no bloquea recetas fuera de horario. Evento modifica demanda, decoración, diálogos, bonus pequeños y repertorio temporal. Aniversarios/cumpleaños ficticios asociados al juego, nunca consultar datos privados de personas reales.

**Frenesí** (`FrenzyManager` observado): evento global temporal de hora punta/racha. El GDD propone 30–45 s y multiplicadores 2x cocina/oro, pero estos son parámetros de balance sujetos a test. **Milagros**: por habilidad con duración/cooldown y fatiga corta; Enfoque, Manos Rápidas, Tiempo Lento, Servicio Impecable están nombrados en roadmap. Si Frenesí y Milagro se activan simultáneamente, escoger política matemática explícita (sugerencia: acotar el producto de multiplicadores y no duplicar XP/monedas por evento). Cierre de local no concede pago extra por nuevos spawns; en pausa se congela tiempo jugable o se aplica una política estable y visible.

## 10. UI / UX y controles
Pantallas de calidad que requieren storyboard y QA: Main Menu, Prologue 5 pasos, HUD, panel cocina, inventario, mercado, personal, construcción, recetas, maestría, misión, opciones, modal cerrar, diario. Todas con `Screen → acción esperada → feedback → persistencia → error recuperable`. Evitar controles inertes o «UI pro» ornamental.

**Cocina:** prioridad máxima para iteración a partir de pantallazos. Separar visual física de panel, escala correcta, herramienta de crafteo, menús con 3 fases e ingredientes claramente legibles, X real que preserve estado, scrolling táctil. Validar expresamente la maqueta antes de generar assets. Incluir modo legibilidad texto grande y anti-parpadeo para Frenesí. No mostrar premios enormes que cubran pedidos.

## 11. Persistencia, IDs y migraciones
Claves estables `recipeId`, `itemId`, `characterId`, `stationId`, `furnitureInstanceId`, `groupId`, `paymentToken`, `missionId`, `eventId`. `SaveManager` mantiene `.json`, `.tmp`, `.bak` según código; probar escenario de corte de escritura. Save version y migraciones deben tener archivo de fixtures por versión; jamás resetear progreso para «arreglar» importación. Atomicidad: es mejor guardar snapshot después de confirmar compra y antes de notificar UI; si persiste doble side effect, añadir ledger/transaction token.

**Test de migración:** datos v1...vN, ausencia de nuevo campo, colección null, guardado corrupto y backup válido, referencia a receta eliminada, cambio de personaje con traje incompleto, 0 inventario, hora adelantada, vieja escala/posición de mueble.

## 12. Contrato de contenidos y arte
No suplantar sprites personalizados por formas simples. Conservar paleta y volumen actuales: comida iconografía reconocible; estaciones front/back/side; un sprite de referencia `Completo Italiano` para densidad de detalle, vegetación rica en hojas y luces; UI visualmente integrada. Frames: respetar manifest real, mapeo 4x16 cuando se compruebe, 8 direcciones donde exista, fallback molde solo cuando falte animación y jamás para borrar identidad.

**Pipeline por asset**: `brief textual -> muestra estilo -> identidad/referencia -> coordenadas cell/manifiesto -> arte propuesto -> inspección PNG y transparencia -> importación sin destruir GUIDs -> QA paleta/cortes/pivotes -> captura en Unity -> aprobación -> commit posterior`. Si la calidad no alcanza, marcar falla, no ampliar masivamente.

## 13. Requisitos mínimos de telemetría local para QA
Sin recolectar datos personales: logs de sesión reproducible con timestamp relativo, escena, versión, acción, entityId, estado anterior/nuevo y resultado. Evitar volcar nombre del usuario, archivos privados o coordenadas reales. Cada test produce `caseId`, `result`, `duration`, `logs`, `screenshot`, `commit`, `device`, `knownIssue`.

## 14. Diagrama de flujo completo de turno
```mermaid
flowchart TD
  A[Partida cargada] --> B[Restaurante cerrado]
  B --> C[Preparar ingredientes y estaciones]
  C --> D[Abrir restaurante]
  D --> E[Llegan clientes y grupos]
  E --> F[Reservar mesa completa]
  F --> G[Pedidos por persona]
  G --> H{Ingredientes suficientes?}
  H -->|No| I[Comprar vecino o procesar]
  I --> H
  H -->|Sí| J[Cocinar con estación compatible]
  J --> K[Plato listo]
  K --> L[Mostrador con espacio]
  L --> M[Entrega a persona correcta]
  M --> N[Comer y pagar una vez]
  N --> O[Mesa sucia y limpieza]
  O --> P{Seguir abierto?}
  P -->|Sí| E
  P -->|No| Q[Cerrar entrada y finalizar presentes]
  Q --> R[Guardado y progreso]
```

## 15. Contratos del proyecto que NO deben violarse
- No mover Unity scenes fuera `Assets/_Projet/Scenes`; no modificar `.meta` a mano sin verificar GUID.
- No colocar un segundo Player o Friend activo como comensal; no usar outfits cruzados.
- No recompensar compra, servicio o estrella dos veces por UI doble-tap.
- No perder platos/inventario al llenar mostrador, cambiar escena, guardar o pausar.
- No reabrir restaurante solo por cambiar franja horaria.
- No regenerar assets ni reemplazar originales salvo pedido/aprobación explícita.
- No declarar prueba «ejecutada» si se calculó o dedujo desde código/bitácora.
- No crear «mundo abierto» mientras el primer servicio no haya superado la puerta G2.
