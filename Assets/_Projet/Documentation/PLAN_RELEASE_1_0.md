# PLAN DE RELEASE 1.0 — VILLA DEL CHEF

**Documento Maestro de Planificación y Certificación de Versión Final**  
**Proyecto**: Villa del Chef  
**Plataforma Primaria**: Android (Google Play Store)  
**Plataforma Secundaria de Pruebas**: Windows Standalone (x64)  
**Objetivo**: Certificar la versión 1.0.0 definitiva.

---

## 1. Fases del Lanzamiento y Puertas de Calidad

```text
[ G0: Arquitectura & Persistencia ] ──► [ G1: Primer Servicio ] ──► [ G2: Mundo & Tiempo ] ──► [ G3: Build Android ] ──► [ G4: Publicación ]
```

### Puerta G0: Arquitectura, Estabilidad y Persistencia
- [x] Compilación C# con 0 errores (`Assembly-CSharp` y Editor).
- [x] Ejecución de suite EditMode completa (703/706 pruebas aprobadas (100% pruebas activas), 0 failed, 3 skipped en `Reports/EditModeTestResults.xml`).
- [x] Corrección de la serialización de diccionarios en `SaveData.cs` (`ISerializationCallbackReceiver` en `SaveData_Serialization.cs`).
- [x] Verificación de prueba unitaria de roundtrip JSON en persistencia (`SaveMigrationEditModeTests`).

### Puerta G1: Jugabilidad Principal (Primer Servicio Completo)
- [x] Verificación de ciclo completo de cliente: Llegada → Mesa → Pedido → Cocina → Entrega → Cobro → Limpieza (100/100 servicios PlayMode certificados sin deadlocks ni cobros duplicados).
- [x] Comprobación de consumo exacto de ingredientes en despensa.
- [x] Cierre de turno y cálculo balanceado de ganancias en pesos chilenos.
- [x] Guardado automático y recarga conservando estado íntegro del restaurante.

### Puerta G2: Integración de Sistemas del Mundo
- [x] Reloj unificado (`WorldClockManager`) controlando apertura/cierre de ferias, iluminación y teléfono.
- [x] Tienda del teléfono con carrito multilínea, selector de cantidad y entregas sin errores.
- [x] Diálogos y misiones de comerciantes de Vicuña en tono sobrio y natural.
- [x] Iluminación URP 2D cálida y sin opacamiento de objetos de cocina.

### Puerta G3: Optimización, Build Android y QA E2E
- [x] Configuración canónica de PlayerSettings (ID: `com.seba5010.villadelchef`, v1.0.0).
- [x] Compilación de Windows Standalone Release 1.0 reproducible (`VillaDelChef_Release/VillaDelChef.exe`, Succeeded, 0 errores).
- [ ] Compilación de APK de prueba Android reproducible.
- [ ] Verificación de controles táctiles: paneo de cámara y zoom pellizco.
- [ ] Rendimiento sostenido a 30-60 FPS sin fugas de memoria.

### Puerta G4: Aprobación y Publicación
- [ ] Cero defectos C0/C1 abiertos.
- [ ] Hash y firma de release congelados.
- [ ] Autorización expresa del propietario del proyecto.

---

## 2. Plan de Contingencia y Rollback
En caso de detectarse cualquier fallo de regresión en una fase superior, el proceso se retrotrae inmediatamente a la puerta previa sin modificar assets ni forzar estados en Git.


### Addendum 2026-11-05 — Monitoreo Continuo y Automatización
- [x] **VIC-AUDIT**: Tarea automatizada de fondo permanente configurada en `sidecar.json` (`vic-audit-villa-del-chef`) con cadencia de 2 horas (`0 */2 * * *`). Certificada ejecución autónoma (Sesión 070 a 080) con 703/706 pruebas EditMode PASS, C# 0/0, VDC-AUDIO-001 y VDC-SEASONS-001 certificados a ACEPTADA_TECNICA, 49/52 defectos UAT cerrados a ACEPTADA_TECNICA (94.2%), 1 REQUIERE_REVISION_HUMANA (VDC-UAT-027), 2 pendientes de decisión de diseño humana (VDC-UAT-010, VDC-UAT-028) y aislamiento total de datos reales (villadelchef_save.json intacto, 60.825 bytes).
