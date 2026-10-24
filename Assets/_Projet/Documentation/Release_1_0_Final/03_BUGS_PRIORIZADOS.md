# 03 — Registro de Bugs y Defectos Priorizados: Villa del Chef 1.0

**Fecha**: 24 de Octubre de 2026  
**Línea Base HEAD**: `8e5dd7ff46d29bca17b0143a8b6cd72ecfc3a7f3`  

---

## 1. Defectos Prioridad P0 (Críticos para Release)

### BUG-P0-01: Pérdida de Métricas de Identidad en Guardado (`RestaurantIdentityEvaluator.cs`)
- **Severidad**: Crítica (Pérdida de datos / Persistencia incompleta)
- **Causa**: `IdentityProfile.metrics` utiliza `Dictionary<string, float>`, el cual no es serializado por `JsonUtility.ToJson`. Tras guardar y recargar, el diccionario queda vacío.
- **Solución Requerida**: Implementar `ISerializationCallbackReceiver` en `IdentityProfile` con una lista auxiliar de estructuras serializables (`SerializedDictStringFloatEntry`). Incorporar validación en `SaveDictionarySerializationTests.cs`.
- **Estado Inicial**: DEFECTUOSO

---

### BUG-P0-02: Excepción por Modificación de Colección Activa en Cooldowns (`MiracleManager.cs`)
- **Severidad**: Crítica (Riesgo de Crash Runtime / Excepción no controlada)
- **Causa**: En `MiracleManager.Update()`, el bucle `foreach (var kvp in miracleCooldowns)` modifica directamente los valores de `miracleCooldowns` en cada frame, lo que invalida el enumerador e induce `InvalidOperationException`.
- **Solución Requerida**: Extraer previamente las claves activas (`var keys = new List<string>(miracleCooldowns.Keys);`) antes de actualizar los tiempos o iterar de forma no destructiva.
- **Estado Inicial**: DEFECTUOSO

---

### BUG-P0-03: Multiplicadores de Milagros Desconectados del Gameplay (`MiracleManager.cs`)
- **Severidad**: Crítica (Mecánica fantasma / Desconexión sistémica)
- **Causa**: `MiracleManager.GetActiveMultiplier()` existe pero ningún sistema consumidor del juego (`CookingStation`, `EconomyManager`, `ProgressionManager`, `PhoneShopService`) lo consulta. Los milagros no ejercen efecto real en la cocina, economía o experiencia.
- **Solución Requerida**: Integrar de forma segura la consulta de multiplicadores en `CookingStation.cs` (`cookspeed`), `EconomyManager.cs` (`gold`), `ProgressionManager.cs` (`xp`) y `PhoneShopService.cs` (`ingredientcost`).
- **Estado Inicial**: NO_INTEGRADO

---

### BUG-P0-04: Falta de Perfil de Compilación Release en Windows (`BuildWindows.cs`)
- **Severidad**: Crítica (Entrega y Certificación 1.0)
- **Causa**: `BuildWindows.cs` solo implementa `BuildOptions.Development`. No existe un método de compilación de Release (`BuildOptions.None`) sin banderas de depuración para distribución final en PC.
- **Solución Requerida**: Incorporar `BuildRelease()` con `BuildOptions.None`, directorio de salida limpio `Builds/Windows/VillaDelChef_Release/`, verificación de `BuildSummary` y reporte formal.
- **Estado Inicial**: PARCIAL

---

### BUG-P0-05: Homonimia Ambigua de `CustomRadioManager` (`Phone` vs `Narrative`)
- **Severidad**: Alta (Riesgo de colisión de tipos / Ambigüedad)
- **Causa**: Coexisten dos clases con idéntico nombre: `VillaDelChef.Phone.CustomRadioManager` (música local) y `VillaDelChef.Narrative.CustomRadioManager` (noticias de Radio Elqui).
- **Solución Requerida**: Desambiguar las referencias con cualificación explícita de namespace y documentar el rol de cada gestor.
- **Estado Inicial**: PARCIAL

---

### BUG-P0-06: Verificación E2E del Servicio de Restaurante y Golden Path
- **Severidad**: Crítica (Jugabilidad integral)
- **Causa**: Se requiere evidencia ejecutable del ciclo completo: Llegada comensal → Mesa → Pedido → Cocina → Entrega plato → Consumo → Cobro → Liberación de mesa → Guardado y recarga.
- **Solución Requerida**: Ejecutar suite automatizada de integración y simulación de comensales.
- **Estado Inicial**: PENDIENTE_PRUEBA

---

## 2. Elementos Formalmente Excluidos de Esta Operación

| Elemento | Código de Registro | Justificación y Regla |
| :--- | :--- | :--- |
| **Arte y Animación de Personajes** | `EXCLUIDO_PERSONAJES_PENDIENTE_USUARIO` | El usuario se encuentra interviniendo manualmente personajes. Queda estrictamente prohibido modificar spritesheets, frames, controllers o `CharacterSO`. |
| **Pivotes del Chef (Protocolos 5.2 / 5.3)** | `EXCLUIDO_PERSONAJES_PENDIENTE_USUARIO` | Fallos históricos de alineación visual del chef bajo exclusión de arte. |
| **Build y Configuración Android** | `EXCLUIDO_ANDROID` | El alcance 1.0 se enfoca exclusivamente en la certificación de Windows PC. Android se reserva para fase posterior. |
