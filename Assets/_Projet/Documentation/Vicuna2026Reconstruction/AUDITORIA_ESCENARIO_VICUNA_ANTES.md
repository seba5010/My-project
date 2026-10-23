# Auditoría del escenario Vicuña antes de la reconstrucción

Fecha de corte: 2026-10-23 (America/Santiago)  
HEAD auditado: `1b9eae9e` (`v330.1`)  
Estado de decisión: **NO-GO para sustituir la escena principal; GO para prototipo aislado**.

## Alcance y protección

Esta auditoría se realizó antes de reconstruir escenas. No se modificaron PNG, `.meta`, GUID ni escenas. Los cambios locales previos de GDK, Amaro, atlas y QA se consideran trabajo concurrente y quedan fuera del alcance.

El Memorial Gabriela Mistral v5 y la Torre Bauer v4 mantienen sus hashes canónicos:

- Memorial: `D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8` en fuente y dos copias activas.
- Torre Bauer: `18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59` en fuente, dos copias activas y dos variantes nocturnas.

## Estado medido de escenas

| Escena | GameObjects | SpriteRenderers | Colliders 2D | Cámara | Uso real |
|---|---:|---:|---:|---:|---|
| `02_Restaurant.unity` | 240 | 111 | 60 | 1 | Escena funcional principal; no serializa `VicunaCityWorldManager`. |
| `02_Restaurant_Plaza.unity` | 1.188 | 1.164 | 143 | 1 | Maqueta alternativa generada, sin `PlayerController` serializado; no es reemplazo funcional del restaurante. |
| `04_Vicuna_Documentacion.unity` | 1 | 0 | 0 | 0 | Contenedor documental que genera su mapa al ejecutar. No es gameplay. |

`EditorBuildSettings` inicia por `00_Boot`, sigue con `01_MainMenu` y conserva `02_Restaurant` como gameplay. La escena de plaza está añadida después del prólogo, pero el menú y las UAT cargan `02_Restaurant`.

## Respuestas a las diez preguntas obligatorias

1. **Escena que inicia el menú.** El build inicia `00_Boot.unity`. `BootManager.nextSceneName` vale `01_MainMenu` y `BootManager` realiza la carga. La primera escena de gameplay usada por menú/UAT es `02_Restaurant`.
2. **Origen de los objetos urbanos.** `02_Restaurant` conserva entorno serializado (`Scenery_*`, `Town_*`). Al faltar un gestor urbano serializado, `RestaurantBootstrap` crea `[City_Vicuna_World]` en runtime. `02_Restaurant_Plaza` fue horneada por `PlazaRestaurantSceneBuilder`/`VicunaCityWorldManager`; `04_Vicuna_Documentacion` delega en `VicunaDocumentationMap`.
3. **Serializado frente a runtime.** El restaurante, jugador, cámara y panorama están serializados en `02_Restaurant`. El gestor urbano, sus raíces, plaza 28×28 y peatones se crean en runtime. En la alternativa de plaza, 1.164 renderers están serializados, pero el gestor puede destruirlos y recrearlos al entrar en Play.
4. **Duplicación.** `02_Restaurant` contiene `Town_Monument_TorreBauer` y `Town_StreetLamp_TorreBauer`; el bootstrap puede añadir además la ciudad procedural. La alternativa tiene un memorial y una Torre bajo el gestor. Existen varias autoridades potenciales (`RestaurantBootstrap`, `VicunaCityWorldManager`, `PlazaGabrielaMistralManager` y builders), aunque no todas están activas simultáneamente en YAML.
5. **Objetos eliminados/regenerados.** `VicunaCityWorldManager.BuildOrRebuildCity(bool)` llama siempre a `ClearCity()`, incluso cuando recibe `false`. Vacía hijos de seis raíces, desactiva el spawner y reconstruye. Por ello, contenido aprobado colocado bajo esas raíces no está protegido.
6. **Scripts que pueden restaurar la maqueta antigua.** `RestaurantBootstrap` crea el gestor si falta; su `Awake` ejecuta `BuildOrRebuildCity(false)`. `PlazaRestaurantSceneBuilder` y `VicunaCityBuilderEditor` llaman `BuildOrRebuildCity(true)`. El gestor conserva coordenadas y patrones fijos de la plaza 28×28.
7. **Colliders que afectan desplazamiento.** Hay 60 colliders serializados en el restaurante y 143 en la escena alternativa. El gestor añade colliders a carrito, pircas, macetas, fachadas, patrimonio y mobiliario. `CityPropColliderBootstrap` añade colliders físicos a jardineras, pircas, basurero, faroles y bolardos sólo en `02_Restaurant`. Hace falta un mapa visual de solapes antes de aprobar rutas.
8. **Cámaras y límites activos.** `02_Restaurant`: cámara ortográfica 9; controlador con zoom 3,5–12 y bounds `(-25,-18)..(25,25)`. Jugador: velocidad 4,2 y bounds `(-22,-16)..(22,16)`. Plaza alternativa: cámara ortográfica 14, zoom 4–22 y bounds `(-28,-20)..(28,22)`; no tiene jugador serializado. Ninguno cubre una manzana prototipo de 84 unidades entre ejes.
9. **Dimensiones y escala visual.** El canon de personaje es 1,20 unidades después de `CharacterAppearanceController.CalibrateWorldScale`. El arte patrimonial protegido es memorial 96×64 y Torre 64×128 a PPU 16. El gestor escala instancias con `gridUnit`, mientras la escena principal mezcla objetos serializados; modificar PPU o escalas en lote sería inseguro.
10. **Sistemas que necesitan transformación común.** Generación de terreno, cuatro calles, anclas patrimoniales, entrada del restaurante, cámara, bounds del jugador, rutas/banquillos de peatones, colliders, iluminación y futuros sectores. Se introduce `VicunaWorldCoordinateSystem` como autoridad aislada; aún no gobierna la escena principal.

## Hallazgos por archivo y método

| Archivo / método | Hallazgo | Gravedad | Propuesta |
|---|---|---|---|
| `VicunaCityWorldManager.BuildOrRebuildCity` | Ignora semánticamente `clearPrevious`: siempre borra seis raíces. | C1 | Separar raíces generadas/manuales/protegidas y hacer reconstrucción idempotente sólo sobre objetos propios. |
| `VicunaCityWorldManager.BuildCentralPlaza` | Plaza fija x=25..55, y=0..28; patrón repetitivo y múltiples posiciones literales. | C1 | Sustituir en prototipo por coordenadas centrales, zonas y terreno por Tilemap o lotes optimizados. |
| `RestaurantBootstrap` | Crea un gestor urbano no serializado en toda escena donde falte. | C1 | Activar mundo 2026 sólo mediante perfil explícito de escena; nunca por fallback global. |
| `PlazaRestaurantSceneBuilder` | Crea escena vacía alternativa y llama reconstrucción destructiva; no clona la escena funcional. | C1 | Nuevo builder de prototipo que duplique `02_Restaurant` y añada contenido aislado. |
| `VicunaPedestrianSpawner.InitializeDefaultWaypoints` | Rutas rígidas; bancos son posiciones, no asientos vinculados. | C1 | Grafo peatonal derivado de senderos y registros de asiento reales. |
| `PedestrianWalker.Update` | Atasco medido con 120 frames; depende de FPS. | C2 | Acumular segundos inmóvil con `Time.deltaTime` y replantear ruta antes de retirar NPC. |
| `PedestrianWalker` | `sortingOrder` inicial fijo 20; no comparte profundidad de pies del jugador. | C2 | Servicio común de depth sorting por punto de contacto. |
| `PlayerController.MoveCharacter` | Rectángulo fijo del restaurante. | C1 | Perfil de zona alimentado por la autoridad espacial, preservando Rigidbody2D. |
| `CameraController2D` | Bounds serializados fijos y sin proveedor de zona. | C1 | Adoptar bounds del prototipo y mostrar gizmos de diagnóstico. |
| `DayNightVisualController.IsBackgroundRenderer` | `Scenery_Background` recibe tinte; los pisos jugables están protegidos si no cuelgan de esa raíz. | C2 | Retirar el panorama sólo en prototipo y etiquetar explícitamente cielo/fondo, nunca terreno. |
| `02_Restaurant_Plaza.unity` | 1.164 SpriteRenderers para suelo/entorno; coste y edición frágil. | C1 | Migración gradual a Tilemaps o mallas por capa; no editar esta escena como destino final. |
| `city_map.json` | 45 POI, 132 vías, 0 polígonos; POI son puntos documentales, no huellas. | C2 | Usarlo para relaciones/topología, no como navegación o footprints automáticos. |

## Cartografía y fidelidad inicial

- `city_map.json`: referencia `(-30.03396, -70.71273)`, escala declarada `1,5 m/unidad`, 45 POI, 132 registros viales y 0 polígonos.
- Procedencia OSM local: consulta Overpass del 2026-10-18, hash `5856910512299e25f5382982f80ea7377d943dbe3bccd00d29b634e8b79d5cee`, licencia ODbL 1.0.
- Topología A: norte Gabriela Mistral, sur Chacabuco, oeste San Martín, este Arturo Prat.
- Torre e iglesia: relación B hasta validar huellas y ejes con referencias visuales.
- Restaurante, cruce y escenario cultural: C/D hasta completar contraste fotográfico.

## Decisión y siguiente puerta

No se autoriza reemplazar `02_Restaurant`. La siguiente puerta exige:

1. autoridad espacial con conversión reversible y anclas únicas;
2. pruebas GEO-001/002/003/006/009;
3. prototipo clonado del restaurante funcional, fuera de Build Settings;
4. captura Unity de escala y recorrido antes de integrar arte o paisaje;
5. aprobación visual del propietario antes de promover la escena.
