# 📋 MASTER — Estado de Historias de Usuario por Capítulo

> **Villa del Chef** | Estado verificado contra el código fuente real de `Assets/_Projet/Scripts/Narrative/Chapters/`
> Última verificación: **2026-10-20**
> 🟡 = Código implementado, integrado en el proyecto principal y **compila** (pendiente de validación en Play Mode) | ⬜ = Pendiente / Fuera de alcance

---

## ⚠️ Aviso de Honestidad de Estado (leer antes que cualquier tabla)

El prototipo archivado en `_Archived/Narrative_Chapters_VDC_ATR/` **NO COMPILABA**. Los 23 archivos `.cs` de capítulos estaban archivados con errores de sintaxis y de API. La verificación del 2026-10-20 consisted en **corregir esos errores, mover el código al proyecto principal y verificar la compilación**.

El estado honesto por capítulo a la fecha de este documento es:

| Marcador | Significado | Estado actual |
|----------|-------------|---------------|
| `COMPILA` | El código existe, está integrado y el ensamblado compila sin errores | ✅ **Es el estado real de los 24 capítulos** |
| `PLAYMODE_PASS` | El capítulo fue validado jugando dentro de una partida (Unity Play Mode) | ❌ **0 de 24 capítulos** |
| `ACEPTADA` | La historia fue revisada y aprobada por el usuario | ❌ **0 de 24 capítulos** |

> **No hay ningún resultado de Play Mode en este documento.** No existen capturas, ni logs de partida, ni sesiones grabadas de los capítulos. Todo lo que sigue describe **código verificado por compilación y lectura**, no comportamiento observado en ejecución.

### Correcciones aplicadas para que el código compilara

Errores reales encontrados en el material archivado y corregidos (categorías, no un listado línea por línea):

| # | Error encontrado | Corrección aplicada |
|---|------------------|---------------------|
| 1 | **83 líneas** con `[Tooltip("...")` / `[Header("...")` sin corchete de cierre | Cierre de atributo corregido en los 23 capítulos |
| 2 | `</return>` malformado en varios métodos | Tag de retorno reescrito a `return` |
| 3 | `<param nombreX">` sin `name=` en la documentación XML | Atributo `name` restituido |
| 4 | `new List<X>;` y `new Dictionary<K,V>;` sin paréntesis de construcción | `new List<X>()` / `new Dictionary<K,V>()` |
| 5 | `[CreateAssetMenu(menu=)]` en lugar de `menuName=` | Atributo corregido a `menuName=` |
| 6 | `using VillaDelChef.Recipes;` (namespace inexistente) | Redirigido a `VillaDelChef.ScriptableObjects` |
| 7 | `VillaDelChef.Customers.CustomerSO` (ubicación incorrecta) | `VillaDelChef.ScriptableObjects.CustomerSO` |
| 8 | `CustomerSO.characterID` | `CustomerSO.customerID` |
| 9 | `RecipeSO.IsComplete` | `RecipeMasteryManager.IsRecipeMastered` |
| 10 | `RecipeSO.baseGoldCost` | `RecipeSO.sellPrice` |
| 11 | Tipo inexistente `IngredientRequirement` | `IngredientSO` |
| 12 | `Random` ambiguo | Desambiguado con `UnityEngine.Random` / `System.Random` explícito |
| 13 | `save.version` | `save.saveVersion` |
| 14 | `RecordVisit` invocado sobre el servicio en vez del perfil | Llamado sobre el perfil de cliente habitual |
| 15 | Llaves desbalanceadas (**+2 en CH13**, **+2 en CH20**) | Bloques re-equilibrados |
| 16 | **14 eventos del bus inexistentes** y **2 con firma incompatible** | Reescritos contra las APIs reales del proyecto |
| 17 | **120 campos de `SaveData` inexistentes** | Creados en `SaveData_Chapters.cs` (partial, campos `nullable`) |
| 18 | `enum TipoLogro` declarado anidado | Extraído al nivel de tipo accesible |
| 19 | `EstaciónActual` declarado anidado | Extraído al nivel de tipo accesible |
| 20 | Nombres de archivo con mojibake (`.cs` con acentos) | Renombrados a ASCII; el duplicado `Chapter21_SistemaEconomía_new.cs` fue **descartado** y quedó `Chapter21_SistemaEconomia.cs` |

---

## Resumen Ejecutivo de Cobertura

| Rango | Capítulos | Historias documentadas | Estado de Verificación | Build C# |
|-------|-----------|------------------------|------------------------|----------|
| **CH01-06** | Primer Fuego → Frenesí | 116 | 🟡 Código implementado e integrado — `COMPILA`, sin Play Mode | 0 errores / 132 advertencias no bloqueantes |
| **CH07-12** | Reputación → Campaña Completa | 67 | 🟡 Código implementado e integrado — `COMPILA`, sin Play Mode | 0 errores / 132 advertencias no bloqueantes |
| **CH13-18** | Misiones → Guardado Avanzado | 49 | 🟡 Código implementado e integrado — `COMPILA`, sin Play Mode | 0 errores / 132 advertencias no bloqueantes |
| **CH19-24** | Tutorial → Recetas Completo | 77 | 🟡 Código implementado e integrado — `COMPILA`, sin Play Mode | 0 errores / 132 advertencias no bloqueantes |
| **TOTAL** | **24 capítulos (23 archivos `.cs`)** | **309** | **`COMPILA` — 0/24 validados en partida** | **0 errores / 132 advertencias** |

> La columna "Historias documentadas" recoge el número de historias descritas en los documentos `Chapter*_UserStories.md` del archivo `_Archived/`. Ese recuento documental **no** equivale a historias validadas: ninguna ha sido probada en Play Mode.

### Verificación de compilación (2026-10-20)

| Ensamblado | Comando | Resultado |
|------------|---------|-----------|
| Runtime | `dotnet build Assembly-CSharp.csproj -t:Rebuild` | **0 errores**, 132 advertencias no bloqueantes |
| Editor | `dotnet build Assembly-CSharp-Editor.csproj -t:Rebuild` | **0 errores**, 0 advertencias propias del proyecto Editor |

Las **132 advertencias** son no bloqueantes y provienen del propio material de los capítulos:
- `CS0618` — uso de API obsoleta.
- `CS0649` — campo serializado nunca asignado.
- `UAC1001` / `UAC1015` — el analizador de serialización de Unity advierte sobre campos `nullable`/diccionario de `SaveData_Chapters.cs` y sobre diccionarios serializados sin `[SerializeField]` en algunos capítulos (los capítulos usan `??` para distinguir "partida vieja sin el dato" de un cero legítimo, de ahí el uso de `nullable`).

---

## Detalle por Capítulo (CH01 — CH24)

> Todas las viñetas de esta sección significan: **comportamiento implementado en el código fuente y compilando**. Ninguna ha sido observada en una partida.
> Ubicación del código: `Assets/_Projet/Scripts/Narrative/Chapters/`. Los documentos `*_UserStories.md` permanecen en `_Archived/Narrative_Chapters_VDC_ATR/`.

### Capítulo 01-02 — Primer Fuego
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter01_02_PrimerFuego.cs` | **Documento:** `_Archived/.../Chapter01_02_PrimerFuego_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 `Initialize()` restaura contadores de clientes y recetas desde `SaveManager`
- 🟡 Al servir 1 cliente → completa CH01 y desbloquea CH02
- 🟡 Al cocinar 1 receta → desbloquea CH02 y dispara `ChapterUnlockedEvents.Trigger("CH02", ...)`
- 🟡 Transición atómica con `GetCombinedProgress()` ponderado 50/50
- 🟡 Cleanup de eventos en `OnDestroy()`

### Capítulo 03 — Ingrediente Faltante
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter03_IngredienteFaltante.cs` | **Documento:** `_Archived/.../Chapter03_IngredienteFaltante_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 5 ingredientes críticos definidos (`choclo`, `viena`, `palta`, `tomate`, `pan`)
- 🟡 Mapeo de proveedores elquinos (`elena_`, `bruno_`, `market_`)
- 🟡 Desbloqueo al interactuar con 3 o más proveedores únicos
- 🟡 Verificación de recetas contra stock en tiempo real

### Capítulo 04 — Helper Friend
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter04_HelperFriend.cs` | **Documento:** `_Archived/.../Chapter04_HelperFriend_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Ayudante contratado proveniente exclusivamente del pool de Friends
- 🟡 Asignación de roles y habilidades (`Cooking`, `Serving`, `Cleaning`, `All`)
- 🟡 Métricas de pedidos servidos por el helper y tiempo de servicio
- 🟡 Desbloqueo al alcanzar 10 pedidos completados por el ayudante

### Capítulo 05 — Memoria de Servicios
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter05_MemoriaServicios.cs` | **Documento:** `_Archived/.../Chapter05_MemoriaServicios_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Registro serializable `ServicioHistorial` con fecha, receta, cliente, monedas y satisfacción
- 🟡 Historial de los últimos 100 servicios sin desbordamiento de memoria
- 🟡 Seguimiento de maestría 5 estrellas en recetas
- 🟡 Desbloqueo al alcanzar 50 platos servidos

### Capítulo 06 — Modo Frenesí
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter06_ModoFrenesi.cs` | **Documento:** `_Archived/.../Chapter06_ModoFrenesi_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Tracking de activaciones de frenesí, duración y oro recaudado durante el bonus
- 🟡 Historial acotado de las últimas 20 activaciones con evaluación de éxito
- 🟡 Suscripción reactiva a `OnFrenzyModeChanged` y `OnGoldChanged`
- 🟡 Desbloqueo al completar la primera activación exitosa

### Capítulo 07 — Reputación y Reseñas
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter07_ReputacionResenas.cs` (antes `Chapter07_ReputacionReseñas.cs` con mojibake) | **Documento:** `_Archived/.../Chapter07_ReputacionReseñas_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Sistema de calificación por estrellas (1 a 5) y reputación general
- 🟡 Registro de satisfacción de clientes al retirarse del local
- 🟡 Generación de reseñas automáticas en el libro de visitas
- 🟡 Desbloqueo al alcanzar el umbral de reputación requerido

### Capítulo 08 — Reseñas Feedback
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter08_ResenasFeedback.cs` (antes `Chapter08_ReseñasFeedback.cs`) | **Documento:** `_Archived/.../Chapter08_ReseñasFeedback_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Feedback categorizado por comida, velocidad de servicio y ambiente
- 🟡 Cálculo en tiempo real de calificación promedio (`GetAverageRating()`)
- 🟡 Desbloqueo al acumular el volumen de reseñas estipulado

### Capítulo 09 — Inventario de Ingredientes
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter09_InventoryIngredientes.cs` | **Documento:** `_Archived/.../Chapter09_InventoryIngredientes_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Carga y persistencia del inventario de insumos en `SaveData`
- 🟡 Alertas de stock crítico para prevenir desabastecimiento en cocina
- 🟡 Descuento automático de ingredientes al cocinar recetas
- 🟡 Desbloqueo al gestionar el catálogo base de ingredientes

### Capítulo 10 — Sistema de Pedidos
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter10_SistemaPedidos.cs` | **Documento:** `_Archived/.../Chapter10_SistemaPedidos_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Encolado y procesamiento de pedidos con límite de cola (`tamanioMaximoCola = 10`)
- 🟡 Cálculo de tiempo de espera y bonificación de propina por rapidez
- 🟡 Historial limitado a los últimos 50 pedidos
- 🟡 Desbloqueo al procesar 30 pedidos exitosos

### Capítulo 11 — Progresión Final
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter11_ProgresionFinal.cs` | **Documento:** `_Archived/.../Chapter11_ProgresionFinal_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Curva de experiencia `100 + (nivel - 1) * 15` hasta nivel 50
- 🟡 Registro de hitos de nivel y platos de campaña
- 🟡 Desbloqueo de campaña completada al alcanzar nivel 25
- 🟡 Progreso ponderado 40% nivel + 30% XP + 30% platos

### Capítulo 12 — Campaña Completa y Fin de Juego
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter12_CampanaCompleta.cs` | **Documento:** `_Archived/.../Chapter12_ConstruccionTycoon_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Integración reactiva con `ChapterUnlockedEvents.OnChapterUnlocked`
- 🟡 Puntuación final ponderada: 40% capítulos (12) + 30% estrellas + 30% reputación real conectada a CH07
- 🟡 Consulta de métricas finales y finales posibles
- 🟡 Desuscripción segura en `OnDestroy()`

### Capítulo 13 — Sistema de Misiones
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter13_SistemaMisiones.cs` | **Documento:** `_Archived/.../Chapter13_SistemaCalidad_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Seguimiento de misiones activas y completadas vía ScriptableObjects `MissionSO`
- 🟡 Recompensas en oro y experiencia persistidas en save
- 🟡 Desbloqueo al completar 10 misiones
- 🟡 Progreso ponderado 50% completadas + 25% activas + 25% avance individual

### Capítulo 14 — Logros y Trofeos
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter14_LogrosTrofeos.cs` | **Documento:** `_Archived/.../Chapter14_UI_Interfaz_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Catálogo de 30 logros temáticos clasificados por `TipoLogro` (enum extraído al nivel de tipo)
- 🟡 Desbloqueo directo y avance incremental automático
- 🟡 Desbloqueo del capítulo al conseguir 15 logros
- 🟡 Progreso ponderado 70% logros desbloqueados + 30% progreso general

### Capítulo 15 — Eventos Estacionales
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter15_EventosEstacionales.cs` | **Documento:** `_Archived/.../Chapter15_EventosEstacionales_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Sincronización con el calendario real en el hemisferio sur (`SincronizarEstacionConFechaReal`)
- 🟡 Eventos por estación: Festival de Flores, Fiesta de Mediodía, Cosecha de Otoño, Festival de Invierno
- 🟡 Recompensas en CLP por evento e historial limitado a 20 entradas
- 🟡 Desbloqueo al activar las 4 estaciones

### Capítulo 16 — Mini-juegos Opcionales
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter16_MiniJuegosOpcionales.cs` | **Documento:** `_Archived/.../Chapter16_MiniJuegosOpcionales_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 4 modalidades: Timing de Fuego, Memoria de Ingredientes, Puzzle de Platos, Cocina Rápida
- 🟡 Soporte para QTE táctil (`EjecutarQTECocinaTactil`) con distinción de calidad "Estrella Dorada"
- 🟡 Desbloqueo al ganar 10 mini-juegos
- 🟡 Progreso ponderado 60% ganados + 25% jugados + 15% tasa de éxito

### Capítulo 17 — Personalización y Decoración
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter17_PersonalizacionDecoracion.cs` | **Documento:** `_Archived/.../Chapter17_PersonalizacionDecoracion_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 8 categorías temáticas: Mesas, Sillas, Iluminación, Pisos, Paredes, Accesorios, Plantas, Arte
- 🟡 Colocación y desocupación con registro de coordenadas y rotación
- 🟡 Desbloqueo al colocar 25 elementos de decoración
- 🟡 Progreso ponderado 50% elementos + 30% categorías + 20% historial

### Capítulo 18 — Guardado Avanzado y Backup
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter18_GuardadoAvanzado.cs` | **Documento:** `_Archived/.../Chapter18_GuardadoAvanzado_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Gestión de ranuras 1 a 3 con validación de rangos e historial de guardados
- 🟡 Migración integrada de versiones de guardado anteriores hacia la v11 (`MigrarVersionGuardadoSiEsNecesario`)
- 🟡 Desbloqueo al registrar 5 partidas guardadas
- 🟡 Soporte para compresión y respaldo

### Capítulo 19 — Tutorial Onboarding
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter19_TutorialOnboarding.cs` | **Documento:** `_Archived/.../Chapter19_TutorialOnboarding_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Flujo guiado de 10 pasos con tipos de interacción (`Click`, `Arrastre`, `Esperar`, `Ninguno`)
- 🟡 Avance automático paso a paso y registro de tutorial completado
- 🟡 Desbloqueo al completar el tutorial de iniciación
- 🟡 Progreso ponderado 50% tutorial + 50% pasos individuales

### Capítulo 20 — Sistema de Construcción Mejorado
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter20_ConstruccionMejorada.cs` | **Documento:** `_Archived/.../Chapter20_ConstruccionMejorada_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Validación estricta de ocupación sobre cuadrícula 10x10 (100 casillas)
- 🟡 Colocación, desocupación y rotación lógica 2D (0°, 90°, 180°, 270°)
- 🟡 Desbloqueo al colocar 15 muebles exitosamente
- 🟡 Progreso ponderado 50% muebles + 30% ocupación + 20% tasa de éxito

### Capítulo 21 — Integración con Economía CLP
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter21_SistemaEconomia.cs` (el duplicado archivado `Chapter21_SistemaEconomía_new.cs` fue descartado) | **Documento:** `_Archived/.../Chapter21_SistemaEconomía_UserStories.md` y `Chapter21_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Enlace directo con `EconomyManager.Coins` sin crear monedas paralelas
- 🟡 Formateo monetario chileno consistente con `ChileanCurrency` (estándar "$1.500" y compacto)
- 🟡 Desbloqueo al acumular 50.000 CLP en el restaurante
- 🟡 Progreso directo hacia la meta económica

### Capítulo 22 — Sistema de Clientes Avanzado
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter22_SistemaClientesAvanzado.cs` | **Documento:** `_Archived/.../Chapter22_SistemaClientesAvanzado_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 5 arquetipos de clientes: Impaciente, Normal, Exigente, VIP, Frecuente
- 🟡 Integración de memoria con `RegularCustomerService` (`SincronizarConClienteHabitual`)
- 🟡 Métricas de satisfacción (1 a 5) y propinas persistidas en historial
- 🟡 Desbloqueo al atender 100 clientes

### Capítulo 23 — Sistema de Audio Completo
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter23_AudioCompleto.cs` | **Documento:** `_Archived/.../Chapter23_AudioCompleto_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Playlist ambiental cozy con 5 pistas y rotación automática
- 🟡 Integración directa con `AudioManager.Instance` y control independiente de volúmenes (música y SFX)
- 🟡 Desbloqueo al reproducir 20 pistas de música y 50 efectos sonoros
- 🟡 Progreso ponderado 50% música + 50% SFX

### Capítulo 24 — Sistema de Recetas Completo
> **Archivo:** `Assets/_Projet/Scripts/Narrative/Chapters/Chapter24_RecetasCompleto.cs` | **Documento:** `_Archived/.../Chapter24_RecetasCompleto_UserStories.md` | **Estado:** `COMPILA` (sin Play Mode)
- 🟡 Catálogo de 108 recetas auditables distribuidas en 5 categorías (entrada, plato fuerte, postre, bebida, combinado)
- 🟡 Distinción de calidad "Estrella Dorada" (`MarcarRecetaEstrella`)
- 🟡 Desbloqueo de recetas estacionales festivas conectadas con CH15 (`DesbloquearRecetasEstacionales`)
- 🟡 Desbloqueo del capítulo al aprender 50 recetas

---

## Integración al proyecto principal

El material archivado dejó de ser un prototipo aislado: los capítulos viven ahora dentro del proyecto y comparten bus de eventos, contrato de campaña y persistencia con el resto del juego.

### Archivos creados

| Archivo | Rol |
|---------|-----|
| `Assets/_Projet/Scripts/Narrative/Chapters/Chapter*.cs` (23 archivos) | Los 23 capítulos migrados desde `_Archived/`, con nombres de archivo en ASCII |
| `Assets/_Projet/Scripts/Narrative/Chapters/ChaptersInitializer.cs` | Instancia y arranca CH01–CH24 en un único GameObject persistente (`AddComponent` + `Initialize()` por capítulo) |
| `Assets/_Projet/Scripts/Narrative/ChapterGameEvents.cs` | Bus de **21 eventos tipados** (`OnGoldChanged`, `OnCustomerServed`, `OnChapterUnlocked`, `OnChapterProgress`, `OnRecipeMasteryUpgraded`, `OnOrderCompletedWithResult`, `OnReviewSubmitted`, etc.) |
| `Assets/_Projet/Scripts/Narrative/ChapterEventBridge.cs` | Traduce los eventos reales de `Core.GameEvents` al bus narrativo (15 eventos suscritos + desuscripción en `OnDestroy`) |
| `Assets/_Projet/Scripts/Save/SaveData_Chapters.cs` | `partial class SaveData` con **120 campos `nullable`** de campaña y capítulos (v14) |
| `Assets/_Projet/Scripts/Core/Editor/CreateCampaignContractAsset.cs` | Menú `Tools > Villa del Chef > Create Campaign Contract Asset` |

### Archivos modificados

| Archivo | Cambio |
|---------|--------|
| `Assets/_Projet/Scripts/Save/SaveManager.cs` | `CURRENT_SAVE_VERSION = 14` + bloque de **migración v13 → v14** (inicializa estado de campaña y contadores de capítulos) |
| `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` | Nuevo `EnsureCampaignSystem()` invocado desde `SetupMVP()` — **sin el `#if` de prototipo**: instancia `CampaignContractManager`, `ChapterEventBridge` y `ChaptersInitializer` como persistentes e idempotentes |
| `Assets/_Projet/Scripts/Narrative/CampaignContract.cs` | `CampaignContractManager` expone `GetChapterIdForAct(act)`, `IsChapterUnlocked(chapterId)` y `OnStoryCompleted(storyId)` (mapea historia → capítulo canónico y suma progreso al objetivo) |
| `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs` | `Activate()` consulta `CampaignContractManager` y **bloquea el episodio si su capítulo no está desbloqueado**; `Complete()` llama a `OnStoryCompleted()` para **avanzar el objetivo de campaña** |

### Cadena de datos en runtime

```
Core.GameEvents ──► ChapterEventBridge ──► ChapterGameEvents (21 eventos tipados)
                                                       │
                                                       ▼
                            ChaptersInitializer → CH01..CH24 (Initialize + Subscribe)
                                                       │
                                    SaveData (SaveData_Chapters.cs, 120 campos)
                                                       │  SaveManager v14 (migración v13→v14)
                                                       ▼
                                      CampaignContractManager.IsChapterUnlocked()
                                                       ▲
StoryEpisodeService.Activate()  ─────────────────────┘  (bloquea por capítulo)
StoryEpisodeService.Complete() ──► CampaignContractManager.OnStoryCompleted() (avanza objetivo)
```

### Dependencia pendiente en Resources

`Assets/_Projet/Resources/CampaignContracts/` está **creado pero vacío**: el asset `CampaignContracts/Default` todavía no existe. `CampaignContractManager` lo carga por `Resources.Load<CampaignContract>("CampaignContracts/Default")` con fallback a `"CampaignContract"`, y el propio manager llama `InitializeDefaultContract()` si el contrato viene vacío. El asset debe generarse con el menú de editor para que el progreso de capítulos sea persistente.

---

## Qué falta para que sea jugable

Los capítulos **compilan y están integrados**, pero todavía no son jugables de punta a punta. Los pasos que faltan, en orden:

| # | Paso | Detalle | Responsable |
|---|------|---------|-------------|
| 1 | **Abrir Unity** | Abrir el proyecto y dejar que Unity regenere el `Assembly-CSharp` con los 23 archivos nuevos de `Narrative/Chapters/` y sus `.meta` (los `.meta` de los capítulos nuevos aún no están versionados) | Unity Editor |
| 2 | **Crear el asset de campaña** | Menú `Tools > Villa del Chef > Create Campaign Contract Asset` → genera `Resources/CampaignContracts/Default` con los capítulos CH01–CH12 y sus objetivos | Unity Editor |
| 3 | **Abrir la escena de juego** | Cargar `Assets/_Projet/Scenes/02_Restaurant.unity` y verificar que el `RestaurantBootstrap` instancia `CampaignContractManager`, `ChapterEventBridge` y `ChaptersInitializer` sin errores de consola | Unity Editor |
| 4 | **Play Mode — Piloto 1** | Validar en partida **solo los capítulos 001–003** (CH01→CH02→CH03): carga de partida, progreso, desbloqueo, persistencia al salir y volver a entrar | Play Mode |
| 5 | **Capturas 16:9 y 20:9** | Documentar el piloto con capturas en ambas relaciones de aspecto (escritorio 16:9 y móvil 20:9) para verificar que los avisos de progreso no se pisan con la UI existente | Play Mode |
| 6 | **Regresión de comandas y paciencia** | Verificar que la activación de capítulos **no altera** el ciclo de comanda → paciencia → abandono → propina, ni los umbrales 60/30/10 %, ni la Cola de comandas (`OrderBoardService`) | Play Mode |
| 7 | **Regresión de guardado v11 → v14** | Cargar una partida guardada en v11 y confirmar que la migración encadena v12 → v13 → v14 sin pérdida de datos y que los 120 campos nuevos quedan correctamente inicializados (los `nullable` deben quedar en `null`, no en 0) | Play Mode |
| 8 | **Piloto 2 — Bloques A–D** | Solo tras validar el piloto 1, extender la validación a CH04–CH06 (A), CH07–CH12 (B), CH13–CH18 (C) y CH19–CH24 (D) | Play Mode |
| 9 | **Revisión del usuario** | Marcar cada capítulo como `PLAYMODE_PASS` y luego `ACEPTADA` solo con evidencia (capturas + logs) y visto bueno explícito | Usuario |

> Nada de lo anterior se ha ejecutado. Mientras no se completen los pasos 4 a 8, la etiqueta honesta para los 24 capítulos sigue siendo **`COMPILA`**.

---

*Verificación del 2026-10-20: `dotnet build Assembly-CSharp.csproj` → 0 errores (132 advertencias no bloqueantes). `dotnet build Assembly-CSharp-Editor.csproj` → 0 errores, 0 advertencias propias. **0 de 24 capítulos validados en Play Mode. 0 aprobadas por el usuario.***
