# Catálogo Visual y Documentación Técnica de Arte: Ciudad de Vicuña
## Villa del Chef — Reconstrucción Patrimonial del Valle de Elqui

> **Documento Oficial de Arte y Urbanismo**: Catálogo exhaustivo de especificaciones técnicas, contexto patrimonial, modelado 3D en pixel art y auditoría de calidad de todos los assets visuales generados para la reconstrucción histórica de la **Ciudad de Vicuña** (Plaza de Armas Gabriela Mistral, Calle San Martín y Paseo Peatonal Gabriela Mistral).

---

## 1. Resumen Ejecutivo y Estándar de Calidad

En estricto cumplimiento de las **Reglas 2.3, 6, 7 y 8 de `AGENTS.md`** y bajo la **directiva taxativa del usuario** de prohibir categóricamente diseños geométricos rudimentarios, formas planas o acabados tipo "placeholder", todos los elementos urbanos, arquitectónicos, botánicos y culinarios han sido elaborados bajo el **Estándar Master de Pixel Art Cozy**:

* **Pipeline de Renderizado**: Modelado inicial en lienzos de alta resolución con **supersampling 4x** (ej. 256x512 para 64x128 px) y reducción con filtro **Lanczos de alta fidelidad**.
* **Iluminación Coherente**: Fuente lumínica direccional desde el **Noroeste (arriba a la izquierda)**, con biseles iluminados, caras en semisombra y sombras proyectadas.
* **Sombra de Contacto**: Todo objeto asentado en el suelo proyecta una elipse de **oclusión ambiental** para asentar su volumen sobre el pavimento.
* **Contratos Pixel Art en Unity**:
  * `TextureType`: **Sprite (2D and UI)**
  * `SpriteMode`: **Single**
  * `Pixels Per Unit (PPU)`: **16** (estricto para urbanismo, flora, edificios y comida)
  * `Filter Mode`: **Point (no filter)** — *0% desenfoque bilineal*
  * `Texture Compression`: **None** — *RGBA 32-bit puro sin artefactos de compresión*
* **Git LFS**: **0 archivos rastreados** (100% de cumplimiento con la cuota estándar de GitHub).

---

## 2. Matriz Maestra de Assets de Vicuña

| Asset | Archivo (Resources / Art) | Dimensiones | Resolución Lienzo 4x | Colores Únicos | PPU | Filter Mode |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **Torre Bauer Monumental** | `Decorations/decor_torre_bauer.png` | 64x128 px | 256x512 px | **2.333** | 16 | Point |
| **Pileta Mistral** | `Decorations/decor_pileta_mistral.png` | 96x64 px | 384x256 px | **2.096** | 16 | Point |
| **Municipalidad de Vicuña** | `Exterior/facade_municipalidad_vicuna.png` | 96x80 px | 384x320 px | **2.811** | 16 | Point |
| **Árbol de Pimiento (*Schinus molle*)** | `Decorations/decor_arbol_pimiento.png` | 64x96 px | 256x384 px | **2.474** | 16 | Point |
| **Iglesia Inmaculada Concepción** | `Exterior/facade_iglesia_inmaculada_vicuna.png` | 96x128 px | 384x512 px | **1.819** | 16 | Point |
| **Palmera Fénix Patrimonial** | `Decorations/decor_palmera_patrimonial_vicuna.png` | 64x112 px | 256x448 px | **1.554** | 16 | Point |
| **Carnicería Bruno** | `Exterior/store_carniceria_bruno.png` | 64x80 px | 256x320 px | **1.553** | 16 | Point |
| **Panadería Tomás** | `Exterior/store_panaderia_tomas.png` | 64x80 px | 256x320 px | **1.523** | 16 | Point |
| **Pueblito de Artesanos** | `Exterior/facade_pueblito_artesanos_vicuna.png` | 96x80 px | 384x320 px | **1.486** | 16 | Point |
| **Casa de la Cultura** | `Exterior/facade_casa_cultura_vicuna.png` | 96x80 px | 384x320 px | **1.346** | 16 | Point |
| **Pirca Tradicional del Elqui** | `Decorations/decor_pirca_elqui.png` | 48x24 px | 192x96 px | **854** | 16 | Point |
| **Adoquines de Río Elquino** | `Floor/road_cobblestone_elqui.png` | 32x32 px | 128x128 px | **665** | 16 | Point |
| **Jardinera con Buganvilias** | `Decorations/decor_planter_bougainvillea.png` | 32x32 px | 128x128 px | **624** | 16 | Point |
| **Farol Colonial Elquino** | `Decorations/street_lamp_vicuna.png` | 32x64 px | 128x256 px | **400** | 16 | Point |
| **Banca Colonial de Plaza** | `Decorations/decor_banca_vicuna.png` | 48x32 px | 192x128 px | **474** | 16 | Point |
| **Busto Monumental a Gabriela Mistral** | `Decorations/decor_monumento_mistral.png` | 48x64 px | 192x256 px | **563** | 16 | Point |
| **Señalética Colonial de Calles** | `Decorations/street_sign_vicuna.png` | 48x64 px | 192x256 px | **568** | 16 | Point |
| **Carrito de Feria & Papayas** | `Decorations/decor_carrito_feria_elqui.png` | 48x48 px | 192x192 px | **889** | 16 | Point |
| **Casona Colonial Blanca (Arcos)** | `Exterior/facade_casona_colonial_blanca.png` | 96x80 px | 384x320 px | **1.433** | 16 | Point |
| **Completo Italiano Canónico** | `Food/InUse/PreparedDishes/rec_completo_italiano.png` | 64x64 px | 256x256 px | **312** | 16 | Point |

---

## 3. Fichas Técnicas de Hitos Arquitectónicos y Urbanos

### 3.1. Torre Bauer Monumental (`decor_torre_bauer.png`)
* **Contexto Histórico**: Construida en 1893 bajo la alcaldía del comerciante y benefactor alemán Adolfo Bauer. Es el hito arquitectónico y visual más representativo de la ciudad de Vicuña.
* **Detalles Visuales**:
  * **Base**: Zócalo de cantería de andesita volcánica con almohadillado, portal de entrada en arco de medio punto y portón de forja artística.
  * **Cuerpo de la Torre**: Revestimiento de madera de pino oregón machihembrada teñida en rojo bermellón tradicional, pilastras esquineras blancas acanaladas y cornisas intermedias.
  * **Mirador / Balcón**: Pasarela voladiza sostenida por modillones tallados, baranda perimetral de balaustres torneados en blanco colonial.
  * **Cuerpo del Reloj**: Maquinaria monumental alemana de cuatro esferas (traída desde Múnich en el siglo XIX). Cuadrante esmaltado en blanco porcelana con bisel dorado, números romanos y manecillas fijadas a las 3:00 PM (hora canónica de la apacible siesta elquina).
  * **Cúpula y Remate**: Techo abuhardillado de mansarda con tejas escamadas de cobre/zinc verdoso, crestería ornamental y veleta de hierro con aguja y puntos cardinales.

### 3.2. Pileta Central de la Plaza Gabriela Mistral (`decor_pileta_mistral.png`)
* **Contexto Patrimonial**: Ubicada en el eje neurálgico de la Plaza de Armas de Vicuña.
* **Detalles Visuales**:
  * **Estanque Exterior**: Brocal labrado en piedra de cantería elquina con bordes festoneados y juntas de mortero.
  * **Superficie Acuática**: Agua turquesa cristalina proveniente de los deshielos andinos, con cáusticas de luz solar y ondas concéntricas de propagación.
  * **Columna Central**: Fuste clásico con relieves de hojas de acanto y motivos vegetales, soportando una copa o taza superior.
  * **Dinámica Hídrica**: Cortinas de agua desbordantes en láminas traslúcidas hacia el estanque principal y géiser central vertical con spray de microgotas espumosas en la cúspide.

### 3.3. Municipalidad de Vicuña (`facade_municipalidad_vicuna.png`)
* **Contexto Patrimonial**: Edificio cívico principal ubicado frente a la Plaza de Armas.
* **Detalles Visuales**:
  * **Arquitectura**: Neoclásica colonial de dos niveles, muros en tonos arena/ocre cálido con sillares de piedra andesita en zócalos y esquinas.
  * **Cornisa y Tejado**: Cornisa superior con dentículos clásicos y techumbre a cuatro aguas con tejas de arcilla cocida en degradado terracota.
  * **Balcón Protocolar**: Balcón central de madera noble sobre modillones tallados, con baranda torneada.
  * **Emblema**: Escudo Municipal de Vicuña cincelado en oro y esmalte sobre el portal principal, flanqueado por ventanales enrejados en forja negra.

### 3.4. Flora Patrimonial: Árbol de Pimiento (*Schinus molle*) y Palmera Fénix
* **Árbol de Pimiento (`decor_arbol_pimiento.png`, 2.474 colores)**:
  * Tronco retorcido de corteza surcada con labios de luz y poderosas raíces vistas.
  * Follaje llorón en cascada plumosa con hojas pinadas y racimos colgantes de bayas esféricas rosadas (*pimienta rosa*) con brillo especular.
* **Palmera Patrimonial (`decor_palmera_patrimonial_vicuna.png`, 1.554 colores)**:
  * Estípite esbelto con cicatrices foliares romboidales en relieve.
  * Copa expansiva de frondas arqueadas verde esmeralda con modelado tridimensional.

### 3.5. Mobiliario Urbano y Pavimentos del Elqui
* **Farol Colonial Elquino (`street_lamp_vicuna.png`, 400 colores)**:
  * Columna de hierro fundido con pedestal octogonal apernado, soporte transversal para escalera de farolero y linterna hexagonal de vidrio biselado con foco incandescente cálido interior.
* **Jardinera con Buganvilias (`decor_planter_bougainvillea.png`, 624 colores)**:
  * Maceta cónica de greda tradicional con labio grueso, tierra vegetal oscura y exuberantes racimos péndulos de brácteas fucsias y violetas.
* **Pirca Tradicional (`decor_pirca_elqui.png`, 854 colores)**:
  * Muro de piedra seca sin argamasa compuesto por cantos rodados del río Elqui y rocas volcánicas andesitas enclavadas con cuñas y manchas de musgo en grietas.
* **Calzada de Adoquines (`road_cobblestone_elqui.png`, 665 colores)**:
  * Piedras de río redondeadas e irregulares con juntas de tierra compactada y arena, con texturas minerales y brillos en coronas.
* **Baldosas de Vereda (`floor_vereda_vicuna.png`, 149 colores)**:
  * Baldosas cuadradas cerámicas terracota con juntas biseladas y variaciones sutiles de horneado.

---

## 4. Referencia Culinaria: Estándar Completo Italiano

Conforme a la **Regla 7 de `AGENTS.md`**, el sprite de `rec_completo_italiano.png` (instalado en `Resources/Food/InUse/PreparedDishes/`) constituye la **unidad de medida canónica de calidad visual** para todos los platillos, guisos, tablas y postres del juego:
1. **Perspectiva**: Isométrica 3/4 picada con relieve y estratificación de ingredientes (pan tostado, vienesa jugosa, chucrut/tomate en dados, palta cremosa Hass y mayonesa en zigzag con brillo satinado).
2. **Presentación Gastronómica Tradicional**: Canastilla roja con papel mantequilla a cuadros para completos/sándwiches; paila de greda para cazuelas y charquicán; tabla de madera noble para carnes.
3. **Efectos Sensoriales**: Trazos de vapor cálido (`draw_steam_wisps`) y micro-detalles en texturas.

---

## 5. Auditoría de Integración Técnica y C#

1. **Rutas de Recursos en Unity**:
   * Todos los sprites requeridos por los scripts de la ciudad (`VicunaCityWorldManager.cs`, `PlazaGabrielaMistralManager.cs`, `StreetSanMartinManager.cs`, `StreetGabrielaMistralManager.cs`) se encuentran duplicados en `Assets/_Projet/Resources/` para permitir carga dinámica en tiempo de ejecución (`Resources.Load<Sprite>`) y en `Assets/_Projet/Art/` para serialización en el Editor.
2. **Compatibilidad con Unity 6**:
   * Saneamiento total de métodos `FindObjectsByType` incorporando `FindObjectsSortMode.None` y firmas de dos argumentos con `FindObjectsInactive`.
   * Incorporación de `GetEntityId()` en `DishInstance.cs`.
   * **Resultado de compilación**: `Assembly-CSharp.csproj` y `Assembly-CSharp-Editor.csproj` compilan con **0 Errores**.
3. **Verificación de LFS y Git**:
   * `git lfs ls-files` = **0 archivos**.
   * Preservación de los assets generados en el área de trabajo a la espera de la autorización expresa del usuario antes de cualquier commit o push.
