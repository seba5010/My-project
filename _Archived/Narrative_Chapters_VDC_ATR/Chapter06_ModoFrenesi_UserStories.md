# Historias de Usuario - VDC-ATR-006: Capítulo 06 - Modo Frenesí
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 06 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `frenzyActivations = save.frenzyActivations ?? 0`
- ✅ `totalFrenzyDurationMinutes = save.totalFrenzyDurationMinutes ?? 0f`
- ✅ `goldDuringFrenzy = save.goldDuringFrenzy ?? 0`
- ✅ `ch06Unlocked = save.ch06Unlocked ?? false`
- ✅ `frenzyHistory = save.frenzyHistory ?? new List<FrenzyHistorial>()`
- ✅ Suscripción a: `OnFrenzyModeChanged`, `OnGoldChanged`
- ✅ Debug log: `"[Chapter06_ModoFrenesi] Capítulo 6 inicializado"`

## Historia 2: Activar Modo Frenesí
**Título:** Como jugador, puedo activar el modo frenesí  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnFrenzyModeChanged(bool isActive, float remainingTime)` se dispara
- ✅ `isFrenzyActive = true`
- ✅ `frenzyActivations++`
- ✅ Nueva entrada `FrenzyHistorial` creada con: fecha, duración=0, oro=0, pedidos=0, exitosa=false
- ✅ Historial limitado a las últimas 20 activaciones (`RemoveAt(0)` cuando Count > 20)

## Historia 3: Desactivar Modo Frenesí
**Título:** Como jugador, el modo frenesí se desactiva correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `isFrenzyActive = false` cuando `isActive == false`
- ✅ `lastHist.duracionMinutos = remainingTime / 60f` actualizado
- ✅ `lastHist.exitosa = lastHist.oroGanado > 0` determinado
- ✅ `CheckCH06Progress()` se llama tras la desactivación

## Historia 4: Oro Ganado Durante Frenesí
**Título:** Como jugador, el oro ganado durante frenesí se registra  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnGoldChanged(int newGold)` se dispara al cambiar el oro
- ✅ Si `isFrenzyActive == true` → acumula oro en `lastHist.oroGanado`
- ✅ `goldDuringFrenzy = newGold` actualizado
- ✅ `CheckCH06Progress()` se llama tras el cambio

## Historia 5: Estructura del Historial de Frenesí
**Título:** Como sistema, el historial de frenesí registra datos completos  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `FrenzyHistorial` es clase serializable con: `fechaActivacion`, `duracionMinutos`, `oroGanado`, `pedidosServidosDuranteFrenzy`, `exitosa`
- ✅ `fechaActivacion = DateTime.Now.ToString("HH:mm:ss")`
- ✅ `exitosa = oroGanado > 0` al finalizar

## Historia 6: Registrar Pedido Durante Frenesí
**Título:** Como jugador, los pedidos durante frenesí quedan contabilizados  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `RegisterFrenzyOrder(CustomerSO, RecipeSO)` método público disponible
- ✅ Si `isFrenzyActive && frenzyHistory.Count > 0` → `lastHist.pedidosServidosDuranteFrenzy++`

## Historia 7: Desbloqueo del Capítulo 06
**Título:** Como jugador, sé cuándo el Capítulo 06 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH06Progress()` evalúa `frenzyActivations >= 1`
- ✅ `ch06Unlocked = true` en la primera activación de frenesí
- ✅ Save completo actualizado: `frenzyActivations`, `totalFrenzyDurationMinutes`, `goldDuringFrenzy`, `ch06Unlocked`, `frenzyHistory`
- ✅ `ChapterUnlockedEvents.Trigger("CH06", "Modo Frenesí")` se dispara
- ✅ Debug log: `"[Chapter06_ModoFrenesi] CH06 desbloqueado: Modo frenesí activado por primera vez"`

## Historia 8: Progreso Ponderado CH06
**Título:** Como jugador, el progreso CH06 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor 0-100
- ✅ 40% proporcional a `frenzyActivations` (max a 1 activación)
- ✅ 30% proporcional a `totalFrenzyDurationMinutes` (max a 35 minutos)
- ✅ 30% proporcional a `goldDuringFrenzy` (max a 100 oro)
- ✅ `Mathf.Clamp(currentPoints, 0, 100)` aplicado

## Historia 9: Obtener Historial de Frenesí
**Título:** Como jugador, puedo consultar el historial de activaciones de frenesí  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `GetFrenzyHistory()` retorna `List<FrenzyHistorial>` completa

## Historia 10: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada restaura el historial de frenesí  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `frenzyHistory = save.frenzyHistory ?? new List<FrenzyHistorial>()`
- ✅ Sin crash si SaveManager es null (operador `?.`)

## Historia 11: Limpieza de Eventos
**Título:** Como sistema, los eventos se desuscriben en OnDestroy  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `OnFrenzyModeChanged`, `OnGoldChanged`
- ✅ Sin memory leaks de eventos
- ✅ `Chapter06Events` estático con `TriggerCH06Unlocked()` disponible

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 06 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación C# sin errores en `Chapter06_ModoFrenesi.cs`
- ✅ Clase `FrenzyHistorial` correctamente serializable con `[Serializable]`
- ✅ No hay referencias faltantes a namespaces `VillaDelChef.*`

---
*Verificado contra código fuente real de `Chapter06_ModoFrenesi.cs`*