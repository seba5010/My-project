# Historias de Usuario - VDC-ATR-022: Capítulo 22 - Sistema de Clientes Avanzado
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 22
**Título:** Como jugador, el capítulo 22 se inicializa correctamente y restaura los tipos de clientes  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalClientesAtendidos = save.totalClientesAtendidos ?? 0`
- ✅ `clientesPorPersonalidad = save.clientesPorPersonalidad ?? new Dictionary<string, int>()`
- ✅ `historialClientes = save.historialClientes ?? new List<HistorialCliente>()`
- ✅ `tiposPersonalidad = save.tiposPersonalidad ?? new List<string>()`
- ✅ `ch22Unlocked = save.ch22Unlocked ?? false`
- ✅ Si la lista de personalidades está vacía, inicializa las 5 canónicas
- ✅ Debug log: `"[Chapter22_SistemaClientesAvanzado] Capítulo 22 inicializado"`

## Historia 2: Personalidades y Arquetipos de Comensales
**Título:** Como jugador, los comensales pertenecen a arquetipos psicológicos variados  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ 5 tipos por defecto: "Impaciente", "Normal", "Exigente", "VIP", "Frecuente"
- ✅ `clientesPorPersonalidad` cuenta de forma segregada las atenciones por tipo de comensal

## Historia 3: Registro de Atención y Satisfacción
**Título:** Como jugador, atender clientes registra métricas detalladas de satisfacción y propinas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `RegistrarClienteAtendido(string nombreID, string personalidad, int satisfaccion, int propina)`
- ✅ `totalClientesAtendidos++`
- ✅ Incrementa `clientesPorPersonalidad[personalidad]++`
- ✅ Crea entrada `HistorialCliente` con `clienteID`, `personalidad`, `satisfaccion` (1-5), `propina`
- ✅ Historial limitado a 100 clientes (`RemoveAt(0)` si excede)
- ✅ Persiste en save y llama a `CheckCH22Progress()`

## Historia 4: Integración con Clientes Habituales (RegularCustomerService)
**Título:** Como jugador, las atenciones impactan la memoria y preferencia de clientes habituales  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `SincronizarConClienteHabitual(string clienteID, string recipeID, int satisfaccion)`
- ✅ Conecta con `RegularCustomerService` e invoca `RecordVisit()`
- ✅ Permite que los clientes recuerden visitas previas y diálogos específicos

## Historia 5: Desbloqueo del Capítulo 22
**Título:** Como jugador, sé cuándo el Capítulo 22 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH22Progress()` evalúa condición: `totalClientesAtendidos >= clientesMeta && !ch22Unlocked` (meta: 100)
- ✅ Al cumplirse: `ch22Unlocked = true`
- ✅ Guarda `ch22Unlocked = true`, `totalClientesAtendidos`, `clientesPorPersonalidad` e `historialClientes` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH22", "Sistema de Clientes Avanzado")`
- ✅ Debug log: `"[Chapter22_SistemaClientesAvanzado] CH22 desbloqueado: 100 clientes atendidos"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja clientes atendidos, diversidad de tipos y satisfacción  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Clientes atendidos (50% ponderado): `50f * totalClientesAtendidos / clientesMeta` (máx 50% a 100 clientes)
- ✅ Tipos de personalidad (30% ponderado): porcentaje de arquetipos atendidos respecto a los 5
- ✅ Satisfacción promedio (20% ponderado): promedio de satisfacción (1-5) escalado a 20 puntos

---
*Verificado contra código fuente real de `Chapter22_SistemaClientesAvanzado.cs`*