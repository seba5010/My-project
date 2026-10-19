# PROMPT MAESTRO PARA IMPLEMENTAR 40 HISTORIAS DE VILLA DEL CHEF

Lee primero `AGENTS.md`, las últimas entradas de `Assets/_Projet/Documentation/AI_SESSION_LOG.md`, `COORDINACION_ACTUAL.md`, `ROADMAP.md`, los Word GDD/Maestro, `VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md`, `historias_40_datos.json` y `MANIFIESTO_ASSETS_RECETAS_40.json`.

## Objetivo
Integrar gradualmente 40 episodios originales con 40 RecipeSO que ya existen, reutilizando arte y lógica actual, sin declarar implementado nada que no pase pruebas. No crear 40 nuevos RecipeSO ni modificar precios, niveles, tiempos, GUID o ingredientes sin autorización.

## Coordinación y propietarios
- Dirección/Coordinación: revisar dependencias, aprobar contratos, mantener estados y backlog; autoriza solo tareas concretas, no refactor general.
- NVIDIA/Unity: servicios de StoryEpisode, persistencia, progresión, disparadores y escenas, trabajando por archivo reservado.
- Antigravity/arte: revisar solamente presentación narrativa/recetario y comprobar reutilización de los PNG existentes; no editar scripts ni originales.
- Codex/OpenCode/QA: validar referencias, IDs únicos, rutinas de comanda, Save/Load, duplicación de premios, Play Mode, accesibilidad y perf móvil. Ejecutar en copia aislada cuando corresponda.
- Usuario: aprobación narrativa y visual. No atribuirla a la IA.

## Fases estrictas
F0: auditar assets, sus 40 SO, el GUID no resuelto de rec_asado_parrillero y equivalencias de ingredientes; generar resultado.json (PASS, FAIL, BLOQUEADO).
F1: prueba vertical de 3 historias (001,002,003) con comanda/paciencia y diálogo, sin alterar ciclo existente. Demostrar servicio/cobro/abandono.
F2: terminar historias 004–010 y sistema genérico de memoria textual. No duplicar arcos `quest_<id>_01..03`.
F3: implementar 011–020 con proveedor, huerto y preparados, sin teletransportes ni stock gratis.
F4: implementar 021–030 con proveedores y cuentos, sin construir la ciudad extensa.
F5: implementar 031–040, cierres opcionales y epílogo; no forzar completismo para modo libre.
F6: regresión y Android: partida nueva + antigua, móviles portrait/landscape, 10 pedidos idénticos, grupos 2–4, ausencia de estación, orden que caduca, guardado en mid-order, reinicio en mid-cook, cambio de escena, estación ocupada, close-with-customers.

## Reglas de arquitectura
1. Nunca segundo temporizador: leer `CustomerController.currentPatience` y `maxPatience` como única fuente de paciencia.
2. `StoryEpisodeService` propuesto guarda `story_id`/`order_id`/estado/rewardClaimed con versión; evita idempotencia rota y usa eventos existentes.
3. No marcar el episodio por cocinar; esperar pedido correcto completado/pagado.
4. Las misiones son opcionales y no reemplazan al menú normal ni los niveles de RecipeSO.
5. No generar biografías de Friends reales ni atribuir hechos inventados a Gabriela Mistral o a comercios físicos del Vicuña real.
6. Solo reutilizar `RecipeSO.icon`/`finishedDishSprite` y referencias de PNG verificadas. No sobreescribir assets ni GUID `.meta`.
7. Cada tarea exige: ID, archivos tocados, pruebas reproducibles, capturas, log, advertencias, límites, siguiente dependencia y registro append-only.
8. No commit/push ni cerrar Unity ajeno sin autorización expresa. La guía de proyecto tiene prioridad ante contradicciones.

## DoD
Cada episodio debe funcionar desde partida nueva y antigua, con dialogo, pedido real, espera visible, entrega, cobro único, recuerdo/marca persistente, reintento si caduca y captura real. Si faltan dependencias, registrar PENDIENTE y no marcar 100%.
