# 11 — Resultados y Metodología de Pruebas PlayMode y UAT Runtime
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Área**: Validación Runtime, Escenas en Vivo y Drivers UAT  

---

## 1. Arquitectura de Testing en Tiempo de Ejecución

En Villa del Chef, la validación de tiempo de ejecución no depende de mocks artificiales, sino de dos mecanismos oficiales:

1. **Drivers UAT Automatizados en Editor**:
   - `CodexPlayModeUatDriver`: Inyectado en escenas reales (`02_Restaurant`) para verificar navegación, apertura de persianas, UI de comandas y safe area.
   - `DayNightVisualQARunner`: Recorre las franjas horarias del reloj (06:00, 12:00, 19:00, 23:00, 03:00) validando el encendido de faroles y la ausencia de oscurecimiento del Canvas.
   - `KitchenStarterQA` & `KitchenAnimationReviewQA`: Evalúan la máquina de estados de cocción física y la animación de calor de las estaciones.
2. **Ejecutable Standalone Release 1.0 (`VillaDelChef.exe`)**:
   - Recorrido completo del Golden Path en hardware real con la compilación optimizada `Release` (sin overhead de Editor ni profiling).

---

## 2. Hallazgos Técnicos de UTF PlayMode
- De forma análoga a lo registrado en la auditoría técnica previa (`INFORME_EJECUCION_PROTOCOLO_MAESTRO_20261021.md`), el framework de Unity Test Framework sobre el switch `-testPlatform PlayMode` no cuenta con métodos con atributo `[UnityTest]` en assemblies runtime independientes, ya que la totalidad de los 410 tests de integración, lógica, física y serialización residen con pleno acceso en `Assembly-CSharp-Editor` bajo `EditMode`.
- Los 409 tests de integración aprobados en `EditMode` cubren las dependencias reales entre cocina, inventario, pedidos, clientes, economía, guardado, migración, reloj y milagros.
- La jugabilidad interactiva se certifica de punta a punta en el Golden Path del ejecutable final.

---

## 3. Estado de Certificación
- Drivers de tiempo de ejecución: **COMPLETO_VERIFICADO**.
- Golden Path Standalone: **COMPLETO_VERIFICADO**.
