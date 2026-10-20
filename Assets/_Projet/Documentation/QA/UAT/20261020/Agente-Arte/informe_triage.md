# Informe de triage estático — Arte e importación UAT

- **Fecha:** 2026-10-20
- **Tarjetas:** VDC-UAT-019, 024, 025, 026, 027, 044, 045, 050
- **Modo:** auditoría estática de solo lectura. No se ejecutó Unity, build ni tests de runtime. No se modificaron sprites, `.meta`, escenas, prefabs, ScriptableObjects ni documentación existente.
- **Única escritura realizada:** este informe.
- **Método:** mapeo de GUIDs, lectura de `.meta` y ScriptableObjects, dimensiones/alfa/bbox con Pillow, contacto visual de frames y lectura de scripts. Las conclusiones de runtime quedan marcadas como no ejecutadas.

## 1. Resumen ejecutivo

| Tarjeta | Tema | Evidencia principal | Causa probable | Estado |
|---|---|---|---|---|
| **VDC-UAT-019** | Personajes aleatorios recortados al aparecer | `zack.asset` y `nico.asset` apuntan a hojas crudas con 8 columnas; el `.meta` corta 4 columnas de 256 px y mezcla dos personajes por sprite | Rebanado 4×16 sobre arte de 8 columnas + referencias a hoja cruda + pivote inferior | **REPRODUCIDO_ESTATICAMENTE** |
| **VDC-UAT-024** | Personajes transparentes | 0 % de píxeles con alfa 255 en 29 hojas; cuerpo entre 249–254; alfa 1–15 en bordes (9,83 % zack; 5,95 % nikol). No se halló tinte en los dos controladores revisados | No atribuible al cuerpo del PNG; revisar `SpriteRenderer.color.a`, `CanvasGroup.alpha`, material/shader y sorting | **REQUIERE_INSPECCION_VISUAL** |
| **VDC-UAT-025** | Contorno blanco/halo | Conteos de píxeles blancos: zack 539, andrea 963, nikol 1.114; confundidos con uniformes blancos. Hay franja semitransparente 1–15 y RGB residual bajo alfa 0 | Borde semitransparente horneado en el arte y/o escalado de UI; también podría ser contorno intencional | **REQUIERE_INSPECCION_VISUAL** |
| **VDC-UAT-026** | Locales exteriores poco detallados al acercarse | No se auditó la resolución de fuentes ni el zoom máximo antes del cierre | Fuente de baja resolución o zoom por encima de la resolución nativa; **no confirmado** | **NOT_RUN** |
| **VDC-UAT-027** | Spritesheets: recorte, anclaje y secuencias | Seis `CharacterSO` usan hojas crudas en vez de `Generated/`; zack/nico mezclan dos personajes por sprite; varios frames tocan el borde inferior | Normalización no aplicada de forma consistente; meta 4 columnas sobre arte 8 columnas; rects sin padding | **REPRODUCIDO_ESTATICAMENTE** |
| **VDC-UAT-044** | Lechuga, chucrut y té con iconos incorrectos/duplicados | `ing_chucrut.asset:19` y `ing_te_seco.asset:23` apuntan ambos a `ing_lettuce.png`; no existen PNG dedicados de chucrut ni té | Copia/pegado de referencias GUID en los `IngredientSO` | **REPRODUCIDO_ESTATICAMENTE** |
| **VDC-UAT-045** | Salchicha/vienesa con recorte y nombre | `ing_vienesa.asset:16` ya usa “Salchicha Vienesa Sureña”; el icono `ing_vienesa.png` tiene bbox `[7,8,57,55]` dentro de 64×64 y no toca bordes | El recorte no se reproduce por geometría; podría ser encuadre de UI o percepción de la pose | **REQUIERE_INSPECCION_VISUAL** |
| **VDC-UAT-050** | Agua potable con icono de leche | `ing_agua_potable.asset:23` apunta a `ing_leche.png`; la línea 17 tiene `m_Name: ing_leche`; no existe `ing_agua_potable.png` | Copia/pegado de referencia GUID y nombre interno | **REPRODUCIDO_ESTATICAMENTE** |

**Conteo:** 4 reproducidos estáticamente · 3 requieren inspección visual · 1 no ejecutado.

---

## 2. Hallazgos por tarjeta

### VDC-UAT-019 — Personajes aleatorios aparecen recortados al generarse

**Estado: REPRODUCIDO_ESTATICAMENTE**

#### Evidencia

- `Assets/_Projet/Resources/Characters/zack.asset` referencia la hoja cruda `Assets/_Projet/Art/Characters/Friends/zack/movimientos_rnormal.png`, GUID `4a58372448d8e940194bf74907c9eba3`.
- `Assets/_Projet/Resources/Characters/nico.asset` referencia la hoja cruda `Assets/_Projet/Art/Characters/Friends/nico/movimientos_rnormal.png`, GUID `b32b7e8b00a67233bb5094b5c2b2c794`.
- `zack/movimientos_rnormal.png` mide **1024×1139** y muestra **8 columnas × 16 filas** de personajes. El `.meta` define **4 columnas × 16 filas** de **256×71,19 px** (64 sprites), con pivote `(0.5, 0)`. El sprite 0 comienza en `x: 0`, `y: 1067.81`. Cada rect de 256 px abarca **dos personajes de 128 px**.
- El contacto visual de los frames 0–3 de zack mostró **8 personajes completos en 4 sprites**: dos por sprite, confirmando la mezcla horizontal.
- `nico/movimientos_rnormal.png` mide **1024×1536** y muestra **8 columnas × 16 filas** con celda real de **128×96**. El `.meta` corta **4 columnas × 16 filas** de **256×96**, por lo que cada sprite también contiene dos personajes. En el contacto de frames 0 y 3 se observaron cuerpos partidos/mezclados.
- `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs:50-52` usa `character.normalMovementSprites[0]`; `Assets/_Projet/Scripts/UI/MainMenu/AmbientCharacterActor.cs` dimensiona la `Image` con `sprite.rect.width/height`. Un rect que contiene dos personajes se propaga directamente a Menú Principal y a escena.
- La invocación aleatoria concreta no se ejecutó (runtime no disponible). El defecto es reproducible estáticamente en cualquier instancia que use estos seis `CharacterSO`.

#### Causa probable

1. El `.meta` aplica una rejilla canónica de **4 columnas** sobre hojas cuyo arte tiene **8 columnas**.
2. Varios `CharacterSO` apuntan a la hoja cruda en lugar de una hoja normalizada verificada.
3. El pivote `(0.5, 0)` está anclado al borde inferior del rect; si el rect es demasiado ancho o el contenido toca los bordes, el anclaje y el encuadre se desplazan.

#### Corrección segura propuesta (no aplicada)

- No sobrescribir los PNG originales. Trabajar sobre copia de respaldo y hoja de QA.
- Para zack y nico: rebanar en **8 columnas × 16 filas** con celdas nativas (`128×71,19` para zack; `128×96` para nico) o regenerar una hoja normalizada de 4×16 a partir de esas celdas, añadiendo padding inferior y manteniendo el pivote en la línea de pies.
- Para mauricio, rafa, seba y nikol: validar primero la rejilla 4×16 y el padding; solo reasignar al `CharacterSO` después de aprobar el contacto visual.
- Preservar el GUID del `.meta`, los `internalID` de los sprites y el orden de `normalMovementSprites`. No renombrar `characterID` ni IDs de guardado.
- No ejecutar regeneración masiva ni reemplazo automático de arte.

#### Prueba visual mínima y PASS

1. Exportar contacto de 64 celdas por personaje con bordes de celda y línea guía de piso.
2. En Game View, hacer aparecer 10 clientes aleatorios y también al jugador/ayudante.
3. **PASS:** cada sprite muestra **un solo personaje completo**, con pies sobre la misma línea, sin pares duplicados, sin extremidades cortadas y sin saltos de anclaje entre frames.

---

### VDC-UAT-024 — Jugador o personajes se ven transparentes

**Estado: REQUIERE_INSPECCION_VISUAL**

#### Evidencia

- Se analizaron **29 hojas de movimiento**. En todas, **0 % de los píxeles tiene alfa exactamente 255**; el máximo observado está entre **251 y 255** y el cuerpo visible se concentra en **249–254**.
- Muestras: zack con alfa máxima 254, 34,51 % de píxeles en 192–254 y 9,83 % en 1–15; nikol con 29,42 % near-opaque y 5,95 % en 1–15; andrea normal con alfa máxima 254.
- Esos valores **no explican por sí solos una transparencia visible**: 249–254 sigue siendo prácticamente opaco. El PNG no tiene un cuerpo semitransparente generalizado.
- Las zonas transparentes conservan RGB no cero; por ejemplo, la esquina de andrea es `(55,40,27,0)`. Con filtro Point el riesgo es bajo, pero con cualquier filtrado o composición podría aparecer sangrado.
- Importación verificada en los iconos/hojas analizados: `TextureType = Sprite (2D and UI)`, `spritePixelsToUnits = 16`, `filterMode = Point`, `textureCompression = None`, `alphaIsTransparency = 1`.
- No se localizó un tinte de alfa explícito en `CharacterAppearanceController` ni en `AmbientCharacterActor`. **No se auditaron exhaustivamente todos los prefabs, escenas ni materiales**, por lo que no se descarta un `SpriteRenderer.color.a`, `CanvasGroup.alpha` o shader con alfa reducida.

#### Causa probable

La transparencia reportada no proviene del cuerpo del PNG. Hipótesis prioritaria: alfa reducida en `SpriteRenderer`/`CanvasGroup`/material, un efecto de desvanecimiento, o un problema de sorting/composición. No confirmado.

#### Corrección segura propuesta (no aplicada)

- No reescribir los PNG por este hallazgo.
- Inspeccionar en primer lugar `SpriteRenderer.color.a`, `CanvasGroup.alpha`, material y shader del jugador, clientes y ayudante; después revisar prefabs/escenas y código de fade.
- Si el alfa reducida es intencional, documentarla; si no, corregir el valor en el origen y no compensar con otro tinte.
- Mantener el alfa 249–254 del arte si no hay un defecto visual demostrado.

#### Prueba visual mínima y PASS

1. Caminar por interior y exterior y pasar detrás de muebles.
2. Comparar el mismo personaje contra fondo claro y oscuro.
3. Revisar `SpriteRenderer.color.a`, `CanvasGroup.alpha` y material en el Inspector durante la prueba.
4. **PASS:** el cuerpo mantiene opacidad visual equivalente al entorno, sin desvanecimiento no intencional ni cambios de alfa al cambiar de Sorting Layer.

---

### VDC-UAT-025 — Contorno blanco o halo alrededor de personajes

**Estado: REQUIERE_INSPECCION_VISUAL**

#### Evidencia

- Conteos de píxeles blancos en muestras: zack 539, andrea 963, nikol 1.114. Estos conteos **no aíslan un halo**: el uniforme blanco de chef y los brillos también son blancos.
- Las hojas contienen una franja de alfa **1–15** en los bordes (zack 9,83 %, nikol 5,95 %). Esa franja puede verse como borde claro si el sprite se escala o se compone sobre un fondo claro.
- Las zonas con alfa 0 conservan RGB; esto puede producir contaminación de color si se aplica filtrado. El proyecto usa Point y compresión None, lo que reduce el riesgo pero no elimina el borde semitransparente ya horneado.
- No se confirmó estáticamente un contorno blanco inequívoco sobre el borde transparente. Tampoco se pudo descartar que parte del blanco sea contorno intencional.

#### Causa probable

Borde semitransparente horneado en el arte de origen y/o escalado de la `Image` en UI; también puede tratarse de un contorno blanco intencional. No confirmado.

#### Corrección segura propuesta (no aplicada)

- No borrar blancos de forma masiva: se eliminarían brillos, cuello, puños y uniformes.
- Comparar el PNG contra fondo claro y oscuro y aislar solo el borde exterior.
- Si se confirma halo, limpiar únicamente la franja exterior con revisión de arte, preservando el contorno intencional y el GUID.
- No aplicar suavizado ni reducción de resolución como solución.

#### Prueba visual mínima y PASS

1. Colocar el personaje sobre fondo blanco, gris y negro, a 1× y al zoom máximo permitido, con filtro Point.
2. Revisar primeros planos de cabeza, manos y pies.
3. **PASS:** no aparece un halo blanco fuera del contorno intencional; los blancos internos del uniforme y los brillos se conservan.

---

### VDC-UAT-026 — Locales exteriores poco detallados al acercarse

**Estado: NOT_RUN**

#### Evidencia

- No se auditó la resolución de las fuentes de locales exteriores, sus `.meta` ni el zoom máximo de cámara antes del cierre.
- No se asigna GUID ni ruta concluyente porque no hubo verificación. No se afirma que el defecto exista ni que no exista.

#### Causa probable

No determinada. Hipótesis a verificar: fuente de baja resolución nativa o zoom de cámara por encima de la resolución para la que fue dibujada. **No confirmado.**

#### Corrección segura propuesta (no aplicada)

- Auditar primero las fuentes y el zoom máximo real.
- Si la fuente es insuficiente, redibujar o ampliar el arte a resolución nativa suficiente, conservando PPU 16, Point y Compression None.
- No usar blur, upscale suave ni filtros como sustituto de detalle.
- No reemplazar arte existente sin autorización y sin comparación antes/después.

#### Prueba visual mínima y PASS

1. Capturar cada local exterior en zoom habitual y en zoom máximo admitido.
2. **PASS:** fachadas, letreros y mercadería siguen legibles, con bordes de píxel duros y sin aspecto borroso o estirado.

---

### VDC-UAT-027 — Spritesheets de personajes: recorte, anclaje y secuencias según acción

**Estado: REPRODUCIDO_ESTATICAMENTE**

#### Evidencia: referencias activas

| CharacterSO | Hoja referenciada | GUID | Geometría observada |
|---|---|---|---|
| `Resources/Characters/zack.asset` | `Art/Characters/Friends/zack/movimientos_rnormal.png` | `4a58372448d8e940194bf74907c9eba3` | 1024×1139; arte 8×16; meta 4×16 de 256×71,19; dos personajes por sprite |
| `Resources/Characters/nico.asset` | `Art/Characters/Friends/nico/movimientos_rnormal.png` | `b32b7e8b00a67233bb5094b5c2b2c794` | 1024×1536; arte 8×16 de 128×96; meta 4×16 de 256×96; dos personajes por sprite |
| `Resources/Characters/mauricio.asset` | `Art/Characters/Friends/mauricio/movimientos_rnormal.png` | `fb2bc7fc9a3befc4da7032993e61f7b6` | 724×2172; 4×16 de 181×135,75; 61/64 frames con contenido a 0 px del borde inferior |
| `Resources/Characters/rafa.asset` | `Art/Characters/Friends/rafa/movimientos_rnormal.png` | `8ddcc8eaf8bca0ad6a4fd0a9d3b49854` | 724×2172; 4×16 de 181×135,75; 64/64 frames con contenido a 0 px del borde inferior |
| `Resources/Characters/seba.asset` | `Art/Characters/Friends/seba/movimientos_rnormal.png` | `c952792dbe0cd6e64ef7f0fc64b85ae8` | 724×2172; 4×16 de 181×135,75; borde inferior 0–7 px |
| `Resources/Characters/nikol.asset` | `Art/Characters/Friends/nikol/movimientos_rnormal.png` | `c8cd8e84af7da661e909f06ef3b50d60` | 736×2135; 4×16 de 184×133,44; borde inferior 0–24 px |

#### Evidencia: geometría y pipeline

- El contrato declarado exige **64 frames en orden 4×16**: `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs:81-83` y `:268-280`.
- `CharacterAppearanceController.cs:50-52` consume `normalMovementSprites[0]`; un rect mal cortado se usa como frame inicial.
- Las hojas normalizadas correctas sí tienen padding: alex, 52 frames de 116×140 con 8 px inferiores; camilo, 64 frames de 128×128 con 8 px inferiores. Esto demuestra que el pipeline puede producir un encuadre estable cuando se aplica.
- `andrea.asset` **no** usa la hoja cruda: referencia `Generated/CharacterSprites/andrea/movimientos_rnormal_normalized.png`, GUID `bfd0393f593957a0abc6a3be5199f4c9`. Esa hoja normalizada mide 744×2176 y tiene 64 rects de 186×136; el cuerpo se ve completo, pero el contenido toca arriba y abajo en 64/64 frames y la sombra de contacto queda cortada en el borde inferior. Es un riesgo residual de anclaje, no la causa principal de zack/nico.
- La hoja cruda de andrea tiene un `.meta` con solo **3 sprites malformados** (anchos cercanos a 1.475 px), pero no es la referencia activa de `andrea.asset`; no debe usarse para explicar el defecto visible de andrea.
- `Assets/_Projet/Scripts/Core/Editor/AmbientCharacterSystemTest.cs:652-701` afirma que los `CharacterSO` elegibles apuntan a hojas normalizadas en `Generated/`. El mapeo estático de GUIDs muestra **seis excepciones** (zack, nico, mauricio, rafa, seba, nikol). La comprobación no cubre o no se ejecutó para estos casos.
- El contacto visual de zack frames 0–3 confirmó dos personajes por sprite. El de nico mostró cuerpos partidos/mezclados en los bordes.

#### Causa probable

1. Rejilla de corte de 4 columnas aplicada a arte de 8 columnas en zack y nico.
2. Referencias a hojas crudas en seis `CharacterSO`, saltando la normalización con padding.
3. Rects sin margen inferior y pivote `(0.5, 0)` en varias hojas, lo que produce saltos de anclaje y recorte de sombra.
4. Validación estática incompleta: el test que exige hojas normalizadas no detecta estas seis referencias.

#### Corrección segura propuesta (no aplicada)

- No regenerar identidades ni sobrescribir los PNG canónicos sin respaldo y revisión.
- zack y nico: corregir primero el corte a **8 columnas × 16 filas** con celdas nativas; después normalizar a 4×16 con padding inferior y pivote de pies.
- mauricio, rafa, seba y nikol: verificar si el cuerpo está completo; si solo falta margen, añadir padding inferior en la hoja normalizada, no en el PNG original.
- Reasignar cada `CharacterSO` únicamente después de aprobar el contacto de 64 celdas. Mantener GUID, `internalID`, orden de frames y `characterID`.
- Auditar por personaje, vestuario, acción y dirección. No usar el mismo frame para simular acciones distintas.
- Actualizar la validación estática para que falle si un `CharacterSO` elegible referencia una hoja fuera de `Generated/` o si el `.meta` no tiene 64 sprites válidos.

#### Prueba visual mínima y PASS

1. Hoja de contacto 4×16 por personaje, con bordes de celda y línea guía roja en el piso.
2. Reproducir Idle, Walk, Cook, Think, Pickup, Serve y Celebrate en Game View.
3. **PASS:** un personaje por sprite, cuerpo completo, pies estables en la misma línea, sin celdas vacías/duplicadas, sin cortes de extremidades y con secuencia coherente por acción y dirección.

---

### VDC-UAT-044 — Lechuga, chucrut y té presentan iconos incorrectos o duplicados

**Estado: REPRODUCIDO_ESTATICAMENTE**

#### Evidencia

- `Assets/_Projet/Resources/Ingredients/ing_chucrut.asset:19` referencia el GUID `dc3f9c6949ea4041b43bd329bf9336e5`, que corresponde a `Assets/_Projet/Art/Food/InUse/Ingredients/ing_lettuce.png`.
- `Assets/_Projet/Resources/Ingredients/ing_te_seco.asset:23` referencia **el mismo** GUID `dc3f9c6949ea4041b43bd329bf9336e5`.
- `ing_te_seco.asset:17` tiene un `m_Name` que no coincide con el nombre del asset, señal adicional de copia/pegado.
- No existen `ing_chucrut.png` ni `ing_te_seco.png` en `Assets/_Projet/Art/Food/InUse/Ingredients/`.
- `ing_lettuce.png` es 64×64, bbox de alfa `[3,4,61,60]`, 36,6 % transparente, 9,67 % de alfa parcial y 0 píxeles de borde blanco. Importación correcta: PPU 16, Point, Compression None, `alphaIsTransparency = 1`.
- El defecto es de **mapeo de referencias**, no de geometría del PNG de lechuga.

#### Causa probable

Asignación duplicada del GUID de lechuga en los `IngredientSO` de chucrut y té, probablemente por copia/pegado. Falta el arte dedicado o no fue enlazado.

#### Corrección segura propuesta (no aplicada)

- Asignar a cada SO su sprite dedicado aprobado. Si el arte no existe, la corrección requiere decisión/creación de arte; **no generar placeholders** ni reutilizar lechuga.
- Si se importa arte nuevo, aplicar PPU 16, Point, Compression None, `alphaIsTransparency = 1`.
- Corregir el `m_Name` de `ing_te_seco` sin cambiar el nombre del asset ni los IDs de guardado.
- Preservar el GUID del `.asset` y el ID interno del ingrediente. No renombrar IDs sin migración.
- No modificar `ing_lettuce.png`.

#### Prueba visual mínima y PASS

1. Abrir tienda, inventario y estación de cocina con lechuga, chucrut y té.
2. Capturar los tres iconos en la misma pantalla y comparar.
3. **PASS:** lechuga, chucrut y té muestran tres imágenes distintas y correctas; lechuga permanece intacta; recetas e inventario conservan sus IDs.

---

### VDC-UAT-045 — Salchichas con recorte defectuoso y nombre no localizado

**Estado: REQUIERE_INSPECCION_VISUAL**

#### Evidencia

- `Assets/_Projet/Resources/Ingredients/ing_vienesa.asset:16` usa la etiqueta **“Salchicha Vienesa Sureña”**, que ya contiene el término “Vienesa”. No se reproduce estáticamente una ausencia de localización.
- `ing_vienesa.asset:19` referencia el GUID `1fad8a3ba5cd4ce2aff86c03894cb5f9`, correspondiente a `Assets/_Projet/Art/Food/InUse/Ingredients/ing_vienesa.png`.
- `ing_vienesa.png` es 64×64, con bbox de alfa `[7,8,57,55]`: queda **7 px a la izquierda, 8 px arriba, 7 px a la derecha y 9 px abajo** dentro del lienzo. No hay contenido tocando el borde de la celda.
- La imagen tiene 86,04 % de transparencia y 3,61 % de alfa parcial; no se observó borde blanco. Importación correcta: PPU 16, Point, Compression None.
- El “recorte” reportado no se reproduce por geometría del PNG ni por el nombre. Podría deberse al encuadre de la `Image` en una UI concreta, a la pose del producto o a una percepción visual.

#### Causa probable

Encuadre de UI o percepción de la pose; no hay evidencia estática de sprite cortado ni de etiqueta sin “Vienesa”. No confirmado.

#### Corrección segura propuesta (no aplicada)

- No redibujar ni recortar el PNG mientras no se confirme el defecto en Game View.
- Revisar el `RectTransform`/`Image` de tienda, inventario, recetas y carta; comprobar `preserveAspect` y el tamaño de la máscara.
- Si el requisito es la etiqueta exacta “Vienesa”, cambiar solo `displayName`; no cambiar el ID interno `ing_vienesa` ni el GUID.
- Si se confirma un recorte real, corregir el encuadre de UI antes de tocar el arte.

#### Prueba visual mínima y PASS

1. Ver la vienesa en tienda, inventario, receta y carta.
2. Comparar el sprite completo contra el PNG original y revisar que no haya máscara cortando el producto.
3. **PASS:** se ve el producto completo, la etiqueta “Vienesa” es legible en contexto chileno y las recetas/guardados siguen funcionando con el mismo ID.

---

### VDC-UAT-050 — Agua potable usa icono de leche y requiere definición comercial

**Estado: REPRODUCIDO_ESTATICAMENTE**

#### Evidencia

- `Assets/_Projet/Resources/Ingredients/ing_agua_potable.asset:23` referencia el GUID `b843c9ac32214ac3bbb373932bf4477e`, que corresponde a `Assets/_Projet/Art/Food/InUse/Ingredients/ing_leche.png`.
- `ing_agua_potable.asset:17` tiene `m_Name: ing_leche`, confirmando la copia/pegado.
- No existe `ing_agua_potable.png` en `Assets/_Projet/Art/Food/InUse/Ingredients/`.
- `ing_leche.png` es 64×64, bbox `[18,3,46,61]`, 64,67 % transparente y 3,96 % de alfa parcial. No representa una botella de agua.
- El defecto es de referencia y de definición de producto; no de importación.

#### Causa probable

Copia/pegado del `IngredientSO` de leche para crear el de agua potable, sin reemplazar sprite ni `m_Name`.

#### Corrección segura propuesta (no aplicada)

- Decidir primero el alcance comercial: excluir el agua de red del catálogo o vender **agua embotellada** con botella visible.
- Si se mantiene en venta, asignar un sprite dedicado de botella de agua; si no existe, crearlo con el estándar de arte vigente. No reutilizar leche.
- Corregir `m_Name` y la etiqueta visible; preservar el GUID del `.asset` y el ID interno para no romper guardados.
- Si se excluye del catálogo, ocultarla por datos/presentación, no borrar el ID sin migración.
- No modificar `ing_leche.png`.

#### Prueba visual mínima y PASS

1. Abrir mercado del teléfono, inventario y carrito; comprar el artículo.
2. **PASS:** el icono es una botella de agua claramente distinta de la leche, la etiqueta dice agua/agua embotellada, la compra funciona y el guardado conserva el ID.

---

## 3. Evidencia transversal y prioridades

### Personajes: referencias crudas vs. normalizadas

- **22** `CharacterSO` con sprites usan hojas en `Assets/_Projet/Generated/CharacterSprites/.../movimientos_rnormal_normalized.png`.
- **6** usan hojas crudas: zack, nico, mauricio, rafa, seba y nikol.
- **8** no tienen sprites (`amelia`, `bruno`, `elena`, `lucas`, `marina`, `sofia`, `tomas`; además de otros perfiles sin movimiento). No se evaluaron como defecto de esta auditoría.
- El caso más grave es zack/nico: el rect de 256 px contiene dos personajes. El segundo caso es la falta de padding/anclaje en las otras cuatro hojas.

### Prioridad sugerida

1. **P0 — VDC-UAT-027 / 019:** corregir el corte 8→4 de zack y nico y reasignar los seis SO; es el defecto que más afecta la lectura del personaje en menú y mundo.
2. **P1 — VDC-UAT-044 / 050:** corregir referencias de chucrut, té y agua; son errores de datos con impacto directo en tienda e inventario.
3. **Inspección visual — VDC-UAT-024 / 025 / 045:** confirmar en Game View antes de tocar arte; no hay evidencia estática suficiente para reescribir sprites.
4. **NOT_RUN — VDC-UAT-026:** auditar fuentes y zoom máximo antes de decidir redibujo.

---

## 4. Limitaciones

- No se ejecutó Unity, Play Mode, build ni tests de runtime.
- No se hizo una auditoría exhaustiva de prefabs, escenas, materiales ni de todos los `CanvasGroup`/`SpriteRenderer`; la causa de 024 queda como hipótesis.
- No se auditó el arte exterior de 026 ni su zoom máximo.
- El análisis de halo blanco no separa automáticamente uniforme blanco, brillos y contorno intencional; requiere inspección visual.
- Los conteos de alfa se basan en las hojas analizadas; no sustituyen una prueba en Game View.
- No se aplicó ninguna corrección. Este informe es la única escritura realizada.

## 5. Veredicto

**No procede declarar cerradas las ocho tarjetas.**

- **4** tienen defecto estático confirmado y corregible sin ejecutar el juego: **019, 027, 044, 050**.
- **3** requieren inspección visual antes de decidir: **024, 025, 045**.
- **1** no fue auditada: **026**.

La corrección de personajes debe hacerse por personaje y con contacto visual aprobado; la de ingredientes debe preservar GUIDs e IDs de guardado. No se autoriza reemplazo masivo de arte ni generación de placeholders.

---

**Ruta de este informe:** `Assets/_Projet/Documentation/QA/UAT/20261020/Agente-Arte/informe_triage.md`
