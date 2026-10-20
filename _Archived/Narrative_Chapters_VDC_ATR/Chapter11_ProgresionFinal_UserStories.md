# Historias de Usuario - VDC-ATR-011: Capítulo 11 - Progresión Final
> ✅ = Implementado en código | ⬜ = Pendiente de implementación

## Historia 1: Inicialización del Capítulo
**Título:** Como jugador, el capítulo 11 se inicializa correctamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `Initialize()` carga estado desde `SaveManager.Instance?.CurrentSave`
- ✅ `nivelActual = save.nivelActual ?? 1`
- ✅ `experienciaActual = save.experienciaActual ?? 0`
- ✅ `experienciaSiguienteNivel = save.experienciaSiguienteNivel ?? 100`
- ✅ `totalNivelesCompletados = save.totalNivelesCompletados ?? 0`
- ✅ `totalPlatosCampaña = save.totalPlatosCampaña ?? 0`
- ✅ `campañaCompletada = save.campañaCompletada ?? false`
- ✅ `hitosDesbloqueados = save.hitosDesbloqueados ?? new List<string>()`
- ✅ Suscripción a eventos: `GameEvents.OnExperienceGained`, `GameEvents.OnLevelUp`
- ✅ Debug log: `"[Chapter11_ProgresionFinal] Capítulo 11 inicializado"`

## Historia 2: Ganar Experiencia y Subida de Nivel
**Título:** Como jugador, ganar experiencia acumula XP y sube de nivel automáticamente  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnExperienceGained(int cantidad)` suma a `experienciaActual`
- ✅ `CheckSubirNivel()` evalúa en bucle mientras `experienciaActual >= experienciaSiguienteNivel` y no alcance nivel máximo (50)
- ✅ `SubirDeNivel()` incrementa `nivelActual++`, resta el umbral y recalcula la siguiente meta
- ✅ `totalNivelesCompletados++` incrementa
- ✅ Registra hito: si `!hitosDesbloqueados.Contains("Nivel " + nivelActual)`, lo agrega
- ✅ Actualiza campos correspondientes en `SaveManager.Instance?.CurrentSave`
- ✅ Llama a `CheckCH11Progress()`

## Historia 3: Curva de Experiencia Progresiva
**Título:** Como diseñador, la experiencia requerida escala de forma predecible  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `CalcularExperienciaSiguiente(int nivelActual)` implementa fórmula `100 + (nivelActual - 1) * 15`
- ✅ Provee una progresión suave y justa en los primeros niveles
- ✅ `bonificacionExperienciaNivel = 50` configurable en Inspector
- ✅ `nivelMaximoCampaña = 50` tope de nivel

## Historia 4: Registro de Platos de Campaña
**Título:** Como jugador, cada plato preparado en la cocina cuenta para el progreso de campaña  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `OnPlatoPreparado(RecipeSO recipe, int cantidad)` público para integración
- ✅ Protección contra null: `if (recipe == null) return`
- ✅ `totalPlatosCampaña += cantidad`
- ✅ Guarda `totalPlatosCampaña` en save
- ✅ Llama a `CheckCH11Progress()`

## Historia 5: Desbloqueo y Conclusión de Campaña CH11
**Título:** Como jugador, alcanzar el nivel 25 desbloquea la progresión final de la campaña  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `CheckCH11Progress()` evalúa condición: `nivelActual >= 25 && !campañaCompletada`
- ✅ Al cumplirse: `campañaCompletada = true`
- ✅ Guarda `campañaCompletada = true`, `totalNivelesCompletados` e `hitosDesbloqueados` en save
- ✅ Dispara evento: `ChapterUnlockedEvents.Trigger("CH11", "Progresión Final")`
- ✅ Debug log: `"[Chapter11_ProgresionFinal] Campaña marcada como completada al alcanzar nivel 25"`

## Historia 6: Progreso Ponderado del Capítulo (0-100)
**Título:** Como jugador, el progreso del capítulo refleja nivel, XP y platos preparados  
**Prioridad:** Alta  
**Criterios de Aceptación:**
- ✅ `GetProgress()` retorna valor entre 0 y 100
- ✅ Nivel actual (40% ponderado): `40f * nivelActual / nivelMaximoCampaña` (máx 40% a nivel 50)
- ✅ Experiencia actual (30% ponderado): `30f * experienciaActual / experienciaSiguienteNivel`
- ✅ Platos de campaña (30% ponderado): `30f * totalPlatosCampaña / 500f` (máx 30% a 500 platos)

## Historia 7: Limpieza de Eventos en OnDestroy
**Título:** Como sistema, los eventos de progresión se desuscriben limpiamente  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ `OnDestroy()` desuscribe `GameEvents.OnExperienceGained -= OnExperienceGained`
- ✅ `OnDestroy()` desuscribe `GameEvents.OnLevelUp -= OnLevelUp`
- ✅ Sin fugas de memoria

## Historia 8: Eventos Estáticos y Arquitectura
**Título:** Como desarrollador, el capítulo provee eventos propios y respeta las convenciones del proyecto  
**Prioridad:** Media  
**Criterios de Aceptación:**
- ✅ Clase estática `Chapter11Events` con `OnCH11Unlocked` y `TriggerCH11Unlocked()`
- ✅ `CampaignContract campaignContract` público con `[Tooltip]`
- ✅ Integración transparente con `ProgressionManager` y `SaveData`

---
*Verificado contra código fuente real de `Chapter11_ProgresionFinal.cs`*