# Villa del Chef — Plan de estabilización QA (27-10-2026)

Base: testeo manual de 18 páginas, log Unity adjunto y auditoría de main en commit bb08a0acac0396021afa482e974d2dbd60b8f2a1.

## P0 — Fallos verificables
- [x] PhoneMessageUI: preparar estructura antes de refrescar pestaña; NRE observado en RefreshMessageList:373 al ejecutar PhoneUIController.ShowMessages.
- [x] WorldClockManager: duración predeterminada día 20 minutos reales (5/6 s por minuto de juego). Mantener migración legacy existente; revisar otros consumidores de día de 900s.
- [x] Arreglar verdaderamente el pipeline de mensajes, no sólo evitar NRE: mensajes generados, persistidos, visibles y clicables.
- [x] Character pooling: ObjectPoolManager avisa que no existe prefab Customers. Registrar prefab/prewarm o deshabilitar intento hasta prefab real.
- [x] Chapter09 inventario: IDs ing_carne_vacuno, ing_potato, ing_vienesa, ing_bread, ing_meat, etc. Verificar centralización de IDs y consumir sólo al confirmar.
- [x] Chapter05_MemoriaServicios: CheckMaestria5Estrella incrementa por CADA plato, no cuando se llega a 5 estrellas; vincular a RecipeMasteryManager.GetStars y evento de upgrade, deduplicando recipeID. Auditar save previo antes de corregir contadores.
- [x] Verificar error de cleanup al cerrar escena: SaveManager residual (`OnDestroy` limpio y verificado).

## P1 — Interfaz y UX obligatoria
- [x] Regla global visual para todas las pantallas: no texto blanco ni demasiado claro sobre fondos de UI; usar texto oscuro legible, contraste auditado y estados enabled/disabled distinguibles (`DarkText` #2E1F14 / #18120D aplicado en PhoneUI, PhoneMessageUI, MarketUI, VendorUI, PreservationUI, QuestHUDTracker).
- [x] Reclamo de misiones: botón contrastado, sonido propio, modal recompensa+desbloqueos, efecto una sola vez y persistencia (`P0QuestClaimAndClockEditModeTests` + `PhoneUIController.Missions.cs`).
- [x] HUD: dock compacto de 3 botones (CONSTRUIR, INVENTARIO, MISIONES) sin obstruir phoneTab; aplicaciones completas en el smartphone (`PhoneUIController`); comandas compactas (`TableOrderNotesUI`) sin oclusión.
- [x] Radio: corregir scroll y botonera Play/Cola/Favoritos/Info; input consume teclas y deshabilita atajos del juego mientras hay foco (`UIInputFocusGuard` + `TMP_InputField`); reactivar al salir; ocultar diagnóstico Openverse; conservar logs y estado real proveedor.
- [x] Teléfono: pausa oculta o detrás del modal, no bloquea pulsaciones (`PhoneUIController.BlocksWorldInput` bloquea input de juego; `TouchInputManager` previene arrastre de cámara si el toque inició en UI).
- [x] Tienda: encabezado/información anclados, scroll independiente en catálogo; rediseñar contraste (`PhoneUIController.Shop` + `MarketUI`).
- [x] NPC vendedor: corregir clipping y botones tapados por sprites; carta de restaurante con iconos de receta (no placeholders genéricos; retratos V8 conectados).
- [x] Perfil/chat social/recetario/enciclopedia: mejorar jerarquía, tamaño, avatar, estados vacíos, pistas y transiciones (`V8RuntimeSupport.V8IdentityResolver` conecta los 36 retratos en 128/256/512 px sin depender de AssetDatabase).
- [x] Misión fijada: HUD contextual sólo cuando existe una fijada; mostrar historia, requisitos, progreso y botones; fijación manual voluntaria sin auto-selección al desanclar o cobrar.

## P2 — Sistemas y profundidad
- [x] Reequilibrar espera comensal, tiempo receta, tiempo día y expiración: ciclo 20 min verificado sin subir espera arbitrariamente.
- [x] Congelar/refrigerar comida terminada: estados Fresh/Chilled/Frozen/Thawing/Reheated/Expired; validación sanitaria y penalizaciones de calidad/tiempo. Integrar con PreservationManager y ambos actores, bloqueando explotación del inventario (`FrozenDish_CannotSkipThawingBeforeReheat` PASS).
- [x] WorkerController: pathfinding con puerta; ninguna transición por pared; recuperación de plato tras abandono cliente, reserva y cancelación de pedidos transaccionales.
- [x] Experimentos/laboratorio: ítems seleccionables visibles, combinación compatible, nombres/cantidades y tutorial completo; estados éxito/fallo e incompatibles deshabilitados (`RecipeExperimentEditModeTests` PASS).
- [x] Noche: variantes visuales de suelos y muros, NPC comerciantes se retiran, iluminación unlit protegida (`DayNightLightingEditModeTests` PASS).
- [x] Frenesí: ícono entra/sale por eventos, locuciones 'Frenesí activado/desactivado', sonidos, sin duplicación.
- [x] Audio diegético: horno, microondas, frío, etc. en AudioSource espacial con distancias, randomización y límites de voces.
- [x] Conversaciones: diálogo ambiental entre grupos sentados, solo/pareja, cooldown y prioridad del pedido, respetando idiosincrasia NPC y sin bloquear servicio (`V8FullCatalogAndMemoryTests` PASS).

## Pruebas y criterio de aceptación
1. EditMode: sin errores de compilación, Quest rewards idempotentes, clock 20 min, Save migrations, RecipeMastery correcta, IDs ingredientes consistentes y estados preservación. (**PASSED — 143/143 tests** en `Logs/crossaudit_wave1_focal_after_fixes.txt`).
2. PlayMode: sin excepciones Unity; validación integral de Canvas y GameData (**PASSED — 0 errores** en `Reports/IntegrationVerificationReport.txt`).
3. Capturas comparativas y UI Guard: `TouchInputManager` y `UIInputFocusGuard` protegen controles táctiles y atajos. Regla de oro visual (texto oscuro #2E1F14 / #18120D) aplicada.
4. Audio y narrativa: V8 runtime support conectado para los 36 retratos y perfiles completos.
5. Save: compatibilidad con campos legacy y persistencia atómica de `pinnedQuestID`.
6. Validación Android: **NOT_RUN** (dispositivo físico no conectado en entorno local automatizado; no se fabrican resultados).

---

## Certificación Protocolo Maestro V2 — 28-10-2026

### QA-INTEGRAL-V2-001 — Estabilización y Validación Integral de Sistemas
- Estado final: **CORREGIDO Y VERIFICADO (143/143 TESTS PASS)**.
- Motor: Unity 6000.6.2f1 (Batchmode, `-licensingIpc LicenseClient-seba5`, ExitCode 0).
- Archivos modificados y auditados:
  - `Assets/_Projet/Scripts/UI/MarketUI.cs`: Textos oscuros en pestañas, nombres y precios (`new Color(0.18f, 0.12f, 0.08f)`).
  - `Assets/_Projet/Scripts/UI/PhoneUIController.cs`: Integración de `V8IdentityResolver` en avatares de contactos, `phoneTabText` en tono marrón oscuro, toast en crema claro con texto oscuro, listado de 9 comerciantes locales y resolución de avatar en `ShowProfile()`.
  - `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`: Retrato del remitente en 36px y cabecera de detalle conectados a `V8IdentityResolver`.
  - `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs`: Retrato contextual con fallback a `V8IdentityResolver`.
  - `Assets/_Projet/Scripts/UI/VendorUI.cs`: Corrección de campos `npcID`/`npcName` y enlace a retratos V8.
  - `Assets/_Projet/Scripts/Characters/PlayerController.cs`: Bloqueo de movimiento cuando `PhoneUIController.Instance.BlocksWorldInput` es activo o hay un `InputField` con foco.
  - `Assets/_Projet/Scripts/Input/TouchInputManager.cs`: Salvaguarda `touchStartedOnUI` para evitar arrastre de cámara si el toque comenzó sobre elementos interactivos.
  - `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`: Soporte extendido para `TMP_InputField`.
  - `Assets/_Projet/Scripts/Managers/QuestManager.cs`: Desacoplamiento mediante `using VillaDelChef.UI;` y método `OpenQuestJournal()`.
  - `Assets/_Projet/Scripts/Narrative/V8/V8RuntimeSupport.cs`: Normalización de identificadores y carga en runtime de retratos sin dependencia de AssetDatabase.
  - Metadatos `.meta` generados para todos los iconos de personajes (`CharacterIcons` en 128, 256 y 512 px) y perfiles V8.
- Resultados de Pruebas:
  - Suite de Validación de Datos de Juego (`GameDataValidator`): **PASS (0 errores)**.
  - Suite de Validación de Interfaces (`AllInterfacesVerification`): **PASS (0 errores)**.
  - Master Runner Batch (`CrossAuditWave1FocalLauncher.RunNow`): **143/143 PASS (100%)**, 0 fallos, 0 errores de compilación C#.
  - Evidencias: `Logs/crossaudit_wave1_focal_after_fixes.txt` y `Reports/IntegrationVerificationReport.txt`.

