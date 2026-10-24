# 00 — Estado Inicial de la Línea Base: Villa del Chef 1.0

**Proyecto**: Villa del Chef  
**Motor**: Unity 6 — 6000.6.2f1  
**Plataforma Objetivo**: Windows PC Standalone (x64)  
**Fecha de Auditoría**: 24 de Octubre de 2026  
**Commit HEAD Verificado**: `8e5dd7ff46d29bca17b0143a8b6cd72ecfc3a7f3`  
**Rama**: `main` (árbol de trabajo limpio: 0 modificaciones pendientes)

---

## 1. Exclusiones Obligatorias Establecidas

1. **EXCLUSIÓN 1 — PERSONAJES**:
   - El usuario se encuentra trabajando manualmente en los personajes.
   - **PROHIBICIÓN ESTRICTA**: No modificar spritesheets, frames, controladores de animación, `CharacterSO`, perfiles de extracción ni atlas.
   - Cualquier elemento de integración dependiente de personajes se registra formalmente como: `EXCLUIDO_PERSONAJES_PENDIENTE_USUARIO`.
2. **EXCLUSIÓN 2 — ANDROID**:
   - La adaptación final de Android queda reservada para una fase posterior.
   - El objetivo único y absoluto de esta operación es certificar y generar la versión **1.0 de Windows PC**.

---

## 2. Métricas de la Línea Base

| Componente | Métrica Observada | Fuente / Evidencia |
| :--- | :---: | :--- |
| **Scripts C# Runtime** | 369 archivos | `Assets/_Projet/Scripts` |
| **Archivos de Pruebas** | 49 archivos `*Tests.cs` | `Assets/_Projet/Scripts/Core/Editor` |
| **Pruebas EditMode** | 381/381 PASS (0 fallos) | `Logs/editmode_results.xml` |
| **Escenas en Build Settings** | 5 escenas habilitadas | `EditorBuildSettings.asset` |
| **Compilación C# Runtime** | 0 Errores, 0 Advertencias | `Assembly-CSharp.csproj` |
| **Compilación C# Editor** | 0 Errores, 0 Advertencias | `Assembly-CSharp-Editor.csproj` |
| **ScriptableObjects** | 597 archivos `.asset` | `Assets/_Projet/Resources` y `ScriptableObjects` |
| **Configuración de Producto** | Villa del Chef v1.0.0 (Seba5010) | `ProjectSettings/ProjectSettings.asset` |

---

## 3. Escenas Oficiales de Producción

1. `Assets/_Projet/Scenes/00_Boot.unity` (GUID: `5b01ffa4d3f89b2499d5ae414815eb8a`)
2. `Assets/_Projet/Scenes/01_MainMenu.unity` (GUID: `c93a5bd3738489845acf5de33c155c34`)
3. `Assets/_Projet/Scenes/02_Restaurant.unity` (GUID: `7e8863eefe74a86489418a66fb7b3b6e`)
4. `Assets/_Projet/Scenes/03_Prologue.unity` (GUID: `9afc514fb5f371e418dbf3219e955a15`)
5. `Assets/_Projet/Scenes/02_Restaurant_Plaza.unity` (GUID: `f165e67f5fc78ef4aa68a3038dafbd51`)

---

## 4. Defectos Críticos Iniciales Detectados

1. **`RestaurantIdentityEvaluator.cs` (Serialización de Diccionarios)**:
   - `IdentityProfile.metrics` utiliza `Dictionary<string, float>`, el cual es completamente ignorado por `JsonUtility.ToJson`. Se requiere implementar `ISerializationCallbackReceiver` con lista serializable para garantizar su preservación roundtrip.
2. **`MiracleManager.cs` (Mutación en Enumeración y Multiplicadores Huérfanos)**:
   - En `Update()`, `foreach (var kvp in miracleCooldowns)` modifica directamente `miracleCooldowns[kvp.Key] -= Time.deltaTime`, lo que provoca `InvalidOperationException` por mutación de colección activa.
   - `GetActiveMultiplier()` existe pero ningún sistema consumidor del juego (`CookingStation`, `EconomyManager`, `ProgressionManager`, `PhoneShopService`) lo consulta.
3. **`BuildWindows.cs` (Falta de Perfil Release)**:
   - El script de compilación únicamente define `BuildOptions.Development`. Falta el método y menú para `Release` (`BuildOptions.None`) para generar el ejecutable limpio de distribución.
4. **Colisión de Nombres en `CustomRadioManager`**:
   - Existen dos clases homónimas: `VillaDelChef.Phone.CustomRadioManager` (reproductor de música local) y `VillaDelChef.Narrative.CustomRadioManager` (titulares de noticias de Radio Elqui). Se requiere aislamiento y desambiguación limpia.
