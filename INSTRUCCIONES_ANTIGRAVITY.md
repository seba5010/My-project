> **Coordinación vigente (18-10-2026):** leer primero `Assets/_Projet/Documentation/COORDINACION_ACTUAL.md` y las últimas entradas de `AI_SESSION_LOG.md`. Cada cambio relevante debe quedar registrado con responsable, archivos, prueba y evidencia. Codex reserva teléfono/menú mientras valida. El Word original y sus correcciones prevalecen sobre solicitudes antiguas de una fuente o estatua genérica: el memorial es un rostro pétreo reclinado. No integrar arte ni capas geográficas opcionales sin revisión documentada.

# INSTRUCCIONES PARA ANTIGRAVITY - GENERACIÓN DE ASSETS VICUÑA

## CONTEXTO
Estas instrucciones son para la generación de assets visuales (pixel art) necesarios para la reconstrucción de la Ciudad de Vicuña en el juego "Villa del Chef". Los assets deben cumplir estrictamente con los estándares definidos en AGENTS.md.

## ESTÁNDARES TÉCNICOS OBLIGATORIOS (AGENTS.md Regla 2.3)
- **PPU (Pixels Per Unit)**: 
  - 16 para la mayoría de assets urbanos, ambientación y comida
  - 32 para mobiliario (mesas, sillas, estaciones)
  - 100 para NPCs
- **Filter Mode**: Point (no filter) - NUNCA usar bilinear o trilinear
- **Compression**: None - Mantener formato RGBA puro sin artefactos
- **Formato**: Sprites finales en RGBA
- **Perspectiva**: Isométrica 3/4 (ángulo picado superior-frontal) para assets de comida y elementos que requieran volumen

## CALIDAD DE PIXEL ART (AGENTS.md Regla 6)
- **Volumen y Modelado 3D**: Sombras degradadas, medios tonos, luces y reflejos especulares direccionales coherentes (luz desde arriba a la izquierda)
- **Paleta Rica**: Mínimo de 4 a 6 tonos bien calibrados por material
- **Micro-detalles y Texturas**: Inclusión de remaches, herrajes, biseles, vetas de madera, nervaduras, ranuras y rebordes
- **Sombra de Contacto**: Todo objeto asentado en el suelo debe proyectar su sombra de oclusión ambiental/contacto
- **PROHIBIDO**: Diseños excesivamente simples, planos, monocolor o aspecto geométrico rudimentario tipo "placeholder"

## VEGETACIÓN (AGENTS.md Regla 8 - PRECEDENTE TAXATIVO)
- **Resolución y Supersampling**: Mínimo 4x de resolución interna en canvas de dibujo
- **Riqueza Cromática**: Mínimo de 1.500 a 2.500 colores únicos degradados por asset vegetal
- **Prohibición Absoluta**: NUNCA crear árboles, arbustos o flores con formas geométricas primitivas (círculos/elipses planas, troncos como palitos rectos, hojas tipo cerdas de cepillo)

## ELEMENTOS A GENERAR

### 1. PLAZA GABRIELA MISTRAL
- **Fuente central**: Fuente de agua tradicional con múltiples niveles, chorros de agua, base de piedra trabajada
- **Estatua conmemorativa**: Figura humana o alegórica con detalles de ropa época colonial, pedestal con grabados
- **Iluminación**: Faroles coloniales elquinos (ver street_lamp_vicuna.png como referencia de estilo)
- **Vendedores ambulantes**: Carritos de madera con toldos, productos típicos (frutas, artesanías)
- **Árboles**: Especies nativas del Elqui (algarrobo, molle, etc.) con follaje llorón detallado
- **Bancos**: Bancos de piedra o madera con respaldo, detalles de herraje

### 2. CALLE SAN MARTÍN
- **Casas coloniales**: 
  - Sistema de 3 sprites (fachada completa, mitad izquierda, mitad derecha) para permitir variaciones
  - Fachadas con balcones de madera, rejas trabajadas, puertas talladas
  - Tejas de arcilla con variaciones de color y desgaste
  - Zócalos de piedra, umbrales destacados
  - Ventanas con marcos de madera, persianas
- **Arquitectura variada**: Diferentes alturas, colores de fachada (terracotas, ocres, blancos rotos)
- **Iluminación**: Faroles empotrados en fachadas o postes intermitentes
- **Árboles de calle**: Alineados, podados para no obstruir fachadas

### 3. CALLE GABRIELA MISTRAL (PASEO PEATONAL)
- **Planteros de buganvilla**: 
  - Macetas de greda tradicional con forma cónica o cuadrada
  - Buganvilla con flores fucsias/violetas en racimos densos
  - Enredaderas que caen naturalmente por los lados
  - Detalles de tierra visible en la maceta
- **Iluminación continua**: Faroles similares a los de la plaza pero adaptados para paseo
- **Textura del suelo**: Baldosas cerámicas de terracota/arenisca con biseles visibles
- **Elementos decorativos**: Macetas adicionales, pequeños arbustos ornamentales

### 4. HITOS EMBLEMÁTICOS DE VICUÑA (DEBEN SER RECONOCIBLES)
- **Torre Bauer Monumental**: 
  - Madera de pino oregón rojo bermellón
  - Molduras blancas en esquinas y niveles
  - Reloj alemán de cuatro esferas en la cima
  - Bandera o mástil opcional
  - Sombra proyectada hacia el suroeste (luz desde noroeste)
- **Pileta Mistral**: 
  - Fuente de agua circular o octogonal
  - Borde de piedra trabajada
  - Chorros centrales y periféricos
  - Reflejos y ondas en el agua
  - Vegetación acuática mínima en bordes
- **Iglesia Inmaculada Concepción**:
  - Fachada principal con torre campanario
  - Puerta central tallada con arco
  - Ventanas vitrales coloreadas
  - Teja a dos aguas con cumbrera destacada
  - Campanas visibles en torre
- **Pueblito Artesanos**:
  - Conjunto de pequeñas casitas/talleres
  - Fachadas variadas pero coherentes
  - Señalética de artesanías (tejería, alfarería, etc.)
  - Tejas y materiales similares a casas coloniales pero más humildes
- **Municipalidad de Vicuña**:
  - Edificio más grande y formal
  - Balcones centrales, escudo municipal
  - Ventanas simétricas y alineadas
  - Teja a cuatro aguas o plana con cornisa
- **Casa de Cultura**:
  - Fachada con elementos culturales (máscaras, instrumentos tallados)
  - Ventanas amplias para galerías
  - Detalles de madera trabajada en dinteles
- **Carnicería Bruno**:
  - Señalética clásica de carnicería (gancho, carne colgando)
  - Mostrador visible con detalles de acero inoxidable
  - Puerta de acceso con reja protectora
- **Panadería Tomás**:
  - Señalética de pan (trigo, panes colgando)
  - Ventana de exhibición con panes visibles
  - Puerta de harina o sacos visibles en laterales

### 5. ESTÁNDAR GASTRONÓMICO (REFERENCIA: COMPLETO ITALIANO)
Todos los alimentos deben seguir estas especificaciones:
- **Resolución y Geometría**: Sprites finales de 64x64 píxeles en formato RGBA
- **Perspectiva Isométrica 3/4**: Ángulo picado superior-frontal que exhiba volumen, profundidad y capas
- **Presentación Tradicional Chilena**:
  - *Ollas y Guisos*: Paila de greda chilena horneada con brillo vidriado y oclusión cóncava interior
  - *Sándwiches y Completos*: Canastilla plástica roja tradicional con papel mantequilla encerado a cuadros blancos y rojos
  - *Cortes de Carne*: Tabla artesanal de madera noble (nogal/roble) con cantos biselados 3D y brillo perimetral
  - *Postres*: Cuencos cerámicos glaseados o vasos de cristal con refracción y reflejos luminosos
- **Paleta y Sombreado**: Mínimo de 5 a 8 tonos por material. Sombra de oclusión ambiental suave en la base
- **Micro-detalles Sensoriales**: 
  - Vapor caliente ascendente (draw_steam_wisps)
  - Cintas de mayonesa en zigzag ondulado
  - Queso fundido elástico con burbujas tostadas
  - Granos de choclo, cilantro fresco picado
  - Costras doradas en horneados

### 6. TEXTURAS DE SUELO Y PAVIMENTO
- **Vereda Vicuña** (floor_vereda_vicuna.png): Baldosas cerámicas de terracota/arenisca con biseles y solera de piedra
- **Callejón de Adoquines** (road_cobblestone_elqui.png): Piedra volcánica y andesita con juntas de tierra y textura mineral
- **Cruzamiento Peatonal** (road_crosswalk_vicuna.png): Rayas blancas sobre el adoquín, con textura que muestre el relieve
- **Asfalto Vicuña** (road_asphalt_vicuna.png): Asfalto con grietas finas y textura de compactado, no negro plano

## PROCESO DE GENERACIÓN RECOMENDADO
1. **Investigación Visual**: Referenciar fotos reales de Vicuña (Plaza Gabriela Mistral, arquitectura colonial, etc.)
2. **Boceto en Alta Resolución**: Crear en canvas 4x-8x el tamaño final (ej. 256x256 para 64x64 final)
3. **Aplicar Luz Direccional**: Desde noroeste (arriba-izquierda) para sombras y luces consistentes
4. **Agregar Micro-detalles**: Remaches, texturas, variaciones de color
5. **Añadir Sombra de Contacto**: Elipse suave en base de objetos
6. **Reducir con Lanczos**: Escalar al tamaño final usando filtro Lanczos de alta fidelidad
7. **Verificar Riqueza de Cromática**: Especialmente para vegetación (1500-2500 colores únicos)
8. **Configurar Importación en Unity**: 
   - TextureType = Sprite (2D and UI)
   - SpriteMode = Single
   - Pixels Per Unit = [según tipo de asset]
   - Filter Mode = Point (no filter)
   - Compression = None

## NOMBRES DE ARCHIVOS ESPERADOS
Los assets deben guardarse en las siguientes rutas relativas a `Assets/_Projet/Resources/`:
- Floor/floor_vereda_vicuna.png
- Decorations/decor_arbol_pimiento.png
- Decorations/decor_palmera_patrimonial_vicuna.png
- Decorations/decor_torre_bauer.png
- Decorations/decor_pileta_mistral.png
- Exterior/facade_iglesia_inmaculada_vicuna.png
- Exterior/facade_pueblito_artesanos_vicuna.png
- Exterior/facade_municipalidad_vicuna.png
- Exterior/facade_casa_cultura_vicuna.png
- Exterior/store_carniceria_bruno.png
- Exterior/store_panaderia_tomas.png
- Decorations/decor_banca_vicuna.png
- Decorations/street_lamp_vicuna.png
- Decorations/light_halo_warm.png
- Decorations/decor_pirca_elqui.png
- Decorations/decor_planter_bougainvillea.png
- Y los assets de comida siguiendo la estructura Food/InUse/PreparedDishes/ etc.

## VALIDACIÓN POST-GENERACIÓN
Después de generar los assets, deben pasar la validación ejecutando:
`Tools > Villa del Chef > Urbanismo > Ejecutar QA Completo de Vicuña`

Esta validación verificará:
- Contrato PPU (PPU=16)
- Contrato FilterMode (Point)
- Contrato Compresión (None)
- Riqueza Cromática de Flora (>1500 colores)
- Micro-detalles y Modelado 3D
- Sombras de Contacto y Oclusión
- Prohibición de Diseños Primitivos
- Hitos Emblemáticos de Vicuña
- Estándar Gastronómico Canónico

## IMPORTANTE
- **NO** usar Git LFS para estos assets (son ligeros y Git estándar los maneja bien)
- **SÍ** seguir las convenciones de nomenclatura y estructura de carpetas existentes
- **SÍ** generar e inspeccionar siempre la tira de QA visual antes de considerar un asset listo
- **NO** hacer commit sin revisión visual y autorización expresa (esto lo hará el usuario)

Estas instrucciones deben seguirse al pie de la letra para asegurar que los assets generados cumplan con los estándares de calidad requeridos para Villa del Chef.