# Historias de Usuario - VDC-ATR-004: Capítulo 04 - Helper Friend
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 04 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `helperOrdersServed = save.helperOrdersServed ?? 0`
- ✅ `helperServiceTime = save.helperServiceTime ?? 0f`
- ✅ `helperContracted = save.helperContracted ?? false`
- ✅ `ch04Unlocked = save.ch04Unlocked ?? false`
- ✅ `helperHistory = save.helperHistory ?? new List<string>()`
- ✅ `currentHelperSkills = (HelperSkills)(save.helperSkillsIndex ?? 0)`
- ✅ Suscripción a: `OnMerchantHired`, `OnOrderServed`, `OnGameMinuteChanged`
- ✅ Debug log: `"[Chapter04_HelperFriend] Capítulo 4 inicializado"`

## Historia 2: Contratar Ayudante
**Título:** Como jugador, puedo contratar un helper Friend  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnMerchantHired(CustomerSO merchant)` se dispara al contratar un merchant
- ✅ `helperContracted = true`
- ✅ `helperHistory.Add(merchant.characterID)`
- ✅ `UpdateHelperSkills(merchant)` asigna habilidades por `characterID`
- ✅ Save actualizado: `helperContracted`, `helperHistory`, `helperSkillsIndex`
- ✅ `CheckCH04Progress()` se llama tras la contratación
- ✅ `HireHelper(string merchantID)` método público disponible como alternativa

## Historia 3: Habilidades del Ayudante
**Título:** Como jugador, las habilidades del helper se asignan según el personaje  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Enum `HelperSkills`: `None, Cooking, Serving, Cleaning, All`
- ✅ `elena`/`andres` → `HelperSkills.Cooking`
- ✅ `conny`/`tomás` → `HelperSkills.Serving`
- ✅ `alex`/`bruno` → `HelperSkills.Cleaning`
- ✅ Si no hay match de characterID → `HelperSkills.All` (por defecto)
- ✅ `currentHelperSkills` serializable y guardable como índice entero

## Historia 4: Ayudante Sirve Pedidos
**Título:** Como jugador, el helper sirve pedidos y acumula experiencia  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnOrderServed(CustomerSO, bool wasHelper)` se dispara al servir un pedido
- ✅ Si `wasHelper == true && currentHelper != null` → `helperOrdersServed++`
- ✅ `helperServiceTime += Time.deltaTime / 60f` (conversión a minutos)
- ✅ `CheckCH04Progress()` se llama tras cada pedido del helper

## Historia 5: Tiempo de Servicio por Minuto
**Título:** Como sistema, el tiempo de servicio del helper se acumula por minuto de juego  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnGameMinuteChanged(int minute)` se dispara cada minuto de juego
- ✅ `helperServiceTime += 1f` por cada minuto transcurrido
- ✅ `CheckCH04Progress()` se llama tras cada minuto

## Historia 6: Desbloqueo del Capítulo 04
**Título:** Como jugador, sé cuándo el Capítulo 04 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH04Progress()` evalúa `helperOrdersServed >= 10`
- ✅ `ch04Unlocked = true` cuando se cumple la condición
- ✅ Save actualizado: `helperOrdersServed`, `helperServiceTime`, `ch04Unlocked`, `helperHistory`, `helperSkillsIndex`
- ✅ `ChapterUnlockedEvents.Trigger("CH04", "Helper Friend")` se dispara
- ✅ Debug log: `"[Chapter04_HelperFriend] CH04 desbloqueado: Ayudante sirve 10 pedidos"`

## Historia 7: Cargar Juego Guardado
**Título:** Como jugador, mi partida guardada restaura el estado del helper  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `helperContracted = save.helperContracted ?? false`
- ✅ `helperOrdersServed = save.helperOrdersServed ?? 0`
- ✅ `helperServiceTime = save.helperServiceTime ?? 0f`
- ✅ `helperHistory = save.helperHistory ?? new List<string>()`
- ✅ `currentHelperSkills = (HelperSkills)(save.helperSkillsIndex ?? 0)`
- ✅ Sin crash si SaveManager es null

## Historia 8: Helper Sin Contratar
**Título:** Como sistema, el capítulo funciona aunque no haya helper contratado  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Si `currentHelper == null`, `OnOrderServed` no incrementa nada (condición `wasHelper && currentHelper != null`)
- ✅ `helperContracted` permanece en `false`
- ✅ Ejecución continúa sin NullReferenceException

## Historia 9: Progreso Ponderado CH04
**Título:** Como jugador, el progreso CH04 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor 0-100
- ✅ 20% si `helperContracted == true`
- ✅ 50% proporcional a `helperOrdersServed` (max a 10 pedidos)
- ✅ 30% proporcional a `helperServiceTime` (max a 60 minutos)
- ✅ `Mathf.Clamp(currentPoints, 0, 100)` aplicado

## Historia 10: Referencias Públicas
**Título:** Como desarrollador, las referencias del helper son accesibles  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `GetCurrentHelper()` retorna `GameObject` del helper o null
- ✅ `IsUnlocked()` shorthand disponible
- ✅ `currentHelper` es campo público asignable en Inspector
- ✅ `campaignContract` campo público asignable en Inspector

## Historia 11: Historial de Ayudantes
**Título:** Como jugador, el historial de helpers se mantiene correctamente  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- ✅ `helperHistory.Add(merchant.characterID)` agrega cada helper contratado
- ✅ Si `!helperHistory.Contains(merchantID)` al usar `HireHelper()` — sin duplicados
- ✅ CH04 no tiene límite de historial (el límite a 100 pertenece a CH22)

## Historia 12: Limpieza de Eventos
**Título:** Como sistema, los eventos se desuscriben en OnDestroy  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `OnMerchantHired`, `OnOrderServed`, `OnGameMinuteChanged`
- ✅ Sin memory leaks de eventos
- ✅ `Chapter04Events` estático con `TriggerCH04Unlocked()` disponible

## Historia 13: Build y Compilación
**Título:** Como desarrollador, el capítulo 04 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación C# sin errores en `Chapter04_HelperFriend.cs`
- ✅ No hay referencias faltantes a namespaces `VillaDelChef.*`
- ✅ Enum `HelperSkills` declarado correctamente con `[Serializable]`

---
*Verificado contra código fuente real de `Chapter04_HelperFriend.cs`*