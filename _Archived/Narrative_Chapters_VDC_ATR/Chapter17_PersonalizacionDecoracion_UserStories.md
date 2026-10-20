# Historias de Usuario - VDC-ATR-017: Capítulo 17 - Personalización y Decoración
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo 17
**Título:** Como jugador, el capítulo 17 se inicializa correctamente y restaura decoraciones  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `totalElementosDecoracion = save.totalElementosDecoracion ?? 0`
- ✅ `elementosPorCategoria = save.elementosPorCategoria ?? new Dictionary<string, int>()`
- ✅ `categoriasDecoracion = save.categoriasDecoracion ?? new List<string>()`
- ✅ `historialElementos = save.historialElementos ?? new List<HistorialElemento>()`
- ✅ `ch17Unlocked = save.ch17Unlocked ?? false`
- ✅ Si las categorías están vacías, ejecuta `CategoriasPorDefecto()`
- ✅ Debug log: `"[Chapter17_PersonalizacionDecoracion] Capítulo 17 inicializado"`

## Historia 2: Categorías de Mobiliario y Decoración
**Título:** Como diseñador y jugador, dispongo de 8 categorías temáticas de ambientación  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `CategoriasPorDefecto()` define: "Mesas", "Sillas", "Iluminación", "Pisos", "Paredes", "Accesorios", "Plantas", "Arte"
- ✅ Diccionario `elementosPorCategoria` lleva conteo separado por cada categoría

## Historia 3: Colocación de Elementos de Decoración
**Título:** Como jugador, puedo colocar muebles y adornos en el restaurante y registrar su posición  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `ColocarElementoDecoracion(string nombreElemento, string categoria, Vector3 posicion, Quaternion rotacion)`
- ✅ `totalElementosDecoracion++` incrementa el total
- ✅ `elementosPorCategoria[categoria]++` incrementa la categoría correspondiente
- ✅ Crea entrada `HistorialElemento` con `elementoID`, `nombreElemento`, `categoria`, `fechaColocacion`, `posicion` y `rotacion`
- ✅ Historial limitado a 50 elementos (`RemoveAt(0)` si excede)
- ✅ Persiste `totalElementosDecoracion`, `elementosPorCategoria` e `historialElementos` en save
- ✅ Llama a `CheckCH17Progress()`

## Historia 4: Desbloqueo del Capítulo 17
**Título:** Como jugador, sé cuándo el Capítulo 17 se desbloquea  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH17Progress()` evalúa condición: `totalElementosDecoracion >= totalElementosMeta && !ch17Unlocked` (meta: 25 elementos)
- ✅ Al cumplirse: `ch17Unlocked = true`
- ✅ Guarda `ch17Unlocked = true` en el save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH17", "Personalización y Decoración")`
- ✅ Debug log: `"[Chapter17_PersonalizacionDecoracion] CH17 desbloqueado: 25 elementos de decoración colocados"`

## Historia 5: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el porcentaje de avance refleja elementos, diversidad de categorías e historial  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Elementos colocados (50% ponderado): `50f * totalElementosDecoracion / totalElementosMeta` (máx 50% a 25 elementos)
- ✅ Categorías utilizadas (30% ponderado): `30f * elementosPorCategoria.Count / categoriasDecoracion.Count`
- ✅ Historial de colocaciones (20% ponderado): `20f * historialElementos.Count / 50f`

## Historia 6: Arquitectura y Compatibilidad
**Título:** Como desarrollador, el capítulo es compatible con SaveManager y la cuadrícula  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `HistorialElemento` serializable en JSON
- ✅ `CampaignContract campaignContract` asignable desde Inspector
- ✅ Compatible con `GridManager` y `BuildManager`

---
*Verificado contra código fuente real de `Chapter17_PersonalizacionDecoracion.cs`*