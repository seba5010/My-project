# Historias de Usuario - VDC-ATR-005: Capítulo 05 - Memoria de Servicios
> ✅ = Implementado en código | ⬜ = Pendiente de implementación
> **NOTA:** El `.md` original describía Modo Frenesí — ese es CH06. CH05 es Memoria de Servicios.

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 05 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalPlatosServidos = save.totalPlatosServidos ?? 0`
- ✅ `recetasMaestria5Estrellas = save.recetasMaestria5Estrellas ?? 0`
- ✅ `clientesUnicosAtendidos = save.clientesUnicosAtendidos ?? 0`
- ✅ `ch05Unlocked = save.ch05Unlocked ?? false`
- ✅ `historialServicios = save.historialServicios ?? new List<ServicioHistorial>()`
- ✅ `ultimoDiaRegistro = save.ultimoDiaRegistro ?? 0`
- ✅ Suscripción a: `OnCustomerServed`, `OnRecipeMasteryUpgraded`
- ✅ Debug log: `"[Chapter05_MemoriaServicios] Capítulo 5 inicializado"`

## Historia 2: Registrar Servicio al Cliente
**Título:** Como jugador, cada cliente servido queda registrado en el historial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnCustomerServed(CustomerSO, RecipeSO)` se dispara al servir un cliente
- ✅ Si `recipe != null` → `totalPlatosServidos++`
- ✅ `RegistrarServicio(customer, recipe)` crea una entrada `ServicioHistorial`
- ✅ Historial limitado a los últimos 100 servicios (`RemoveAt(0)` cuando Count > 100)
- ✅ `CheckCH05Progress()` se llama tras cada servicio

## Historia 3: Estructura del Historial de Servicios
**Título:** Como jugador, el historial de servicios tiene datos completos  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `ServicioHistorial` es clase serializable con: `fecha`, `recetaID`, `clienteID`, `monedasGanadas`, `satisfaccionCliente`, `fueFrenzy`
- ✅ `fecha = DateTime.Now.ToString("dd/MM/yyyy")`
- ✅ `recetaID = recipe?.recipeID ?? "desconocida"`
- ✅ `clienteID = customer?.characterID ?? "desconocido"`
- ✅ `monedasGanadas = CalcularMonedasGanadas(recipe)`: base 50 + 10 por ingrediente requerido
- ✅ `satisfaccionCliente = 3` (valor por defecto — pendiente conexión con feedback real)
- ✅ `fueFrenzy = IsCurrentlyInFrenzy()` (retorna false en v1)

## Historia 4: Maestría 5 Estrellas
**Título:** Como jugador, las recetas con maestría 5★ se rastrean  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckMaestria5Estrella(recipe)` se llama tras cada cliente servido
- ✅ `recetasMaestria5Estrellas++` (simulado en v1, pendiente conexión con RecipeMasteryManager)
- ✅ `RegisterMaestria5Estrella(string recipeID)` método público disponible
- ✅ Límite suave de 20 recetas (`recetasMaestria5Estrellas < 20` antes de incrementar)

## Historia 5: Desbloqueo del Capítulo 05
**Título:** Como jugador, sé cuándo el Capítulo 05 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH05Progress()` evalúa `totalPlatosServidos >= 50`
- ✅ `ch05Unlocked = true` cuando se cumple la condición
- ✅ Save completo actualizado: `totalPlatosServidos`, `recetasMaestria5Estrellas`, `clientesUnicosAtendidos`, `ch05Unlocked`, `historialServicios`
- ✅ `ChapterUnlockedEvents.Trigger("CH05", "Memoria de Servicios")` se dispara
- ✅ Debug log: `"[Chapter05_MemoriaServicios] CH05 desbloqueado: 50 platos servidos"`

## Historia 6: Guardar Historial Automáticamente
**Título:** Como sistema, el historial se guarda tras cada servicio  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `RegistrarServicio()` actualiza el save automáticamente tras cada entrada
- ✅ `save.ultimoDiaRegistro = System.DateTime.Now.Day` actualizado tras cada servicio
- ✅ `save.historialServicios` actualizado con la lista completa

## Historia 7: Progreso Ponderado CH05
**Título:** Como jugador, el progreso CH05 se calcula correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor 0-100
- ✅ 40% proporcional a `totalPlatosServidos` (max a 50 platos)
- ✅ 30% proporcional a `recetasMaestria5Estrellas` (max a 20 recetas)
- ✅ 30% proporcional a `clientesUnicosAtendidos` (max a 25 clientes)
- ✅ `Mathf.Clamp(currentPoints, 0, 100)` aplicado

## Historia 8: Obtener Historial
**Título:** Como jugador, puedo consultar el historial de servicios  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `GetHistorialServicios()` retorna `List<ServicioHistorial>` completa
- ✅ Configurable: `diaReinicioMemoria = 30` (cada 30 días de juego)
- ✅ `ultimoDiaRegistro` tracking del último día registrado

## Historia 9: Modo Frenesí Integrado (Referencia)
**Título:** Como sistema, el historial registra si un servicio fue durante frenesí  
**Prioridad:** Baja  
**Criterios de Aceptación:**
- ✅ `fueFrenzy = IsCurrentlyInFrenzy()` registrado en cada servicio
- ⬜ `IsCurrentlyInFrenzy()` retorna `false` hardcodeado — pendiente consultar `FrenzyManager.Instance`

## Historia 10: Sin NullReference
**Título:** Como sistema, no hay crashes por referencias nulas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `SaveManager.Instance?.CurrentSave` con operador `?.`
- ✅ `recipe?.recipeID ?? "desconocida"` protegido
- ✅ `customer?.characterID ?? "desconocido"` protegido
- ✅ Si `recipe == null` en `OnCustomerServed` → retorna sin procesar

## Historia 11: Limpieza de Eventos
**Título:** Como sistema, los eventos se desuscriben en OnDestroy  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `OnCustomerServed`, `OnRecipeMasteryUpgraded`
- ✅ Sin memory leaks de eventos
- ✅ `Chapter05Events` estático con `TriggerCH05Unlocked()` disponible

## Historia 12: Build y Compilación
**Título:** Como desarrollador, el capítulo 05 compila sin errores  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Compilación C# sin errores en `Chapter05_MemoriaServicios.cs`
- ✅ Clase `ServicioHistorial` correctamente serializable con `[Serializable]`
- ✅ No hay referencias faltantes a namespaces `VillaDelChef.*`

---
*Verificado contra código fuente real de `Chapter05_MemoriaServicios.cs`*