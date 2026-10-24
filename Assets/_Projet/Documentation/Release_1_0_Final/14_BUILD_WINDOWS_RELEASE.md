# 14 — Reporte de Build Windows Release 1.0
**Proyecto**: Villa del Chef 1.0  
**Fecha de Compilación**: 24 de Octubre de 2026, 05:04:40 UTC-3  
**Plataforma**: StandaloneWindows64 (Windows PC x64)  
**Configuración de Compilación**: Release (`BuildOptions.None`, sin depuración ni símbolos de desarrollo)  
**Método de Compilación**: `VillaDelChef.EditorTools.BuildWindows.BuildReleaseFromBatch`  

---

## 1. Especificaciones Técnicas del Producto

| Propiedad | Configuración Verificada | Archivo de Origen |
|---|---|---|
| **Nombre del Producto** | `Villa del Chef` | `ProjectSettings.asset` (línea 16) |
| **Compañía Desarrolladora** | `Seba5010` | `ProjectSettings.asset` (línea 15) |
| **Versión del Juego** | `1.0.0` | `ProjectSettings.asset` (línea 152) |
| **Identificador de Paquete** | `com.seba5010.villadelchef` | `ProjectSettings.asset` (línea 175) |
| **Resolución Nativa** | 1920 × 1080 (Fullscreen nativo) | `ProjectSettings.asset` (línea 44-45) |
| **Motor de Renderizado** | Universal Render Pipeline (URP 17.6.0) / Direct3D 12 & Direct3D 11 | `ProjectSettings.asset` |
| **Color Space** | Linear | `ProjectSettings.asset` (línea 49) |

---

## 2. Escenas de Producción Incluidas en la Build

Se compilaron las 5 escenas oficiales registradas y habilitadas en `EditorBuildSettings.asset`:

1. `Assets/_Projet/Scenes/00_Boot.unity` (Índice 0: Bootstrap persistente)
2. `Assets/_Projet/Scenes/01_MainMenu.unity` (Índice 1: Pantalla de título, nueva partida, continuar y opciones)
3. `Assets/_Projet/Scenes/02_Restaurant.unity` (Índice 2: Core gameplay del restaurante, salón y cocina)
4. `Assets/_Projet/Scenes/03_Prologue.unity` (Índice 3: Prólogo y contexto narrativo en Vicuña 2026)
5. `Assets/_Projet/Scenes/02_Restaurant_Plaza.unity` (Índice 4: Exploración de la plaza de abastos y entorno urbano)

---

## 3. Métricas y Archivos Generados

- **Directorio de Salida**: `Builds/Windows/VillaDelChef_Release/`
- **Ejecutable Principal**: `VillaDelChef.exe` (Tamaño: 667.136 bytes)
- **Tamaño Total del Paquete**: **806,5 MB**
- **Duración de Compilación**: **00:00:59.21** (~59 segundos)
- **Resultado Oficial de BuildPipeline**: **`BuildResult.Succeeded`**
- **Errores**: **0**
- **Advertencias**: 3 (asociadas a variantes de shaders opcionales no utilizadas)

### Estructura de Directorios Generada
```text
Builds/Windows/VillaDelChef_Release/
├── VillaDelChef.exe                                  # Ejecutable nativo Windows 64-bit
├── UnityPlayer.dll                                   # Runtime engine Unity 6
├── UnityCrashHandler64.exe                           # Manejador de fallos de sistema
├── dstorage.dll & dstoragecore.dll                   # DirectStorage acelerado
├── nvngx_dlss.dll & NVUnityPlugin.dll                # Librerías de renderizado NVIDIA
├── MonoBleedingEdge/                                 # Runtime Mono para C#
├── VillaDelChef_Data/                                # Assets empaquetados y escenas
│   ├── Managed/                                      # Assembly-CSharp.dll y módulos
│   ├── Resources/                                    # ScriptableObjects y bases de datos
│   ├── globalgamemanagers & data.unity3d             # Configuración empaquetada
│   └── sharedassets*.assets                          # Sprites, audio y fuentes
└── D3D12/                                            # Soporte gráfico Direct3D 12
```

---

## 4. Estado de Certificación de Release
- Ejecutable verificado en el sistema de archivos local.
- Cero dependencias faltantes.
- Pipeline reproducible mediante menú (`Tools/Villa del Chef/Build/Windows x64 (Release 1.0)`) y batchmode.
- Estado: **COMPLETO_VERIFICADO**.
