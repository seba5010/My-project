# 📋 MASTER — Estado de Historias de Usuario por Capítulo
> **Villa del Chef** | Verificado contra código fuente real de cada `Chapter*.cs` bajo estándar Gravitas  
> Última verificación: 2026-10-20  
> ✅ = Implementado y verificado en el `.cs` | ⬜ = Pendiente / Fuera de alcance

---

## Resumen Ejecutivo de Cobertura

| Rango | Capítulos | Total Historias | Estado de Verificación | Build C# |
|-------|-----------|-----------------|------------------------|----------|
| **CH01-06** | Primer Fuego → Frenesí | 116 | ✅ Verificado contra código | 0 Errores |
| **CH07-12** | Reputación → Campaña Completa | 67 | ✅ Verificado contra código | 0 Errores |
| **CH13-18** | Misiones → Guardado Avanzado | 49 | ✅ Verificado contra código | 0 Errores |
| **CH19-24** | Tutorial → Recetas Completo | 77 | ✅ Verificado contra código | 0 Errores |
| **TOTAL** | **24 capítulos** | **309** | **100% Verificado y Documentado** | **PASS (0 err, 0 warn)** |

---

## Detalle por Capítulo (CH01 — CH24)

### Capítulo 01-02 — Primer Fuego
> **Archivo:** `Chapter01_02_PrimerFuego.cs` | **Documento:** `Chapter01_02_PrimerFuego_UserStories.md`  
- ✅ `Initialize()` restaura contadores de clientes y recetas desde `SaveManager`
- ✅ Al servir 1 cliente → completa CH01 y desbloquea CH02
- ✅ Al cocinar 1 receta → desbloquea CH02 y dispara `ChapterUnlockedEvents.Trigger("CH02", ...)`
- ✅ Transición atómica con `GetCombinedProgress()` ponderado 50/50
- ✅ Cleanup de eventos en `OnDestroy()`

### Capítulo 03 — Ingrediente Faltante
> **Archivo:** `Chapter03_IngredienteFaltante.cs` | **Documento:** `Chapter03_IngredienteFaltante_UserStories.md`  
- ✅ 5 ingredientes críticos definidos (`choclo`, `viena`, `palta`, `tomate`, `pan`)
- ✅ Mapeo de proveedores elquinos (`elena_`, `bruno_`, `market_`)
- ✅ Desbloqueo al interactuar con 3 o más proveedores únicos
- ✅ Verificación de recetas contra stock en tiempo real

### Capítulo 04 — Helper Friend
> **Archivo:** `Chapter04_HelperFriend.cs` | **Documento:** `Chapter04_HelperFriend_UserStories.md`  
- ✅ Ayudante contratado proveniente exclusivamente del pool de Friends
- ✅ Asignación de roles y habilidades (`Cooking`, `Serving`, `Cleaning`, `All`)
- ✅ Métricas de pedidos servidos por el helper y tiempo de servicio
- ✅ Desbloqueo al alcanzar 10 pedidos completados por el ayudante

### Capítulo 05 — Memoria de Servicios
> **Archivo:** `Chapter05_MemoriaServicios.cs` | **Documento:** `Chapter05_MemoriaServicios_UserStories.md`  
- ✅ Registro serializable `ServicioHistorial` con fecha, receta, cliente, monedas y satisfacción
- ✅ Historial de los últimos 100 servicios sin desbordamiento de memoria
- ✅ Seguimiento de maestría 5 estrellas en recetas
- ✅ Desbloqueo al alcanzar 50 platos servidos

### Capítulo 06 — Modo Frenesí
> **Archivo:** `Chapter06_ModoFrenesi.cs` | **Documento:** `Chapter06_ModoFrenesi_UserStories.md`  
- ✅ Tracking de activaciones de frenesí, duración y oro recaudado durante el bonus
- ✅ Historial acotado de las últimas 20 activaciones con evaluación de éxito
- ✅ Suscripción reactiva a `OnFrenzyModeChanged` y `OnGoldChanged`
- ✅ Desbloqueo al completar la primera activación exitosa

### Capítulo 07 — Reputación y Reseñas
> **Archivo:** `Chapter07_ReputacionReseñas.cs` | **Documento:** `Chapter07_ReputacionReseñas_UserStories.md`  
- ✅ Sistema de calificación por estrellas (1 a 5) y reputación general
- ✅ Registro de satisfacción de clientes al retirarse del local
- ✅ Generación de reseñas automáticas en el libro de visitas
- ✅ Desbloqueo al alcanzar el umbral de reputación requerido

### Capítulo 08 — Reseñas Feedback
> **Archivo:** `Chapter08_ReseñasFeedback.cs` | **Documento:** `Chapter08_ReseñasFeedback_UserStories.md`  
- ✅ Feedback categorizado por comida, velocidad de servicio y ambiente
- ✅ Cálculo en tiempo real de calificación promedio (`GetAverageRating()`)
- ✅ Desbloqueo al acumular el volumen de reseñas estipulado

### Capítulo 09 — Inventario de Ingredientes
> **Archivo:** `Chapter09_InventoryIngredientes.cs` | **Documento:** `Chapter09_InventoryIngredientes_UserStories.md`  
- ✅ Carga y persistencia del inventario de insumos en `SaveData`
- ✅ Alertas de stock crítico para prevenir desabastecimiento en cocina
- ✅ Descuento automático de ingredientes al cocinar recetas
- ✅ Desbloqueo al gestionar el catálogo base de ingredientes

### Capítulo 10 — Sistema de Pedidos
> **Archivo:** `Chapter10_SistemaPedidos.cs` | **Documento:** `Chapter10_SistemaPedidos_UserStories.md`  
- ✅ Encolado y procesamiento de pedidos con límite de cola (`tamanioMaximoCola = 10`)
- ✅ Cálculo de tiempo de espera y bonificación de propina por rapidez
- ✅ Historial limitado a los últimos 50 pedidos
- ✅ Desbloqueo al procesar 30 pedidos exitosos

### Capítulo 11 — Progresión Final
> **Archivo:** `Chapter11_ProgresionFinal.cs` | **Documento:** `Chapter11_ProgresionFinal_UserStories.md`  
- ✅ Curva de experiencia `100 + (nivel - 1) * 15` hasta nivel 50
- ✅ Registro de hitos de nivel y platos de campaña
- ✅ Desbloqueo de campaña completada al alcanzar nivel 25
- ✅ Progreso ponderado 40% nivel + 30% XP + 30% platos

### Capítulo 12 — Campaña Completa y Fin de Juego
> **Archivo:** `Chapter12_CampanaCompleta.cs` | **Documento:** `Chapter12_ConstruccionTycoon_UserStories.md`  
- ✅ Integración reactiva con `ChapterUnlockedEvents.OnChapterUnlocked`
- ✅ Puntuación final ponderada: 40% capítulos (12) + 30% estrellas + 30% reputación real conectada a CH07
- ✅ Consulta de métricas finales y finales posibles
- ✅ Desuscripción segura en `OnDestroy()`

### Capítulo 13 — Sistema de Misiones
> **Archivo:** `Chapter13_SistemaMisiones.cs` | **Documento:** `Chapter13_SistemaCalidad_UserStories.md`  
- ✅ Seguimiento de misiones activas y completadas vía ScriptableObjects `MissionSO`
- ✅ Recompensas en oro y experiencia persistidas en save
- ✅ Desbloqueo al completar 10 misiones
- ✅ Progreso ponderado 50% completadas + 25% activas + 25% avance individual

### Capítulo 14 — Logros y Trofeos
> **Archivo:** `Chapter14_LogrosTrofeos.cs` | **Documento:** `Chapter14_UI_Interfaz_UserStories.md`  
- ✅ Catálogo de 30 logros temáticos clasificados por `TipoLogro`
- ✅ Desbloqueo directo y avance incremental automático
- ✅ Desbloqueo del capítulo al conseguir 15 logros
- ✅ Progreso ponderado 70% logros desbloqueados + 30% progreso general

### Capítulo 15 — Eventos Estacionales
> **Archivo:** `Chapter15_EventosEstacionales.cs` | **Documento:** `Chapter15_EventosEstacionales_UserStories.md`  
- ✅ Sincronización con el calendario real en el hemisferio sur (`SincronizarEstacionConFechaReal`)
- ✅ Eventos por estación: Festival de Flores, Fiesta de Mediodía, Cosecha de Otoño, Festival de Invierno
- ✅ Recompensas en CLP por evento e historial limitado a 20 entradas
- ✅ Desbloqueo al activar las 4 estaciones

### Capítulo 16 — Mini-juegos Opcionales
> **Archivo:** `Chapter16_MiniJuegosOpcionales.cs` | **Documento:** `Chapter16_MiniJuegosOpcionales_UserStories.md`  
- ✅ 4 modalidades: Timing de Fuego, Memoria de Ingredientes, Puzzle de Platos, Cocina Rápida
- ✅ Soporte para QTE táctil (`EjecutarQTECocinaTactil`) con distinción de calidad "Estrella Dorada"
- ✅ Desbloqueo al ganar 10 mini-juegos
- ✅ Progreso ponderado 60% ganados + 25% jugados + 15% tasa de éxito

### Capítulo 17 — Personalización y Decoración
> **Archivo:** `Chapter17_PersonalizacionDecoracion.cs` | **Documento:** `Chapter17_PersonalizacionDecoracion_UserStories.md`  
- ✅ 8 categorías temáticas: Mesas, Sillas, Iluminación, Pisos, Paredes, Accesorios, Plantas, Arte
- ✅ Colocación y desocupación con registro de coordenadas y rotación
- ✅ Desbloqueo al colocar 25 elementos de decoración
- ✅ Progreso ponderado 50% elementos + 30% categorías + 20% historial

### Capítulo 18 — Guardado Avanzado y Backup
> **Archivo:** `Chapter18_GuardadoAvanzado.cs` | **Documento:** `Chapter18_GuardadoAvanzado_UserStories.md`  
- ✅ Gestión de ranuras 1 a 3 con validación de rangos e historial de guardados
- ✅ Migración integrada de versiones de guardado anteriores hacia la v11 (`MigrarVersionGuardadoSiEsNecesario`)
- ✅ Desbloqueo al registrar 5 partidas guardadas
- ✅ Soporte para compresión y respaldo

### Capítulo 19 — Tutorial Onboarding
> **Archivo:** `Chapter19_TutorialOnboarding.cs` | **Documento:** `Chapter19_TutorialOnboarding_UserStories.md`  
- ✅ Flujo guiado de 10 pasos con tipos de interacción (`Click`, `Arrastre`, `Esperar`, `Ninguno`)
- ✅ Avance automático paso a paso y registro de tutorial completado
- ✅ Desbloqueo al completar el tutorial de iniciación
- ✅ Progreso ponderado 50% tutorial + 50% pasos individuales

### Capítulo 20 — Sistema de Construcción Mejorado
> **Archivo:** `Chapter20_ConstruccionMejorada.cs` | **Documento:** `Chapter20_ConstruccionMejorada_UserStories.md`  
- ✅ Validación estricta de ocupación sobre cuadrícula 10x10 (100 casillas)
- ✅ Colocación, desocupación y rotación lógica 2D (0°, 90°, 180°, 270°)
- ✅ Desbloqueo al colocar 15 muebles exitosamente
- ✅ Progreso ponderado 50% muebles + 30% ocupación + 20% tasa de éxito

### Capítulo 21 — Integración con Economía CLP
> **Archivo:** `Chapter21_SistemaEconomía.cs` | **Documento:** `Chapter21_SistemaEconomía_UserStories.md`  
- ✅ Enlace directo con `EconomyManager.Coins` sin crear monedas paralelas
- ✅ Formateo monetario chileno consistente con `ChileanCurrency` (estándar "$1.500" y compacto)
- ✅ Desbloqueo al acumular 50.000 CLP en el restaurante
- ✅ Progreso directo hacia la meta económica

### Capítulo 22 — Sistema de Clientes Avanzado
> **Archivo:** `Chapter22_SistemaClientesAvanzado.cs` | **Documento:** `Chapter22_SistemaClientesAvanzado_UserStories.md`  
- ✅ 5 arquetipos de clientes: Impaciente, Normal, Exigente, VIP, Frecuente
- ✅ Integración de memoria con `RegularCustomerService` (`SincronizarConClienteHabitual`)
- ✅ Métricas de satisfacción (1 a 5) y propinas persistidas en historial
- ✅ Desbloqueo al atender 100 clientes

### Capítulo 23 — Sistema de Audio Completo
> **Archivo:** `Chapter23_AudioCompleto.cs` | **Documento:** `Chapter23_AudioCompleto_UserStories.md`  
- ✅ Playlist ambiental cozy con 5 pistas y rotación automática
- ✅ Integración directa con `AudioManager.Instance` y control independiente de volúmenes (música y SFX)
- ✅ Desbloqueo al reproducir 20 pistas de música y 50 efectos sonoros
- ✅ Progreso ponderado 50% música + 50% SFX

### Capítulo 24 — Sistema de Recetas Completo
> **Archivo:** `Chapter24_RecetasCompleto.cs` | **Documento:** `Chapter24_RecetasCompleto_UserStories.md`  
- ✅ Catálogo de 108 recetas auditables distribuidas en 5 categorías (entrada, plato fuerte, postre, bebida, combinado)
- ✅ Distinción de calidad "Estrella Dorada" (`MarcarRecetaEstrella`)
- ✅ Desbloqueo de recetas estacionales festivas conectadas con CH15 (`DesbloquearRecetasEstacionales`)
- ✅ Desbloqueo del capítulo al aprender 50 recetas

---
*Compilación verificada: `Assembly-CSharp.csproj` y `Assembly-CSharp-Editor.csproj` con 0 errores y 0 advertencias.*
