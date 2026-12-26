# MANIFIESTO LEGAL, ATRIBUCIONES DE PROPIEDAD INTELECTUAL Y POLÍTICA DE PRIVACIDAD OFFLINE

**Proyecto**: Villa del Chef  
**Versión Canónica**: 1.0.0 (Release Candidate / General Availability)  
**Fecha de Certificación**: 2026-11-06  
**Identificador de Aplicación**: `com.seba5010.villadelchef`  
**Autor y Titular de Derechos**: Sebastián (`seba5010` / `sebastian123431`, Instagram: `@code_seba5010`)  
**Motor y Entorno de Ejecución**: Unity 6000.6.2f1 (2D URP)  
**Plataformas Certificadas**: Android (Google Play Store) y Windows Standalone (x64)  
**Autoridad de Certificación**: Dirección Técnica y QA (Antigravity / VIC-AUDIT)

---

## 1. Ficha Técnica y Titularidad de la Obra

- **Título**: Villa del Chef
- **Género**: Cozy Restaurant Management, Culinary Simulation & Urban Exploration
- **Copyright**: © 2026 Sebastián. Todos los derechos reservados.
- **Titularidad Exclusiva**: La totalidad del código fuente en C#, la arquitectura modular de escenas, los ScriptableObjects, la narrativa contextual de los 40 episodios y los sistemas de diseño del juego son obra intelectual del titular y colaboradores del proyecto Villa del Chef.
- **Créditos Oficiales de Pantalla**: Visibles en el menú principal (`01_MainMenu.unity` -> `CreditsPanel`):
  ```text
  VILLA DEL CHEF

  Desarrollo, Diseño y Arte Pixel Art
  Hecho por seba5010
  (o como me conocen en Instagram: @code_seba5010)

  Hecho con pasión en Unity 6
  ```

---

## 2. Política de Privacidad Offline y Cumplimiento Normativo Internacional

### 2.1. Arquitectura Estrictamente Offline
1. **Cero Dependencia de Red**: Villa del Chef 1.0 está diseñado como una experiencia para un solo jugador (single-player) 100% autónoma y reproducible sin requerir conexión a internet ni autenticación en servidores externos para disfrutar la totalidad del ciclo de juego (gestión, cocina, agricultura, comercio con mercaderes y narrativa).
2. **Cero Telemetría y Cero Recopilación de Datos Personales (PII)**:
   - El videojuego **NO recopila**, procesa, almacena ni transmite ningún tipo de información personal identificable (PII).
   - No se solicitan ni registran nombres reales, correos electrónicos, números telefónicos, listas de contactos, identificadores de publicidad (Google Advertising ID - GAID, IDFA) ni coordenadas GPS del dispositivo.
   - La base de código está 100% libre de SDKs de rastreo comercial publicitario (tales como Adjust, AppsFlyer, Facebook Audience Network o Google AdMob con perfiles invasivos).
3. **Persistencia de Datos Estrictamente Local**:
   - Todo el avance del jugador se guarda única y exclusivamente en el almacenamiento local del dispositivo mediante archivos JSON atómicos:
     - Partida del Restaurante: `Application.persistentDataPath/villadelchef_save.json`
     - Biblioteca y Listas de Radio Elqui: `Application.persistentDataPath/RadioElqui/musica_usuario.json`
   - Cero exfiltración de partidas o envío inadvertido a servidores en la nube.
4. **Cumplimiento COPPA, RGPD/GDPR y Google Play Families Policy**:
   - Clasificación de Audiencia: Apto para todo público y familias (PEGI 3 / ESRB Everyone).
   - Protección Infantil: No recopila datos de menores de 13 años bajo ningún concepto, cumpliendo plenamente con la Children's Online Privacy Protection Act (COPPA) y el Reglamento General de Protección de Datos (RGPD) de la Unión Europea.
   - Ausencia de Compras Integradas Abusivas: No contiene compras dentro de la aplicación (IAP) con dinero real para avanzar en la jugabilidad; la economía funciona en monedas del juego (CLP ODEPA 2026).

---

## 3. Manifiesto y Trazabilidad de Audio y Efectos Sonoros

### 3.1. Banda Sonora Original (BGM)
- `cozy_restaurant_bgm.wav`: Pista instrumental ambiental serena, compuesta y adaptada en bucle suave (loop) para la casona restaurante. Licencia de uso exclusivo para Villa del Chef.

### 3.1.1. Música del restaurante y del Chef VS Chef (agregada el 2026-12-25)
Ocho canciones de OpenGameArt en `Resources/Music/Restaurante/`. Se recortaron, se les puso entrada y salida suaves y se igualó el volumen. CC0 no obliga a dar crédito, pero se nombra a sus autores. Licencias revisadas en la página de cada obra el 2026-12-25.

| Archivo del juego | Obra original | Autor | Licencia | Fuente |
|---|---|---|---|---|
| `01_manana_en_la_cocina.ogg` | Cozy Puzzle In-Game 1 | MintoDog | CC0 | https://opengameart.org/content/cozy-puzzle-in-game-1 |
| `02_dia_de_sol.ogg` | Sunny City | MintoDog | CC0 | https://opengameart.org/content/sunny-city |
| `03_la_vitrina.ogg` | Urban Shop | MintoDog | CC0 | https://opengameart.org/content/urban-shop |
| `04_cafecito.ogg` | Coffee House Bump (little cafe) | OatCog | CC0 | https://opengameart.org/content/coffee-house-bump |
| `05_menu_del_dia.ogg` | Cozy Puzzle Stage Select | MintoDog | CC0 | https://opengameart.org/content/cozy-puzzle-stage-select |
| `06_tarde_tranquila.ogg` | Hot Springs Town | Kistol | CC0 | https://opengameart.org/content/hot-springs-town |
| `07_sobremesa.ogg` | Cat caffe (lofi Compilation) | TAD | CC0 | https://opengameart.org/content/lofi-compilation |
| `08_bossa_de_la_casa.ogg` | Bossa Shop Theme in Low-Fi and HD | SpringySpringo | CC0 (también ofrecida como CC BY 3.0) | https://opengameart.org/content/bossa-shop-theme-in-low-fi-and-hd |

`Resources/Music/VS/ultimos_segundos.wav` (suspenso de los últimos 15 segundos) se compuso para el juego con `Reports/Dispatch/musica/ultimos_segundos.py`.

### 3.2. Biblioteca de Efectos Sonoros (11 SFX Canónicos)
Los 11 efectos de sonido integrados en `Assets/_Projet/Audio/` y referenciados por `AudioManager.cs` son de uso libre, de dominio público (CC0) o creados específicamente para el proyecto:

| Archivo SFX | Categoría / Evento | Ruteo y Propósito | Estado de Licencia |
|---|---|---|---|
| `button_click.wav` | UI / General | Clic en botones del HUD, menú y modales | CC0 / Royalty-Free |
| `coin_clink.wav` | Economía | Cobro de órdenes de clientes y propinas | CC0 / Royalty-Free |
| `cooking_sizzle.wav` | Cocina | Estufa a gas, cocción de carnes y sartenes | CC0 / Royalty-Free |
| `crop_harvest.wav` | Huerto / Granja | Recolección de hortalizas y frutas | CC0 / Royalty-Free |
| `dish_ready.wav` | Cocina | Campana de plato terminado listo para servir | CC0 / Royalty-Free |
| `door_close.wav` | Restaurante | Puerta vaivén batiente al cerrarse | CC0 / Royalty-Free |
| `door_open.wav` | Restaurante | Puerta vaivén y entrada de comensales | CC0 / Royalty-Free |
| `level_up.wav` | Progresión | Celebración al subir de nivel el restaurante | CC0 / Royalty-Free |
| `microwave_hum.wav` | Cocina | Zumbido característico de microondas | CC0 / Royalty-Free |
| `oven_flame.wav` | Cocina | Resplandor del horno industrial y piedra | CC0 / Royalty-Free |
| `touch_pop.wav` | Input Táctil | Pop responsivo en pulsaciones en pantalla | CC0 / Royalty-Free |

### 3.3. Radio Elqui (Reproductor Musical In-Game)
- Conforme a la **Directiva Canónica R29 / Regla 23 de AGENTS.md**, la música en el smartphone del juego se limita exclusivamente a fuentes públicas autorizadas y archivos locales:
  - **Audius API**: Pistas de artistas independientes con licencia para streaming libre.
  - **ccMixter**: Música licenciada bajo Creative Commons Atribución (CC-BY).
  - **Openverse**: Pistas bajo dominio público (CC0) y Creative Commons con atribución.
  - **Archivos Locales del Usuario**: Reproductor de pistas personales en formato `.mp3`, `.wav` u `.ogg` almacenadas en el almacenamiento del usuario.
- Prohibición estricta de elusión de DRM, descargas no autorizadas o ingeniería inversa de servicios con credenciales privadas.

---

## 4. Manifiesto y Trazabilidad de Arte Visual (Pixel Art)

### 4.1. Arte Culinario Tradicional Chileno (Lotes 01 a 08 Protegidos)
- La totalidad de los platillos preparados e ingredientes gastronómicos integrados en el juego son obras pixel art originales en resolución canónica de 64x64 píxeles (PPU = 16, Point Filter, No Compression, perspectiva isométrica 3D tradicional).
- **Protección Patrimonial Inmutable**:
  - *Lote 01*: Platos tradicionales (Paila marina, steak, papas fritas, leche asada, mote con huesillos).
  - *Lote 02*: Ingredientes chilenos base (ají chileno, cebolla, chimichurri en greda, choclo, huesillo, mote, palta, porotos, tomate, vienesa sureña).
  - *Lote 03*: Preparaciones intermedias (cebolla picada, choclo desgranado, huevo frito, masa amasada, palta molida, pollo desmenuzado, tomate picado, vacuno asado).
  - *Lote 04*: Condimentos y aderezos (mayonesa casera, mostaza, aceite de oliva, ají en polvo, merkén, orégano, pimienta, sal, salsa de tomate).
  - *Lote 05*: Frutas chilenas (manzana roja, plátano, arándano, cereza, limón, mandarina, durazno, piña, frutilla, sandía).
  - *Lote 06*: Estados de cosecha (choclo entero, lechuga cosechada, palta congelada, zapallo camote, etc.).
  - *Lote 07*: Estados de cocción y fritura de cebolla y choclo.
  - *Lote 08*: Familia integral de la papa (entera, lavada, pelada, cortada, cocida, frita, asada).

### 4.2. Patrimonio Territorial y Paisajismo del Valle de Elqui
- Recreación respetuosa de hitos culturales, históricos y urbanos de la comuna de **Vicuña** (IV Región de Coquimbo, Chile):
  - **Torre Bauer v4**: Monumento cívico almenado de pino oregón con reloj alemán.
  - **Memorial Gabriela Mistral v5**: Escultura pétrea del rostro reclinado de la poetisa nacional y premio Nobel.
  - **Entorno Botánico Patrimonial**: Palmeras patrimoniales y pimiento (*Schinus molle*) de 2.474 colores únicos modelado anatómicamente.
  - **Infraestructura Urbana**: Pavimentos continuos de cemento gris neutro (`floor_cement_vicuna.png`), calzadas de asfalto y pircas de piedra seca elquina.

### 4.3. Elenco Social de Personajes (Friends)
- Los 29 personajes integrados en `Assets/_Projet/Art/Characters/Friends/` representan creaciones caricaturizadas estilizadas diseñadas con consentimiento expreso del titular y de los allegados que inspiraron sus identidades visuales.
- Todos los personajes cuentan con spritesheets canónicos de 64 frames (cuadrícula 4x16, celdas de 128x128 px, pivot BottomCenter, PPU = 16) y variantes casuales y de chef.

---

## 5. Fuentes Tipográficas y Software de Terceros

- **Fuentes Tipográficas**: Fuentes vectoriales y tipografías pixel art incluidas en el proyecto distribuidas bajo licencias permisivas (SIL Open Font License 1.1 / Apache License 2.0 / Unity Default Fonts).
- **Unity Engine**: Software desarrollado bajo licencia de Unity Technologies (Unity 6 / Unity Personal/Pro Runtime).
- **Librerías de Utilidad**: Parsing de JSON y estructuras algorítmicas estándar de C# .NET sin dependencias propietarias externas de código cerrado.

---

## 6. Declaración de Cumplimiento de Release 1.0

Por la presente, la Dirección Técnica certifica que **Villa del Chef 1.0.0**:
1. Cumple con todos los requisitos de propiedad intelectual, trazabilidad y licencias comerciales de sus activos.
2. Garantiza la total privacidad y soberanía de los datos del jugador mediante almacenamiento local exclusivo.
3. Se encuentra en plena conformidad con las políticas de publicación de Google Play Store para la categoría de Juegos Familiares y Simulación.

*Certificado y sellado por Antigravity / VIC-AUDIT para Villa del Chef 1.0.*
