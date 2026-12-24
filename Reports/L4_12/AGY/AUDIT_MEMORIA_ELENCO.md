# AUDIT_MEMORIA_ELENCO

**Estimación de memoria residente de texturas de personajes — escena `02_Restaurant` — Android**

Villa del Chef · Unity 2022.3+ · Pixel art 2D (PPU = 16, FilterMode = Point, Compression = None)

---

## 1. Alcance y restricciones

- **Modo de trabajo: SOLO LECTURA.** No se modificó código, assets, escenas ni se ejecutó el Editor de Unity. Todas las cifras son estimaciones sobre lecturas estáticas de código y archivos.
- **Ámbito:** escena `02_Restaurant` (interior del restaurante; fondo negro exterior), plataforma Android. Se estima memoria **residente de texturas** (RAM de GPU/texto de Unity), no el footprint total de la app.
- **Elenco:** 43 archivos `CharacterSO` verificados en `Resources/Characters/` (IDs: alex, amaro, andrea, andres_arica, bastian, belial, benja_bacaba, carlos, conny, dafne, dana, diego_serena, diego_vallenar, duvan, erin, gabriel, jorge, jerry, juan, luis, luis_oscar, mario, maty_hermano, marina, camilo, mauricio, millaray, nico, nikol, rafa, reinaldo, seba, sebas, sofia, tomas, tori, zack, elena, bruno, lucas, amelia; más `Plantilla.meta`). Conteo ≈ 40 confirmado.
- **Metodología:** inventario de sitios de carga `Resources.Load<CharacterSO>` / `Resources.LoadAll<CharacterSO>` (archivo:línea), verificación de llamadas a descarga (`Resources.UnloadUnusedAssets` / `UnloadAsset`), modelo de memoria por personaje y escenarios de residente. Todas las suposiciones de tamaño de textura están **marcadas como no verificadas en código**.

---

## 2. Referencias de textura por `CharacterSO`

Archivo: `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`

| Campo | Línea | Tipo | Qué referencia | Tamaño asumido (NO verificado en código) |
|-------|-------|------|----------------|------------------------------------------|
| `normalPreview` | 73 | `Sprite` | Preview cuerpo entero, ropa normal | Hoja compartida / texto independiente (sin verificar) |
| `blackChefPreview` | 75 | `Sprite` | Preview cuerpo entero, uniforme chef negro | idem |
| `whiteChefPreview` | 77 | `Sprite` | Preview cuerpo entero, uniforme chef blanco | idem |
| `portrait` | 79 | `Sprite` | Retrato para diálogos / medallón (opcional) | ~1024×1536 RGBA32 ≈ **6 MB** |
| `normalMovementSprites` | 83 | `Sprite[64]` | 64 frames canónicos de movimiento (ropa normal) | Hoja 512×2048 RGBA32 ≈ **4 MB** (64 frames comparten una textura si son sub-sprites de una sola hoja) |
| `normalAnimator` | 118 | `RuntimeAnimatorController` | Animator ropa normal (hoja `movimientos_rnormal`) | Referencia clips + sprites de hoja; depende de prefabs de escena |
| `blackChefAnimator` | 120 | `RuntimeAnimatorController` | Animator uniforme chef negro (hoja `movimientos_rnchef`) | idem — posible hoja aparte de ~4 MB |
| `whiteChefAnimator` | 122 | `RuntimeAnimatorController` | Animator uniforme chef blanco (hoja `movimientos_rbchef`) | idem — posible hoja aparte de ~4 MB |

**Hoja "Extended" (Sit / Jump / Eat / Talk):** el contrato de arte (`Documentation/SPRITESHEET_INGESTION_GUIDE.md`) define hojas extendidas en `Generated/CharacterSprites/{character}/Extended/movimientos_extended_reconstructed.png` (4 columnas × 16 filas = 512×2048 px), pero **`CharacterSO` no tiene ningún campo "Extended"** (verificado por búsqueda de campo en líneas 57–238, 322, 350–732). Las hojas extendidas se consumen vía controladores de animator / clips de animación; no se confirmó que se carguen mediante `Resources.Load`. **No se contabilizan en el modelo base, se listan como riesgo.**

El propio objeto `CharacterSO` pesa pocos KB (referencias, listas de índices, metadatos): despreciable frente a sus texturas.

---

## 3. Modelo de estimación de memoria residente (suposiciones)

Suposiciones de tamaño (del contrato de arte / estimaciones previas, **no verificadas contra los `.meta` ni contra el Profiler**):

- Hoja de movimiento 512×2048 RGBA32 = 512 × 2048 × 4 B ≈ **4,19 MB** ≈ **4 MB**
- Retrato 1024×1536 RGBA32 = 1024 × 1536 × 4 B ≈ **6,29 MB** ≈ **6 MB**
- Hojas de uniforme chef (negro/blanco): si existen como hojas separadas de 512×2048, +4 MB cada una

### Por personaje cargado y residente

| Escenario por personaje | Componentes | Memoria aproximada |
|-------------------------|-------------|--------------------|
| Mínimo (solo ropa normal en uso) | 1 hoja movimiento + retrato (+previews asumidos en hoja) | **~10 MB** |
| Completo (3 uniformes cargados) | 3 hojas movimiento + retrato | **~18 MB** |
| Completo + hoja Extended | 3 hojas + retrato + 1 hoja extendida | **~22 MB** |

### Escenarios de elenco completo (43 personajes)

| Escenario | Suposición de concurrencia | Memoria de texturas de personajes |
|-----------|---------------------------|-----------------------------------|
| **Peor caso teórico** | Los 43 `CharacterSO` cargados y retenidos (LoadAll sin descarga) | 43 × ~18 MB ≈ **~774 MB** (sin Extended); ≈ **~950 MB** con Extended |
| **Realista en `02_Restaurant`** | Jugador + ayudante + comensales visibles simultáneos (~10–18 personajes) × ~10–18 MB | **~100–320 MB** |
| **Solo jugador + ayudante** | 2 personajes | **~20–36 MB** |

**Nota de contexto Android:** en dispositivos de gama media el presupuesto de texturas de Unity suele moverse entre cientos de MB y ~1 GB compartido con el resto del juego (UI, escenarios, audio). El peor caso (~0.8–0.95 GB solo en personajes) representa un riesgo alto; el escenario realista (~100–320 MB) es manejable pero depende estrictamente de que no se acumulen personajes no visibles.

---

## 4. Inventario de sitios de carga de `CharacterSO`

Archivos bajo `Assets/_Projet/Scripts/`. "¿Unload?" = **Ninguno** (ver sección 5). Ámbito de escena según ubicación del componente/prefab; `(-)` = fuera de `02_Restaurant`, no contribuye al residente de esa escena salvo que los objetos persistan entre escenas.

### 4.1 Cargas masivas (`Resources.LoadAll<CharacterSO>("Characters")`)

| # | Archivo:línea | Tipo | Escena / ámbito | ¿Unload? | Notas |
|---|---------------|------|-----------------|----------|-------|
| 1 | `UI/PrologueController.cs:455` | LoadAll | `03_Prologue` (previa a `02_Restaurant`); llamado en `Start():147` y revalidado en `:687` | Ninguno | Carga **los 43** `CharacterSO` al iniciar el prólogo; `restaurantSceneName = "02_Restaurant"` (:80); transición a restaurante en `:1180` (`SceneManager.LoadScene`). Los assets cargados persisten si el objeto no se destruye entre escenas (pendiente de verificar `DontDestroyOnLoad`). |
| 2 | `Managers/CustomerManager.cs:97` | LoadAll | `02_Restaurant` (gestor de clientes del restaurante) | Ninguno | Inicialización de `availableFriends`. |
| 3 | `Managers/CustomerManager.cs:552` | LoadAll | `02_Restaurant` | Ninguno | Fallback de `GetEligibleFriends()`. |
| 4 | `ScriptableObjects/CharacterSO.cs:229` | LoadAll | Cualquiera (usado por `ResolveByID()`) | Ninguno | Fallback cuando la carga per-id devuelve null. |
| 5 | `UI/PhoneUIController.Apps.cs:295` | LoadAll | Teléfono (cualquier escena) | Ninguno | Fallback **solo** cuando la carga per-id de `:292` devuelve null. |
| 6 | `UI/AmbientCharacterSpawner.cs:173` | LoadAll | Menú principal (`01_MainMenu`) | Ninguno | **Fuera de `02_Restaurant`** (excluido del residente del restaurante, salvo persistencia entre escenas). |
| 7 | `NPC/ShopInteriorController.cs:1016` | LoadAll | `04_ShopInterior` | Ninguno | **Fuera de `02_Restaurant`**. |
| 8 | `NPC/ShopInteriorController.cs:1300` | LoadAll | `04_ShopInterior` | Ninguno | **Fuera de `02_Restaurant`**. |
| 9 | `Urban/VicunaPedestrianSpawner.cs:58` | LoadAll | `05_Vicuna` | Ninguno | **Fuera de `02_Restaurant`** (escena de ciudad). |

### 4.2 Cargas por ID (`Resources.Load<CharacterSO>("Characters/{id}")`)

| # | Archivo:línea | Tipo | Escena / ámbito | ¿Unload? | Notas |
|---|---------------|------|-----------------|----------|-------|
| 10 | `ScriptableObjects/CharacterSO.cs:226` | Load per-id | Cualquiera (`ResolveByID()` directo) | Ninguno | Carga directa por ID. |
| 11 | `UI/PhoneUIController.Apps.cs:292` | Load per-id | Teléfono | Ninguno | `Characters/{helperID}`; `:295` es su fallback LoadAll. |
| 12 | `Core/RestaurantBootstrap.cs:793` | Load per-id | `02_Restaurant` | Ninguno | `Characters/{playerCharID}`. |
| 13 | `Core/RestaurantBootstrap.cs:799` | LoadAll | `02_Restaurant` | Ninguno | Fallback si el per-id de `:793` es null. |
| 14 | `Characters/PlayerController.cs:209` | Load per-id | `02_Restaurant` (jugador) | Ninguno | `Characters/{playerCharID}`. |
| 15 | `Characters/PlayerController.cs:215` | LoadAll | `02_Restaurant` | Ninguno | Fallback si el per-id de `:209` es null. |
| 16 | `NPC/ChefMatiasWorldBootstrap.cs:65-66` | Load per-id | Escena no confirmada (probablemente restaurante / mundo) | Ninguno | Carga `maty_hermano` y `seba`. Ámbito de escena **por confirmar**. |
| 17 | `Narrative/VillageMessageService.cs:481, 527` | Load per-id | Narrativa / aldea | Ninguno | Carga helper + cliente ficticio. |
| 18 | `Narrative/CustomRadioManager.cs:292` | Load per-id | Radio / teléfono | Ninguno | `Characters/{charId}`. |
| 19 | `Network/Modes/RemoteChefActor.cs:77` | Load per-id | Modo remoto / red | Ninguno | `Characters/{CharacterId}`. |
| 20 | `NPC/ShopInteriorController.cs:1296` | Load per-id | `04_ShopInterior` | Ninguno | `Characters/{charId}` — **fuera de `02_Restaurant`**. |
| 21 | `Narrative/V8RuntimeSupport.cs:81` | Load per-id | Narrativa V8 | Ninguno | `Characters/{normalized}`. |
| 22 | `UI/CookStationUI.cs:583` | Load per-id | **`02_Restaurant`** (prefab confirmado en escena :19214) | Ninguno | `Characters/{id}` para el retrato del ayudante (`UpdatePortrait():574`); **caché en `characterCache`** — cargado una vez y retenido. |
| 23 | `Characters/DialogueManager.cs:197, 200` | Load per-id | Cualquiera (caché `MerchantSOCache`) | Ninguno | Carga per-id con caché de personajes mercader. |
| 24 | `Characters/CharacterAppearanceController.cs:14` | Referencia directa de SO en campo | Escena donde se use el prefab | N/A (no es `Resources.Load`) | Referencia directa de ScriptableObject en campo del componente: fuerza la carga del personaje en cuanto se carga la escena/prefab que lo contenga. |

### Sitios excluidos del informe (sin carga de `CharacterSO`)

- `UI/StaffMenuUI.cs`: solo `Resources.Load<Sprite>` para sprites de panel/botón (líneas 740, 771). **No carga `CharacterSO`.**
- Archivos de prueba Editor (marcar como Editor-only si se cita en otro lado): `WorkerAutonomyRuntimeQA`, `VillaChefAuditMcpBridge`, `UatP0RegressionTests`, `SocialCastIntegrationTest`, `Protocol26Uat`, `PrologueIntegrationTest`, `KitchenAnimationReviewQA`, `HelperIdentityResolutionEditModeTests`, `GameplayMasterQA25Tests`, `GameDataValidatorEditor`, `CharacterFrameAuditWindow`, `CharacterExtendedAnimationEditModeTests`, `CharacterAndRestaurantVisualRegressionTests`, `CastCustomerEligibilityEditModeTests`, `AmbientCharacterSystemTest`, `CharacterSourceReview`, `AllInterfacesVerificationTest`.

---

## 5. Estado de descarga (`Resources.UnloadUnusedAssets` / `UnloadAsset`)

**Resultado: 0 coincidencias.** Búsqueda de `UnloadUnusedAssets`, `UnloadAsset(` y `Resources.Unload` en todo `Assets/_Projet` — ningún resultado.

**Implicación:** ninguna llamada a descarga existe en el proyecto. Todo `CharacterSO` (y las texturas que lleguen a residenciarse a través de él) cargado mediante `Resources.Load` / `Resources.LoadAll` permanece en memoria mientras viva el dominio de la aplicación, salvo que se descargue la escena que los referencie desde prefabs (lo cual no afecta a los assets cargados por `Resources` si algo más los retiene). La acumulación es monótona: cada sitio de carga que se ejecute suma personajes al conjunto residente sin mecanismo de liberación.

---

## 6. Estimación del residente en `02_Restaurant` (Android)

Sitios que operan **dentro de `02_Restaurant`**: `CustomerManager` (:97, :552), `RestaurantBootstrap` (:793, :799), `PlayerController` (:209, :215), `CookStationUI` (:583), `DialogueManager` (:197, :200), posiblemente `ChefMatiasWorldBootstrap` (:65-66, ámbito por confirmar). `PrologueController` (:455) precarga todo el elenco desde `03_Prologue` justo antes de entrar al restaurante.

Modelo aplicado (texturas únicamente, supuestas):

- **Residente mínimo estable:** jugador + ayudante + retrato del ayudante en `CookStationUI` → ~2 personajes → **~20–40 MB**.
- **Residente en servicio activo:** jugador + ayudante + ~4–8 mesas ocupadas (hasta 4 comensales cada una, realistas ~2–3) → ~10–18 personajes → **~100–320 MB**.
- **Peor caso por acumulación sin descarga:** si todos los sitios LoadAll / per-id se disparan y nada se descarga → hasta los 43 personajes → **~774 MB** (sin Extended), **~950 MB** (con Extended).

Esto coloca a las texturas de personajes como el factor dominante y predecible del presupuesto de memoria de texturas en `02_Restaurant` en Android.

---

## 7. Opciones de mitigación de bajo riesgo (sin implementar)

Todas son propuestas de diseño; **no se modificó nada**. Impacto estimado sobre el modelo de sección 3.

| Opción | Descripción | Impacto estimado | Riesgo / notas |
|--------|-------------|------------------|----------------|
| **A. `Resources.UnloadUnusedAssets` en transiciones** | Llamar tras la transición `03_Prologue` → `02_Restaurant`, al cambiar de jornada, al salir del restaurante y al cerrar pantallas de teléfono/menú. | Reduce el residente al subconjunto realmente renderizado; potencial de recorte **40–70 %** del acumulado por LoadAll. | Pico de CPU en el hilo principal (decenas de ms en Android); ejecutar en pantallas de carga/transición, nunca en gameplay. |
| **B. Carga perezosa per-id + descarga al retirar personaje** | Cargar un `CharacterSO` solo cuando el personaje se sienta/sea visible (jugador, ayudante, comensales activos) y soltarlo cuando se va; reemplazar LoadAll por carga bajo demanda. | Residente pasa de 43 teóricos a ~2–18 concurrentes: **~100–320 MB en lugar de ~774 MB** peor caso. | Requiere manejo de "asset ya descargado" (comprobación `== null` de Unity, ya presente en `CookStationUI.LoadCharacterCached`). |
| **C. Compresión de texturas solo en Android** | Hojas de movimiento y retratos en ASTC 4×4 / 5×5 (RGBA) únicamente para Android; mantener `Compression = None` en PC (contrato pixel art intacto). | 512×2048 RGBA32 (4 MB) → ~0.5–1 MB ASTC; el peor caso de 43 personajes cae de ~774 MB a ~100–130 MB. | Debe validarse que la nitidez pixel art con `FilterMode = Point` sea aceptable en dispositivo; configuración por plataforma en el importador, sin tocar los PNG. |
| **D. Atlasado de frames de movimiento** | Empacar los 64 frames (y previews) en menos texturas de mayor tamaño. | Reduce sobrecarga por textura y mejora empaquetado; impacto moderado **~10–30 %**. | Cambio en el pipeline de importación/construcción de hojas; no afecta código de juego. |
| **E. Addressables / `AssetReference` con liberación explícita** | Sustituir `Resources.Load` por referencias direccionadas con `Addressables.Release` cuando un personaje deja de ser necesario. | Liberación determinista y predecible; impacto similar a B, con mejor trazabilidad. | Cambio de arquitectura de carga; requiere configurar Addressables en el proyecto. |
| **F. Revisar animators de uniforme** | `blackChefAnimator` / `whiteChefAnimator` pueden referenciar hojas de uniforme separadas (~4 MB cada una) que se cargan con los prefabs de escena. | Puede evitar duplicar hojas de movimiento por outfit; impacto **~4–8 MB por personaje** si se confirman hojas aparte. | No verificado: confirmar si los animators apuntan a hojas distintas o sub-sprites de la misma textura. |

**Recomendación de prioridad (sin implementar):** A + C como primera capa (descarga en transiciones + compresión Android-only), seguida de B para controlar la acumulación per-id en `02_Restaurant`.

---

## 8. Riesgos y verificación pendiente

1. **Dimensiones de textura no verificadas en código.** 512×2048 (movimiento), 1024×1536 (retrato) y los tamaños de previews son suposiciones del contrato de arte / estimaciones previas. Confirmar contra `.meta` de los PNG o mediante Unity Profiler (Memory module) en dispositivo Android.
2. **Persistencia entre escenas de `PrologueController`.** El `LoadAll` de `:455` ocurre en `03_Prologue`; si el GameObject persiste (`DontDestroyOnLoad`) o los assets son retenidos por otra referencia, los 43 personajes entran residentes a `02_Restaurant`. Pendiente de verificar.
3. **Ámbito de escena de `ChefMatiasWorldBootstrap.cs:65-66`.** No se encontró referencia a este componente en los archivos `.unity` revisados; confirmar si opera en `02_Restaurant`.
4. **Hojas "Extended".** No hay campo en `CharacterSO`; confirmar si se cargan mediante animators/clip y si residen en `02_Restaurant`.
5. **Validación real.** Ejecutar Unity Profiler > Memory en Android sobre `02_Restaurant` y comparar con las estimaciones de esta auditoría antes de tomar decisiones de optimización.

---

**Autor:** auditoría estática (read-only). **Estado:** borrador para revisión técnica. No se modificó ningún archivo del repositorio en el marco de esta tarea.
