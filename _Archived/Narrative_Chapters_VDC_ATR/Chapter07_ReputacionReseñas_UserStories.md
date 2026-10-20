# Historias de Usuario - VDC-ATR-007: Capítulo 07 - Reputación Reseñas
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 07 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `reputacionEstrellas = save.reputacionEstrellas ?? 1`
- ✅ `reputacionPuntos = save.reputacionPuntos ?? 0`
- ✅ `totalClientesServidos = save.totalClientesServidos ?? 0`
- ✅ `totalPropinas = save.totalPropinas ?? 0`
- ✅ `ch07Unlocked = save.ch07Unlocked ?? false`
- ✅ `calificacionesCliente = save.calificacionesCliente ?? new List<int>()`
- ✅ Suscripción a: `OnCustomerServed`, `OnTipReceived`
- ✅ Debug log: `"[Chapter07_ReputacionReseñas] Capítulo 7 inicializado"`

## Historia 2: Calcular Satisfacción y Reputación al Servir Cliente
**Título:** Como jugador, cada cliente servido afecta la reputación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnCustomerServed(CustomerSO, RecipeSO)` se dispara al servir
- ✅ Si `customer == null || recipe == null` → retorna sin procesar
- ✅ `totalClientesServidos++`
- ✅ `CalcularSatisfaccionYReputacion(customer, recipe)` calcula satisfacción base = 3
- ✅ Si `recipe.IsComplete` → `satisfaccion += 1`
- ✅ `reputacionPuntos += satisfaccion` acumulado

## Historia 3: Sistema de Estrellas
**Título:** Como jugador, las estrellas de reputación suben con los puntos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `reputacionEstrellas = Mathf.FloorToInt(reputacionPuntos / puntajeSiguienteEstrella)`
- ✅ `puntajeSiguienteEstrella = 100` configurable en Inspector
- ✅ Debug log al subir de estrella: `"Nueva estrella de reputación: N★"`
- ✅ `reputacionEstrellas` inicia en 1

## Historia 4: Propinas
**Título:** Como jugador, las propinas contribuyen a la reputación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnTipReceived(int amount)` suma propina a `totalPropinas`
- ✅ `totalPropinas += amount` actualizado
- ✅ Propina calculada en `CalcularSatisfaccionYReputacion`: base × `factorPropina` × satisfacción
- ✅ `factorPropina = 0.15f` (15%) configurable en Inspector
- ✅ `CheckCH07Progress()` llamado tras recibir propina

## Historia 5: Historial de Calificaciones
**Título:** Como sistema, el historial de calificaciones se mantiene  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `calificacionesCliente.Add(satisfaccion)` tras cada servicio
- ✅ Historial limitado a los últimos 50 registros (`RemoveAt(0)` cuando Count > 50)
- ✅ `RegistrarCalificacion(int)` método público disponible
- ✅ `GetPromedioCalificaciones()` retorna promedio — `3f` si no hay registros

## Historia 6: Desbloqueo del Capítulo 07
**Título:** Como jugador, sé cuándo el Capítulo 07 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH07Progress()` evalúa `reputacionEstrellas >= 3`
- ✅ `ch07Unlocked = true` cuando se cumple la condición
- ✅ Save completo actualizado: `reputacionEstrellas`, `reputacionPuntos`, `totalClientesServidos`, `totalPropinas`, `ch07Unlocked`, `calificacionesCliente`
- ✅ `ChapterUnlockedEvents.Trigger("CH07", "Reputación")` se dispara
- ✅ Debug log: `"[Chapter07_ReputacionReseñas] CH07 desbloqueado: 3★ reputación alcanzada"`

## Historia 7: Progreso Ponderado CH07
**Título:** Como jugador, el progreso CH07 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor 0-100
- ✅ 40% proporcional a `reputacionEstrellas` (max a 3 estrellas)
- ✅ 30% proporcional a `totalClientesServidos` (max a 100 clientes)
- ✅ 30% proporcional a `totalPropinas` (max a 500 propinas)
- ✅ `Mathf.Clamp(currentPoints, 0, 100)` aplicado

## Historia 8: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada restaura la reputación  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `reputacionEstrellas = save.reputacionEstrellas ?? 1`
- ✅ `reputacionPuntos = save.reputacionPuntos ?? 0`
- ✅ `calificacionesCliente = save.calificacionesCliente ?? new List<int>()`
- ✅ Sin crash si SaveManager es null

## Historia 9: Configuraciones en Inspector
**Título:** Como desarrollador, los parámetros de reputación son configurables  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `puntajeSiguienteEstrella = 100` editable en Inspector con `[Tooltip]`
- ✅ `factorPropina = 0.15f` editable en Inspector
- ✅ `campaignContract` asignable en Inspector

## Historia 10: Rangos de Reputación en UI
**Título:** Como jugador, veo los rangos de reputación visualmente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- ⬜ Etiquetas de rango: "Mala" / "Regular" / "Buena" / "Muy Buena" / "Excelente"
- ⬜ Colores diferentes por rango en UI
- ⬜ Notificaciones visuales al recibir reseñas positivas/negativas

## Historia 11: Limpieza de Eventos
**Título:** Como sistema, los eventos se desuscriben en OnDestroy  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `OnCustomerServed`, `OnTipReceived`
- ✅ Sin memory leaks de eventos
- ✅ `Chapter07Events` estático con `TriggerCH07Unlocked()` disponible

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 07 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación C# sin errores en `Chapter07_ReputacionReseñas.cs`
- ✅ No hay referencias faltantes a namespaces `VillaDelChef.*`
- ✅ `Chapter07Events` declarado correctamente dentro del namespace

---
*Verificado contra código fuente real de `Chapter07_ReputacionReseñas.cs`*