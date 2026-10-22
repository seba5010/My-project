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
- [x] Compilación C# con 0 errores y 0 warnings (`Assembly-CSharp` y Editor).
- [x] Ejecución de suite EditMode completa (366/366 pruebas aprobadas).
- [ ] Corrección de la serialización de diccionarios en `SaveData.cs` (`ISerializationCallbackReceiver`).
- [ ] Verificación de prueba unitaria de roundtrip JSON en persistencia.

### Puerta G1: Jugabilidad Principal (Primer Servicio Completo)
- [ ] Verificación de ciclo completo de cliente: Llegada → Mesa → Pedido → Cocina → Entrega → Cobro → Limpieza.
- [ ] Comprobación de consumo exacto de ingredientes en despensa.
- [ ] Cierre de turno y cálculo balanceado de ganancias en pesos chilenos.
- [ ] Guardado automático y recarga conservando estado íntegro del restaurante.

### Puerta G2: Integración de Sistemas del Mundo
- [ ] Reloj unificado (`WorldClockManager`) controlando apertura/cierre de ferias, iluminación y teléfono.
- [ ] Tienda del teléfono con carrito multilínea, selector de cantidad y entregas sin errores.
- [ ] Diálogos y misiones de comerciantes de Vicuña en tono sobrio y natural.
- [ ] Iluminación URP 2D cálida y sin opacamiento de objetos de cocina.

### Puerta G3: Optimización, Build Android y QA E2E
- [ ] Configuración canónica de PlayerSettings (ID: `com.seba5010.villadelchef`, v1.0.0).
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
