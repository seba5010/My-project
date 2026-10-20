# Historias de Usuario - VDC-ATR-024: Capítulo 24 - Sistema de Recetas Completo
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 24
**Título:** Como jugador, el capítulo 24 se inicializa correctamente y restaura recetas y categorías  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalRecetasDesbloqueadas = save.totalRecetasDesbloqueadas ?? 0`
- ✅ `recetasPorCategoria = save.recetasPorCategoria ?? new Dictionary<string, int>()`
- ✅ `recetasMetaPorCategoria = save.recetasMetaPorCategoria ?? new Dictionary<string, int>()`
- ✅ `ch24Unlocked = save.ch24Unlocked ?? false`
- ✅ `historialRecetas = save.historialRecetas ?? new List<DatosReceta>()`
- ✅ Si las metas por categoría están vacías, inicializa las 5 categorías canónicas
- ✅ Debug log: `"[Chapter24_RecetasCompleto] Capítulo 24 inicializado"`

## Historia 2: Catálogo de Categorías y Metas Culinarias
**Título:** Como diseñador y jugador, las recetas se distribuyen en categorías equilibradas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ Metas por categoría:
  * "entrada": 20 recetas
  * "plato_fuerte": 40 recetas
  * "postre": 20 recetas
  * "bebida": 15 recetas
  * "combinado": 13 recetas
- ✅ Total meta: 108 recetas auditable

## Historia 3: Desbloqueo de Recetas y Calidad "Estrella Dorada"
**Título:** Como jugador, aprender y dominar recetas actualiza contadores y permite maestría  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `DesbloquearReceta(string nombreReceta, string categoria, int tiempoCoccion, int precioVenta, int ingredientesRequeridos)`
- ✅ `totalRecetasDesbloqueadas++`
- ✅ `recetasPorCategoria[categoria]++`
- ✅ Crea `DatosReceta` con ID único, tiempo, precio, ingredientes y flag `esEstrella`
- ✅ `MarcarRecetaEstrella(string nombreReceta)` otorga distinción de calidad
- ✅ Límite suave de 108 recetas en historial
- ✅ Persiste en save y llama a `CheckCH24Progress()`

## Historia 4: Recetas Festivas Estacionales (Conexión CH15)
**Título:** Como jugador, las estaciones activan recetas festivas exclusivas  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `DesbloquearRecetasEstacionales(string estacion)`
- ✅ Primavera: "rec_ensalada_flores_elqui" (entrada)
- ✅ Verano: "rec_mote_huesillos_verano" (postre)
- ✅ Otoño: "rec_pastel_choclo_cosecha" (plato fuerte)
- ✅ Invierno: "rec_cazuela_pollo_invierno" (plato fuerte)

## Historia 5: Desbloqueo del Capítulo 24
**Título:** Como jugador, sé cuándo el Capítulo 24 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH24Progress()` evalúa condición: `totalRecetasDesbloqueadas >= 50 && !ch24Unlocked` (meta: 50)
- ✅ Al cumplirse: `ch24Unlocked = true`
- ✅ Guarda `ch24Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH24", "Recetas Completo")`
- ✅ Debug log: `"[Chapter24_RecetasCompleto] CH24 desbloqueado: 50 recetas aprendidas"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja recetas aprendidas, categorías y recetas estrella  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Recetas desbloqueadas (50% ponderado): `50f * totalRecetasDesbloqueadas / recetasMetaTotal` (máx 50% a 108)
- ✅ Categorías con recetas (25% ponderado): `25f * recetasPorCategoria.Count / recetasMetaPorCategoria.Count`
- ✅ Recetas estrella (25% ponderado): porcentaje de recetas con calidad estrella dorada

---
*Verificado contra código fuente real de `Chapter24_RecetasCompleto.cs`*