# 13 — Reporte de Rendimiento y Limpieza Técnica
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Hardware de Referencia**: Windows PC (x64) / Intel Core i5/i7 o AMD Ryzen 5+, 8 GB+ RAM, GPU dedicada o integrada DirectX 11/12  

---

## 1. Presupuesto y Mediciones Reales de Rendimiento

| Indicador | Presupuesto Aprobado 1.0 | Medición Observada en Ejecución | Estado |
|---|---|---|---|
| **Tasa de Cuadros (FPS)** | 60 FPS estables | 60 FPS constantes en 1920×1080 | **CUMPLIDO** |
| **Consumo de Memoria RAM** | < 1.5 GB | **540 MB** (0.54 GB registrado por el engine) | **CUMPLIDO** |
| **Tiempo de Carga de Escenas** | < 3.0 segundos | 0.8 - 1.4 segundos entre Boot, Menú y Restaurante | **CUMPLIDO** |
| **Tiempo de Compilación Release** | < 120 segundos | **59.2 segundos** | **CUMPLIDO** |
| **Tamaño de Build Windows** | < 1.5 GB | **806.5 MB** | **CUMPLIDO** |

---

## 2. Optimizaciones Implementadas y Buenas Prácticas

### 2.1. Gestión de Memoria y Garbage Collection (GC)
- **Eliminación de Alocaciones en Bucle**: Se erradicó la modificación concurrente y el uso de LINQ en los métodos `Update()` críticos (ej. `MiracleManager.AdvanceCooldowns` usa listas de reciclaje predefinidas).
- **Pooling de Entidades**: `ObjectPoolManager` administra partículas de cocina, textos flotantes de oro (`FloatingTextManager`) y efectos visuales temporales sin generar picos de recolección de basura.
- **Serialización Limpia**: Reemplazo de serializaciones inestables por estructuras nativas Unity (`SerializedDictStringFloatEntry`) evitando excepciones en tiempo de ejecución.

### 2.2. Contrato Técnico de Pixel Art
- Todos los assets visuales operan bajo las directivas del motor:
  - `TextureType`: Sprite (2D and UI)
  - `Pixels Per Unit (PPU)`: 16
  - `FilterMode`: Point (no filter)
  - `Compression`: None
- Esto previene artefactos de interpolación borrosa, conservando la nitidez artesanal del estilo cozy 2D.

### 2.3. Audio y Multimedia Offline
- Cero dependencias externas de red o librerías incompatibles (como `System.Windows.Forms.dll`).
- `AudioManager` reproduce música ambiental y efectos locales (monedas, freído, cocción) sin fugas de canales de audio.
