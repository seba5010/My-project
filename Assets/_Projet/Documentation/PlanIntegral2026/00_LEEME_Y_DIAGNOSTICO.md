# VILLA DEL CHEF — PUNTO DE PARTIDA, AUDITORÍA Y REGLAS DE LECTURA
**Fecha de corte:** 16 de octubre de 2026. **Tipo de entrega:** planificación, no parche ejecutado.
**Repositorio observado:** `seba5010/My-project` (privado), `main` SHA `499c87b676c56843599fd007056c62cbcaeec37f`, `feature/gravitas-full-integration` SHA `de255cf0b5614dcf4e7b7a544733eb291064c966` (6 commits por delante de main en la comparación observada).
**Estado de evidencia:** revisión de metadatos, árbol, archivos C# y documentación por conector GitHub. No se abrió el Editor Unity, no se ejecutó APK, no se hizo reproducción visual Game View, no se modificó ni subió código o documentación al repositorio.

## Objetivo
Convertir una colección extensa de ideas, documentación, código parcialmente validado, incidentes y propuestas en un proceso de desarrollo trazable que llegue a un juego terminado. La condición de éxito no es «el agente lo documentó», sino «el usuario puede instalar el juego y completar el recorrido previsto sin bloqueos, con pruebas y evidencia de aceptación».

## Fuentes revisadas y precedencia propuesta
1. **Instrucciones expresas y recientes del propietario**: alcances, apariencia, prohibición de cambios destructivos y autorización antes de commit/push.
2. **Investigacion_Vicuna_Unificada_2026(3).docx**, revisión del 16/10/2026: cocina/restaurante primero, una cuadra frente a plaza y abastecimiento vecino; mundo abierto después. Esta edición corrige reconstrucciones antiguas y diferencia hechos de propuestas.
3. **Villa_del_Chef_GDD_Actualizado(2).docx** y **Villa_del_Chef_GDD(6).docx**: visión, loops, progresión, economía, estaciones, personajes, diálogos, eventos, QA, nuevas ideas.
4. **Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1(6).docx**: diseño técnico, flujo de escenas, programación y metodología.
5. **AGENTS.md del usuario y del repositorio**: reglas técnicas vigentes, condicionadas por conflictos con instrucciones más recientes.
6. **Código de la rama feature**: evidencia de existencia de componentes, no de corrección funcional final.
7. **ROADMAP.md, AI_SESSION_LOG.md, PROJECT_ALIGNMENT.md, MATRIZ_TRAZABILIDAD_GRAVITAS.md, KNOWN_ISSUES.md**: historial de afirmaciones y reportes; requieren contraste con ejecución y pruebas reproducibles.

## Diagnóstico de estado: lo observado y lo que falta demostrar
| Componente | Evidencia física en la rama feature | Estado responsable a reportar | Cierre requerido |
|---|---|---|---|
| Escenas y entrada | `00_Boot`, `01_MainMenu`, `03_Prologue`, `02_Restaurant` | Presente, pendiente E2E | Nueva partida, continuar, salir, recargar sin perder identidad |
| Cocina | `CookingStation.cs`, `CookStationUI.cs`, `RecipeManager.cs`, fases culinarias y estaciones | Presente, falta QA visual contextual | Cocinar, enfriar/recalentar si aplica, recoger, entregar, cobrar; UI aprobada por usuario |
| Restaurante | `Table.cs`, `CustomerPartyController.cs`, `DeliveryCounter.cs`, `WorkerController.cs` | Presente, pendiente estrés de estados | Sin pedidos huérfanos, dobles cobros, bloqueo de mesas o clientes |
| Comercio | `VendorController.cs`, `VendorBuilding.cs`, `VendorUI.cs` | Presente, pendiente comprobación de cuadra | Proveedores a los lados, stock, dinero, rutas accesibles |
| Economía | `ChileanCurrency.cs`, `EconomyManager.cs`, `InventoryManager.cs` | Presente, requiere auditoría de nomenclatura y transacciones | Cero gemas/tickets como moneda jugable; pagos idempotentes |
| Maestría | `RecipeMasteryManager.cs`: umbrales [0,3,8,15,25,40] | Implementación localizada | Hito de 40 servicios y ficha real a 150: fijar regla y probar |
| Horarios y frenesí | `WorldClockManager.cs`, `FrenzyManager.cs`, `FrenzyUI.cs` | Presente, integración visual no demostrada | Demandas, efectos, pausas, reanudaciones y límites |
| Personajes | `CharacterSO`, `CharacterAppearanceController`, pipeline, Friends | Presente, QA por personaje ineludible | Identidad exacta y animación validada sin cortes ni copias |
| Guardado | `SaveData.cs`, `SaveManager.cs` | Presente, riesgos de migración | Reinicio/caída/backup y cargas de versiones anteriores |
| Mapa Vicuña | Escena `02_Restaurant`, herramientas de generación y assets | Diseño contradictorio aún | Una cuadra contemporánea, sin cocina dentro de la plaza |
| Calidad automática | `AmbientCharacterSystemTest.cs`, `QAValidationSuiteR01R13.cs`, `QAMasteryProgressionSuite.cs` | Suites existentes; no ejecutadas en esta revisión | Ejecutar tras último cambio, logs y SHA asociados |
| Android | Proyecto Unity / documentación de móvil | No ejecutado en esta revisión | APK real, interacción táctil, rendimiento, pausa/reanudar |

### Hallazgos que requieren corrección documental
- `AGENTS.md` presenta un enlace a `sebastian123431/villa-del-chef` distinto del repositorio actualmente proporcionado. No asumir que es el remoto vigente sin comprobarlo.
- Algunas líneas de `AGENTS.md` todavía citan gemas y `OnGemsChanged`; el GDD expresamente descarta gemas, tickets y barra de energía.
- `AGENTS.md` apartado 4.8 exige adoquines y prohíbe asfalto moderno genérico; la investigación unificada señala que Vicuña en 2026 debe representarse según fuentes por sector y deja atrás una reconstrucción exclusivamente colonial.
- Las reglas de PPU difieren dentro del mismo `AGENTS.md` (16, 32, 100). No normalizar masivamente: calibrar cada familia y documentar resoluciones de sprite y altura efectiva. La altura de 1,20 unidades aparece en bitácoras recientes: tratarla como decisión reportada, verificarla en Game View.
- El documento de regalo culinario asocia la ficha imprimible a 150 preparaciones, mientras el administrador de maestría llega a 5★ al acumular 40 servicios exitosos. Son dos hitos diferentes que deben tener mensajes separados o revisarse explícitamente.
- `ROADMAP.md` de la rama feature reportaba en la sección 7.UI.F **53/59 tests de ambientación aprobados** y QA visual pendiente en una auditoría registrada. No elevar a «todo validado» sin una ejecución nueva con reporte actualizado.
- Los GDD contienen capítulos agregados con números repetidos y mezclan propuestas futuras con declaraciones de implementación. Requieren índice canónico con IDs estables.
- La arquitectura histórica dice «top-down», pero la especificación visual reciente pide isométrica 2.5D: debemos mantener la navegación de grilla y traducir el render/orden de capas, no cambiar los datos arbitrariamente.

## Definición honesta de estados
`PROPUESTA`: idea del diseño, no aprobada. `CONFIRMADO`: decisión expresamente establecida. `EN_CÓDIGO`: archivos existen, no significa correcto. `STATIC_PASS`: compilación/test estático con salida adjunta. `PLAYMODE_PASS`: escena ejecutada con video y caso exitoso. `DEVICE_PASS`: build Android/iOS ejecutado en dispositivo. `APROBADO_VISUAL`: revisión de pantallazo/video por el propietario. `DONE`: aceptación, pruebas posteriores al último cambio y trazabilidad completa.

## Primer hito práctico que recomiendo
**Vertical Slice 01 — «El primer servicio de Vicuña»**. En una misma instalación: seleccionar personaje; elegir vestuario completo; comenzar en una cocina inicial; abrir local; recibir grupo; consultar ingredientes; comprar a Bruno o proveedor vecino; preparar receta por fase; emplatar; trasladar; cobrar; limpiar; cerrar; guardar; cargar sin reiniciar progreso. Luego reproducir el circuito en Android y mostrar capturas del menú de cocina para aprobación. El slice contiene una historia sencilla, pero prueba toda la cadena de negocio.

## Política de seguridad del trabajo
No eliminar ni sobreescribir sprites existentes, escenas, docs, assets originales o GUIDs. No ejecutar generadores globales sobre assets existentes sin previsualización aprobada. No push/commit hasta revisión visual y autorización expresa del propietario, conforme a AGENTS.md adjunto. Trabajar en rama separada y conservar cambios reversibles. Las propuestas nuevas se marcan en documentos como «PROPUESTA — pendiente de aprobación».


## Anexos de continuación incluidos en esta entrega
- `10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md`: cuaderno narrativo de ficción, 7 arcos completos de comerciantes, ayudantes y clientes, escenas, variantes y contratos de misión. **PROPUESTA** pendiente de canon.
- `11_SPRINT_DE_ARRANQUE_PASO_A_PASO.md`: instrucción operativa para Sprint 0–5 con alcance, pruebas y entregables para que los agentes sepan qué ejecutar primero.
- El `VILLA_DEL_CHEF_PLAN_MAESTRO_2026.docx` integra los anexos; los Markdown se conservan editables para automatización.
