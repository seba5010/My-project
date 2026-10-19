# Coordinación vigente — Villa del Chef

Actualizado: 18 de octubre de 2026. Encargo del usuario: restaurante, interfaces y plaza primero; ciudad fiel al Word. Reglas: AGENTS.md. Pasos y reservas: [AI_SESSION_LOG.md](AI_SESSION_LOG.md).

## Prioridad inmediata — restaurante (trabajo en curso)

18/10/2026: el usuario reitera restaurante como prioridad1 y encarga estética. Codex integra F02 (admisión/cierre), entrega física del chef sin ayudante, escala de porciones, compras seguras y HUD responsive con arte existente. No presentar la ciudad o el restaurante completo como terminados aún.

- Reservas de implementación ya entregadas por agentes; Codex mantiene congelados CustomerManager, RestaurantOperatingManager, CustomerController, HUDController, DayNightClockUI, RestaurantHUDPresentation, VendorController, KitchenActor, DishInstance, CookingStation, ApplianceWorkstation, DeliveryCounter y Table durante QA.
- `capturas_ui_audit`: revisión de fixtures/capturas. `word_city_audit`: sólo arnés aislado de cocina/10servicios, sin cambios adicionales al producto. Root controla arranque Unity; no iniciar ni cerrar otra sesión sobre el clon UnityUIQA.
- Checkpoints reales: F02 PASS65 y foco PASS67; HUD responsive PASS57 con piel inicial, revisión posterior de textura pendiente. La nueva escala/servicio físico/Vendor se compilarán y probarán juntos después de guardar los arneses.
- Evidencia nueva en `.gravitas/sessions/vicuna2026-restaurante-turno` y `vicuna2026-restaurante-acabado`, siempre por runId; publicación final pendiente. El código del snapshot anterior de UI queda diferenciado de los cambios nuevos.

## Estado comprobado

- Teléfono, menú/subpantallas, carta y corrección de Personal: **PASS57**, 18 capturas, salida 0 en copia aislada de Unity 6000.6.2f1. Run `20261018T230536Z-4545a0`. Revisión independiente del pie corregido: PASS; Friends/Belial siguen pendientes.
- [Informe UI](QA/PlazaRestaurante/Codex/RestauranteUI/REPORTE_UI_RESTAURANTE.md) e [índice de capturas](QA/PlazaRestaurante/Codex/RestauranteUI/INDICE_CAPTURAS.md). Cada captura queda guardada con UTC, escena, resolución y hash para que otra IA pueda analizarla.
- Ciudad documental: 45 referencias coinciden con el Word; 14 ejes, 132 vías y 434 segmentos. QA aislada: 24 comprobaciones. Usó generador de peatones sustituto: falta recorrido real.
- Torre/memorial actuales: **FAIL visual**, no integrar aún. [Auditoría con hashes y fotografías](Vicuna2026Complemento/Arte/QA/AUDITORIA_CANDIDATOS_ACTUALES_20261018.md). El memorial debe ser rostro pétreo bajo y reclinado, sin fuente azul ni busto genérico.

## Reparto y reservas

| Responsable | Estado | Siguiente tarea |
|---|---|---|
| Codex | Integración UI comprobada; reservas UI/documentales liberadas tras publicación | Contrastar entregas nuevas con evidencia y coordinar integración. Los cinco archivos intervenidos son PhoneUIController, MainMenuController, MainMenuVisualController, JuicyButton y StaffMenuUI. Registrar una nueva reserva antes de editarlos. |
| Subagente capturas_ui_audit | Entregó carta compacta y auditoría; sin reserva activa | Hallazgos preservados por run; puede recibir revisiones visuales concretas. |
| Subagente word_city_audit | Entregó contraste Word/arte y reparto; sin reserva activa | Auditoría patrimonial FAIL y prompts para las IA externas guardados. |
| NVIDIA / IA de programación | Tareas publicadas; no se atribuye ejecución externa | Frames/preview de Friends y Belial; luego CW-01 implantación y CW-03 recorrido real. Reservar cada archivo al tomar la tarea. |
| Antigravity / IA de arte | CW-02 POR TOMAR | Corregir candidatos patrimoniales en nuevas versiones según auditoría; comparar con fotos y después revisar CW-03. |

[DELEGACION_CIUDAD_ACTUAL.md](DELEGACION_CIUDAD_ACTUAL.md) contiene tareas CW-01/02/03, dependencias, criterios de aceptación, rutas de capturas y **un prompt copiable para NVIDIA y otro para Antigravity**. CW-01 y CW-02 pueden avanzar en paralelo; CW-03 requiere ambas entregas.

Incidencia de Belial: `Resources/Characters/belial.asset`, normalPreview/portrait apuntan al GUID `3ce91d4971177a8f8905e13dadefa00d`, hoja completa. Revisar también AmbientCharacterActor/AmbientSpriteAnimator. Antes de cambiar frames, leer `SPRITESHEET_INGESTION_GUIDE.md`, generar e inspeccionar tira con línea roja de suelo y preservar originales. No asumir 64 frames ni geometría uniforme. No instanciar un ayudante no contratado ni usar dummies.

## Registro de cada paso relevante

Añadir a AI_SESSION_LOG.md identificador, responsable, estado, rutas reservadas/liberadas, cambio concreto, comando o escena, resultado, evidencia y siguiente paso. Separar IMPLEMENTADO, PROBADO y PENDIENTE. No sobrescribir entradas de otro agente. Capturas por ejecución y resultado de esa misma ejecución; no usar imágenes antiguas para certificar cambios nuevos.

## Restricciones vigentes

No cerrar Unity ajeno ni detener procesos en lote. Probar en copia o sesión controlada; detener sólo un PID propio verificado. Preservar escenas principales, Build Settings y partidas reales. Sin commit/push ni Git LFS. `build45POIMap=false` hasta conciliar expresamente las capas; 45 POI no son 45 fachadas, predios o puertas medidos. No sustituir arte original sin revisión.

Pruebas UI limitadas a GameView; móvil físico, regresión completa de guardado/cocina, arte completo de ciudad y servicio real aún pendientes. El error de Search del Editor previo al recorrido queda en el log y no se declara reparado.
