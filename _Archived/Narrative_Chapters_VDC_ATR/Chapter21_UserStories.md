# Historias de Usuario - VDC-ATR-021: Capítulo 21 - Sistema Económico CLP

## Historia 1: Agregar Ingresos (CLP)
**Título:** Como jugador, puedo ganar CLP mediante ventas y transacciones comerciales  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] El método `AgregarTransaccionCLP()` suma la cantidad especificada al EconomyManager
- [ ] El log muestra el ingreso agregado y el total actualizado
- [ ] El progreso del capítulo se verifica después de cada transacción
- [ ] Formato de salida: `"+{cantidad} CLP (Total: {total} CLP)"`

## Historia 2: Comprar Materiales (Descuento de CLP) - *NUEVA*
**Título:** Como jugador, puedo comprar materiales descontando CLP de mi saldo  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] El método `ComprarMaterialesCLP()` verifica si hay suficiente saldo antes de descontar
- [ ] Si hay suficiente CLP, el costo se descuenta y el saldo restante se muestra en el log
- [ ] Si no hay suficiente CLP, se muestra una warning y se retorna `false`
- [ ] El método retorna `true` en éxito, `false` en fallo
- [ ] Formato de éxito: `"Compra de materiales: -{costo} CLP (Queda: {saldo} CLP) - {descripción}"`
- [ ] Formato de warning: `"No suficiente CLP para comprar materiales. Costo: {costo} CLP, Saldo: {saldo} CLP - {descripción}"`

## Historia 3: Verificar Saldo Suficiente
**Título:** Como jugador, puedo saber si tengo CLP suficiente para una compra antes de intentar  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] Se puede consultar el saldo actual via `economyManager.Coins`
- [ ] El sistema evita descuentos negativos (no permite endeudamiento)
- [ ] Caso borde: costo = 0 maneja correctamente (transacción exitosa sin cambios)

## Historia 4: Formateo de CLP
**Título:** Como jugador, veo el dinero formateado consistentemente en todo el proyecto  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] El método `FormatearCLP()` usa `ChileanCurrency.Format()` para formateo completo
- [ ] El método `FormatearCLPCompacto()` usa `ChileanCurrency.FormatCompact()` para formato resumido
- [ ] Formato completo: `"$XX pesos"` o `"$XXX (N Lukas)"`
- [ ] Formato compacto: Versión resumida del monto

## Historia 5: Progreso del Capítulo
**Título:** Como jugador, el progreso del Capítulo 21 avanza basado en mis ingresos en CLP  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `GetProgress()` calcula porcentaje ponderado 0-100%
- [ ] 50% del progreso viene del monto en EconomyManager vs meta 50,000 CLP
- [ ] 30% del progreso viene de configuración/otros factores
- [ ] 20% del progreso viene de historial/factores adicionales
- [ ] El resultado se clampea entre 0 y 100
- [ ] El desbloqueo ocurre al alcanzar 50,000 CLP

## Historia 6: Inicialización del Capítulo
**Título:** Como sistema, el Capítulo 21 se inicializa correctamente usando el EconomyManager existente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `Initialize()` busca EconomyManager por referencia o `FindObjectOfType<EconomyManager>()`
- [ ] Si se encuentra, muestra el saldo actual en CLP
- [ ] Si no se encuentra, muestra warning pero no rompe la ejecución
- [ ] Se verifica progreso después de inicializar

## Historia 7: Guardado y Carga
**Título:** Como sistema, el estado económico se guarda y carga correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] `save.ch21Unlocked` se actualiza al alcanzar 50,000 CLP
- [ ] El save manager persiste el estado entre sesiones
- [ ] OnDestroy limpia referencias si es necesario

## Historia 8: Casos Límite y Errores
**Título:** Como sistema, manejo robusto de casos límite y errores  
**Prioridad:** Media  
**Criterios de Aceptación:**
- [ ] EconomyManager nulo no causa crash (muestra warning y continúa)
- [ ] Cantidades negativas en ingresos se manejan (solo agrega, no resta)
- [ ] Cantidad cero en compra es caso borde manejado
- [ ] Debug logs apropiados en cada escenario

## Historia 9: Integración con Patrones Existentes
**Título:** Como capítulo, sigo el patrón universal de los otros 29 capítulos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Tiene reference `CampaignContract campaignContract`
- [ ] Tiene método `Initialize()` patrón
- [ ] Tiene `CheckCH21Progress()` verificación
- [ ] Tiene `GetProgress()` cálculo ponderado
- [ ] Tiene evento `ChapterUnlockedEvents.Trigger()` en desbloqueo
- [ ] Tiene `OnDestroy()` cleanup
- [ ] Ubicación: `Assets/_Projet/Scripts/Narrative/Chapter21_SistemaEconomía.cs`

## Historia 10: Validación Cruzada
**Título:** Como desarrollador, aseguro consistencia con la economía del proyecto  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- [ ] Usa `EconomyManager.Coins` (ya en CLP por diseño)
- [ ] Usa `ChileanCurrency.Format()` para consistencia
- [ ] No tiene contadores paralelos de oro/gemas
- [ ] Build pasa con 0 errores de compilación
- [ ] Coherente con capítulos 01-30

---

# Resumen de Cobertura

| Área | Historia | Estatus |
|------|----------|---------|
| Ingresos | H1 | ✅ Implementado |
| Gastos/Compras | H2 | ✅ Agregado recientemente |
| Verificación de saldo | H3 | ✅ Considerado |
| Formateo | H4 | ✅ Usa ChileanCurrency |
| Progreso | H5 | ✅ Implementado |
| Inicialización | H6 | ✅ Implementado |
| Guardado | H7 | ✅ Implementado |
| Errores | H8 | ✅ Considerado |
| Patrones | H9 | ✅ Verificado |
| Validación | H10 | ✅ Pendiente build |

Todas las áreas "black and white" (bordes y casos límite) están cubiertas por estas historias de usuario, asegurando que el sistema económico del Capítulo 21 sea robusto y consistente con el resto del proyecto.