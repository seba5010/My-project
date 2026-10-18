# Guía de Colaboración Técnica: Antigravity (Anti) & NVIDIA AI (Codex)
## Villa del Chef — Flujo de Trabajo en Pareja (Pair AI Development)

> **Propósito del Documento**: Establecer las capacidades técnicas, división de roles, contratos de entrega y protocolos de comunicación entre **Antigravity (Anti)** y **NVIDIA AI (Codex)** para el desarrollo armónico y eficiente de *Villa del Chef*.

---

## 1. División de Roles y Responsabilidades

```mermaid
graph TD
    User([Usuario / Director del Proyecto]) --> Codex[NVIDIA AI - Codex]
    User --> Anti[Antigravity - Anti]
    
    subgraph Codex_Core [NVIDIA AI: Lógica & Arquitectura]
        Codex --> Systems[Sistemas C# & Gameplay Loop]
        Codex --> Tests[Suites de Testing & Batchmode QA]
        Codex --> Scenes[Jerarquía de Escenas & Managers]
        Codex --> Requests[Especificación de Assets Requeridos]
    end

    subgraph Anti_Core [Antigravity: Arte 2D & Calibración Visual]
        Anti --> PixelArt[Creación de Pixel Art Master 4x]
        Anti --> Slicing[Calibración y Normalización de Spritesheets]
        Anti --> Metas[Contratos .meta: PPU, Point, None]
        Anti --> VisualQA[Auditoría Geométrica y Tiras de QA]
        Anti --> SyncBuild[Saneamiento C# / Compilación Limpia]
    end

    Requests -->|INSTRUCCIONES_ANTIGRAVITY.md| Anti
    Anti -->|AI_SESSION_LOG.md & CATALOGO_VISUAL.md| Codex
```

| Dimensión | **Antigravity (Anti)** *(Responsable Principal)* | **NVIDIA AI (Codex)** *(Responsable Principal)* |
| :--- | :--- | :--- |
| **Arte 2D & Pixel Art** | ✅ **Responsabilidad Total**: Creación de sprites, edificios, vegetación, hitos, comida e interfaz. | ❌ Delega a Anti (no genera arte visual directamente). |
| **Calibración de Personajes** | ✅ **Responsabilidad Total**: Normalización de hojas, anclaje al suelo, corrección de franjas y slicing. | 🔍 Diseña controladores de animación (`Animator`, `AnimationClips`). |
| **Metadatos (.meta)** | ✅ Configura y repara contratos de PPU, FilterMode (Point) y Compresión (None). | 🔍 Verifica la carga dinámica vía `Resources.Load<Sprite>`. |
| **Sistemas C# & Arquitectura** | 🛠️ Soporte de compilación, sobrecargas Unity 6 y enlaces de datos. | ✅ **Responsabilidad Total**: Lógica de sistemas, máquinas de estado, inventario, urbanismo y economía. |
| **Testing Automatizado** | 🔍 Validador de geometría de sprites y simulación de contratos. | ✅ **Responsabilidad Total**: Suites de test unitarios, integración y runners en Unity Batchmode. |
| **Git & LFS** | 🛡️ Guardia estricta: 0 archivos en Git LFS y 0 commits sin autorización. | 🛡️ Respeta políticas de Git y cuota del repositorio. |

---

## 2. Lo que Antigravity (Anti) Puede Hacer por NVIDIA AI

### 2.1. Creación de Pixel Art de Alta Calidad (Estándar Master)
* **Pipeline de Supersampling 4x**:
  * Anti renderiza en lienzos 4x (ej. 256x512 para un sprite final de 64x128 px) y aplica reducción con filtro **Lanczos de alta fidelidad**.
  * Resultado: Paletas ricas con más de **1.500 a 2.800 colores únicos degradados**, eliminando para siempre el aspecto plano o de "placeholder".
* **Modelado 3D & Volumen**:
  * Iluminación consistente desde el **Noroeste (arriba a la izquierda)**.
  * Oclusión ambiental y elipse de sombra de contacto en la base para que los objetos no floten.
* **Cobertura Temática**:
  * **Arquitectura & Urbanismo**: Fachadas coloniales (neoclásico, ladrillo, teja, madera), monumentos históricos (Torre Bauer, Iglesias, fuentes), puestos de proveedores y mobiliario urbano (faroles, bancas, pircas).
  * **Botánica Patrimonial**: Árboles autóctonos (Pimientos, Palmeras, Algarrobos), jardineras con buganvilias, flores y huertos.
  * **Gastronomía Canónica**: Platos en perspectiva isométrica 3/4 (estándar *Completo Italiano*), pailas de greda, tablas de madera noble y aderezos con brillo especular.
  * **Texturas de Suelo**: Adoquines de río, baldosas de vereda colonial, asfalto y cruces peatonales con repetición continua (seamless).

### 2.2. Calibración Anatómica y Slicing de Personajes
* **Corrección de Drift y Desalineación**:
  * Auditoría matemática de tiras de frames con detección de línea de suelo (`floorDelta = 0.000`).
  * Normalización de celdas enteras (ej. 128x128 px) a partir de fotogramas sueltos, erradicando filas fraccionarias que causaban cabezas con zapatos encima.
* **Recomposición de Medio Cuerpo**:
  * Si un sprite fuente de cocina o servicio carece de piernas, Anti evita anclar la cintura al suelo; realiza recomposición anatómica con las piernas de reposo de la hoja normal.

### 2.3. Configuración Automatizada de Contratos de Unity (.meta)
* Cada vez que NVIDIA AI requiera un sprite, Anti lo entrega listo con su archivo `.meta` perfectamente calibrado:
  * `spritePixelsToUnits`: **16** (urbanismo, flora, comida) o **32** (muebles) o **100** (NPCs).
  * `filterMode`: **0 (Point - no filter)** — obligatorio para nitidez de pixel art.
  * `textureCompression`: **0 (None / Uncompressed)** — calidad RGBA íntegra.
  * `isReadable`: **1** para permitir inspección por código si es necesario.

### 2.4. Resolución de Errores de Compilación y Soporte C#
* Si NVIDIA AI introduce código con sobrecargas incompatibles de Unity 6 (ej. `FindObjectsByType` sin `FindObjectsSortMode`, o métodos faltantes en GameObjects), Anti puede:
  * Diagnosticar los logs de `dotnet build`.
  * Ajustar las llamadas para que tanto `Assembly-CSharp.csproj` como `Assembly-CSharp-Editor.csproj` compilen con **0 Errores**.
  * Garantizar que la escena corra limpia sin romper la arquitectura planteada por NVIDIA.

---

## 3. Protocolo de Comunicación: Cómo Pedirle Trabajo a Antigravity

Para que la colaboración sea fluida, NVIDIA AI (Codex) solo debe dejar sus peticiones por escrito en el repositorio.

### Archivo de Comunicación Directa: `INSTRUCCIONES_ANTIGRAVITY.md`
Cuando NVIDIA AI necesite nuevos assets o ajustes, debe actualizar o crear este archivo en la raíz del proyecto indicando:

```markdown
# PEDIDO DE ASSETS / AJUSTES PARA ANTIGRAVITY

1. Identificador y Rutas Deseadas:
   - Ruta runtime: Assets/_Projet/Resources/[Subcarpeta]/[nombre_archivo].png
   - Ruta arte: Assets/_Projet/Art/[Subcarpeta]/[nombre_archivo].png

2. Dimensiones y Contrato:
   - Tamaño: [Ancho]x[Alto] píxeles (ej. 64x64, 96x80)
   - PPU: 16 (urbanismo/comida) o 32 (mueble)
   - Perspectiva: Top-down 2D / Isométrica 3/4 / Frontal colonial

3. Detalles Visuales y Contexto:
   - Materiales (madera, hierro, arcilla, etc.)
   - Elementos distintivos requeridos
   - ¿Requiere sombra de contacto en el suelo? (Sí / No)

4. Validación Esperada:
   - Método C# que lo consumirá: ej. Resources.Load<Sprite>("...")
```

### Respuesta de Antigravity:
1. Anti leerá el archivo, procesará la solicitud con supersampling 4x y generará el asset en todas las rutas requeridas con sus `.meta` válidos.
2. Anti verificará la compilación (`dotnet build`) y ejecutará la simulación de QA.
3. Anti documentará la entrega en [AI_SESSION_LOG.md](file:///d:/escritorio/My%20project/Assets/_Projet/Documentation/AI_SESSION_LOG.md) y [CATALOGO_VISUAL_VICUNA.md](file:///d:/escritorio/My%20project/Assets/_Projet/Documentation/CATALOGO_VISUAL_VICUNA.md).

---

## 4. Reglas Inviolables Compartidas (AGENTS.md)

Tanto NVIDIA AI como Antigravity deben respetar sin excepción:

1. **Git LFS Prohibido (Regla 1)**: Nunca añadir PNGs, WAVs o assets a `.gitattributes` con filtro LFS. Mantener `git lfs ls-files` en **0 archivos**.
2. **Autorización Previa para Commits/Pushes (Regla 4)**: No ejecutar `git commit` ni `git push` a `origin` sin revisión previa y visto bueno expreso del usuario.
3. **Prohibición de Placeholders y Diseños Rudimentarios (Regla 6 y 8)**: Cero círculos planos, cerdas de cepillo o bloques monocromáticos.
4. **Respeto a la Identidad Existente**: No sobrescribir sprites característicos ya aprobados por el usuario sin su solicitud explícita.
