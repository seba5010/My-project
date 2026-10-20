# Historias de Usuario - VDC-ATR-021: Capítulo 21 - Integración con Economía CLP
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización e Integración con EconomyManager
**Título:** Como jugador, el capítulo 21 se inicializa enlazado a la economía oficial en CLP  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` busca o valida `EconomyManager` existente en la escena
- ✅ `currentCoins = economyManager.Coins` (moneda en CLP por diseño)
- ✅ No crea sistemas paralelos de economía; centraliza en `EconomyManager`
- ✅ Llama a `CheckCH21Progress()`
- ✅ Debug log: `"[Chapter21_SistemaEconomía] Capítulo 21 inicializado con EconomyManager: {currentCoins} CLP"`

## Historia 2: Registro de Transacciones en Pesos Chilenos (CLP)
**Título:** Como jugador, las transacciones del restaurante se acreditan en CLP  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `AgregarTransaccionCLP(int cantidadCLP, string tipo, string descripcion)`
- ✅ Llama a `economyManager.AddCoins(cantidadCLP)`
- ✅ Log de trazabilidad con total actualizado
- ✅ Llama a `CheckCH21Progress()`

## Historia 3: Formateo Monetario Chileno Consistente
**Título:** Como jugador, veo todos los valores formateados con estándar chileno ($ o CLP)  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `FormatearCLP(int cantidad)` utiliza `ChileanCurrency.Format(cantidad)` (ej. "$1.500")
- ✅ `FormatearCLPCompacto(int cantidad)` utiliza `ChileanCurrency.FormatCompact(cantidad)` (ej. "1.5K CLP")
- ✅ Asegura consistencia visual en todas las interfaces de mercado y menú

## Historia 4: Desbloqueo del Capítulo 21
**Título:** Como jugador, sé cuándo el Capítulo 21 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH21Progress()` evalúa condición: `economyManager != null && economyManager.Coins >= 50000 && !ch21Unlocked`
- ✅ Al cumplirse: `ch21Unlocked = true`
- ✅ Guarda `ch21Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH21", "Sistema Economía")`
- ✅ Debug log: `"[Chapter21_SistemaEconomía] CH21 desbloqueado: 50,000 CLP alcanzados"`

## Historia 5: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja el oro acumulado hacia la meta de 50.000 CLP  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Monedas actuales: `100f * economyManager.Coins / 50000f` clampeado 0-100

## Historia 6: Arquitectura y Compatibilidad
**Título:** Como desarrollador, el capítulo no genera advertencias ni colisiones con la economía global  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CampaignContract campaignContract` público con `[Tooltip]`
- ✅ `EconomyManager economyManager` opcional con auto-resolución en runtime
- ✅ Compatible con `MarketUI` y `SaveData`

---
*Verificado contra código fuente real de `Chapter21_SistemaEconomía.cs`*