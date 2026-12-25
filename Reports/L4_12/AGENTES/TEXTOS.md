# Revisión ortográfica de textos visibles para el jugador (L4_12)

**Solo informe: no se editó ningún archivo del juego.** Tabla de hallazgos con texto actual y texto propuesto.
Fecha: 2026-12-25.

**Alcance revisado**
- `Assets/_Projet/Scripts/UI/**/*.cs` (excepto `PhoneUIController*.cs` y `ExpansionConstructionSequence.cs`, en manos de otro agente).
- `Assets/_Projet/Scripts/Customers/*.cs`, `Assets/_Projet/Scripts/Managers/TutorialManager.cs`, `Assets/_Projet/Scripts/Phone/**/*.cs`.
- `Assets/_Projet/Resources/Narrative/customer_dialogue_catalog.asset`, `Resources/Narrative/customer_moments_catalog/*.asset`, `Resources/DialogueModifiers/*.asset`, `Resources/NPC/*.asset`, `Resources/NarrativeV8/Profiles/*.json` y `FullProfiles/*.json`.
- Además (misma revisión, textos de Resources visibles en tienda): `Resources/Vendors/*.asset`, `Resources/Furniture/*.asset`.

**Qué NO se consideró error** (y por lo tanto no aparece en la tabla): comentarios `///` y `//`, `Debug.Log/LogWarning/LogError`, tooltips de editor, `[Header]`, identadores/rutas, nombres propios, modismos chilenos y estilo coloquial de chats ("Wena", "nomás", "lukas", "recomendai", "xd", "Jajaja").

---

## Tabla de hallazgos

| Archivo | Línea | Texto actual | Texto propuesto | Gravedad |
|---|---|---|---|---|
| `Resources/NarrativeV8/FullProfiles/sebas.json` | 1279 | `¿? mejor encendamos los equipos con calma y orden.` | `Mejor encendamos los equipos con calma y orden.` (si era pregunta: `¿Mejor encendamos los equipos con calma y orden?`) | alta |
| `Resources/NarrativeV8/FullProfiles/sebas.json` | 2127 | `¿? de noche hasta las comandas parecen más misteriosas.` | `De noche hasta las comandas parecen más misteriosas.` | alta |
| `Resources/NarrativeV8/FullProfiles/sebas.json` | 3394 | `¿? revisemos si la comida puede guardarse o no.` | `Revisemos si la comida puede guardarse o no.` | alta |
| `Resources/NarrativeV8/FullProfiles/sebas.json` | 4096 | `¿? no hace falta decidir ahora, queda a tu elección.` | `No hace falta decidir ahora, queda a tu elección.` | alta |
| `Resources/NarrativeV8/FullProfiles/sebas.json` | 4527 | `¿? qué locura de turno, todos llegaron al mismo tiempo.` | `Qué locura de turno, todos llegaron al mismo tiempo.` | alta |
| `Resources/NPC/npc_condimentos.asset` | 22 | `Aromas y sabores tradicionales del Valle de Elqui: comino, oregano y aji de color para tus recetas maestras.` | `Aromas y sabores tradicionales del Valle de Elqui: comino, orégano y ají de color para tus recetas maestras.` | media |
| `Resources/Vendors/vendor_condimentos.asset` | 20 | `Oregano del Elqui` | `Orégano del Elqui` | media |
| `Resources/Vendors/vendor_condimentos.asset` | 34 | `Aji de Color` | `Ají de Color` | media |
| `Resources/Furniture/wall_kitchen_brick.asset` | 32 | `Pared rustica de ladrillo a la vista con repisa de madera noble con frascos de especias, oregano y merken elquino.` | `Pared rústica de ladrillo a la vista con repisa de madera noble con frascos de especias, orégano y merkén elquino.` | media |
| `Scripts/Phone/CustomRadioManager.cs` | 332 | `3. Toca el boton 'REESCANEAR CARPETA'.` | `3. Toca el botón 'REESCANEAR CARPETA'.` | media |
| `Scripts/Phone/CustomRadioManager.cs` | 334 | `Ubicacion actual:` | `Ubicación actual:` | media |
| `Scripts/Phone/CustomRadioManager.cs` | 331 | `2. En el juego, abre el Teléfono -> MÚSICA -> RADIO PERSONALIZADA.` | `2. En el juego, abre el Teléfono → MÚSICA → RADIO PERSONALIZADA.` | baja |
| `Scripts/UI/MicrowaveUI.cs` | 108 | `Descongela carnes y verduras ultracongeladas al instante (1.4s) para cocinarlas de inmediato en hornos y fogones.` | `Descongela carnes y verduras ultracongeladas al instante (1,4 s) para cocinarlas de inmediato en hornos y fogones.` | baja |
| `Resources/DialogueModifiers/dialogue_mod_lucas.asset` | 22 | `Directo, chef: ¿qué mueble, queso o herramienta necesita? Tengo todo a mano.` | `Directo, chef: ¿qué mueble o herramienta necesita? Tengo todo a mano.` (Lucas vende muebles y puertas: el "queso" parece copia de otra línea; ver Observaciones) | media |

### Minúscula después de `¿` al inicio de la frase (29 casos) — gravedad: media

| Archivo | Línea | Texto actual | Texto propuesto |
|---|---|---|---|
| `Resources/NarrativeV8/FullProfiles/bastian.json` | 60 | `¿la cocina está abierta? Me dieron ganas de pasar.` | `¿La cocina está abierta? Me dieron ganas de pasar.` |
| `Resources/NarrativeV8/FullProfiles/bastian.json` | 253 | `¿cuál es la especialidad que están preparando? Jaja.` | `¿Cuál es la especialidad que están preparando? Jaja.` |
| `Resources/NarrativeV8/FullProfiles/bastian.json` | 4513 | `¿te refieres a la receta o a la mesa reservada? Jaja.` | `¿Te refieres a la receta o a la mesa reservada? Jaja.` |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 58 | `¿la cocina está abierta? Me dieron ganas de pasar, Listo.` | `¿La cocina está abierta? Me dieron ganas de pasar, listo.` (ver fila siguiente) |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 619 | `¿podrías revisar la mesa cuando tengas un segundo?` | `¿Podrías revisar la mesa cuando tengas un segundo?` |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 717 | `¿alcanzamos a sacar esto antes de que me retire?` | `¿Alcanzamos a sacar esto antes de que me retire?` |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 2101 | `¿habrá once especial para celebrar?` | `¿Habrá once especial para celebrar?` |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 3517 | `¿ese plato viene del congelador? Entonces toca descongelar.` | `¿Ese plato viene del congelador? Entonces toca descongelar.` |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 4000 | `¿preparaste un menú especial para el evento?` | `¿Preparaste un menú especial para el evento?` |
| `Resources/NarrativeV8/FullProfiles/diego_vallenar.json` | 58 | `¿la cocina está abierta? Me dieron ganas de pasar.` | `¿La cocina está abierta? Me dieron ganas de pasar.` |
| `Resources/NarrativeV8/FullProfiles/diego_vallenar.json` | 244 | `¿cuál es la especialidad que están preparando?` | `¿Cuál es la especialidad que están preparando?` |
| `Resources/NarrativeV8/FullProfiles/diego_vallenar.json` | 2411 | `¿está todo para recibir al primer cliente?` | `¿Está todo para recibir al primer cliente?` |
| `Resources/NarrativeV8/FullProfiles/diego_vallenar.json` | 3964 | `¿preparaste un menú especial para el evento?` | `¿Preparaste un menú especial para el evento?` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 213 | `¿hay una porción más pequeña para la once?` | `¿Hay una porción más pequeña para la once?` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 474 | `¿cuánto falta para completar la barra? Mientras tanto, me quedo en la mesa.` | `¿Cuánto falta para completar la barra? Mientras tanto, me quedo en la mesa.` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 490 | `¿cuánto falta para completar la barra? Con eso me entretengo mientras espero.` | `¿Cuánto falta para completar la barra? Con eso me entretengo mientras espero.` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 522 | `¿mi comanda sigue en la lista de pendientes? xd.` | `¿Mi comanda sigue en la lista de pendientes? xd.` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 656 | `¿cuánto falta para completar la barra? Ojalá no se nos pase el tiempo.` | `¿Cuánto falta para completar la barra? Ojalá no se nos pase el tiempo.` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 806 | `¿cuánto falta para completar la barra? Estoy a punto de irme, así que avísame.` | `¿Cuánto falta para completar la barra? Estoy a punto de irme, así que avísame.` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 822 | `¿cuánto falta para completar la barra? Quedan pocos segundos para decidir.` | `¿Cuánto falta para completar la barra? Quedan pocos segundos para decidir.` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 2982 | `¿viste el dibujo del ingrediente que aparece ahí?` | `¿Viste el dibujo del ingrediente que aparece ahí?` |
| `Resources/NarrativeV8/FullProfiles/maty_hermano.json` | 197 | `¿qué me recomendai si tengo hambre de verdad?` | `¿Qué me recomendai si tengo hambre de verdad?` (se conserva el modismo) |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 476 | `¿habrá algún indicador del tiempo restante? Mientras tanto, me quedo en la mesa.` | `¿Habrá algún indicador del tiempo restante? Mientras tanto, me quedo en la mesa.` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 492 | `¿habrá algún indicador del tiempo restante? Con eso me entretengo mientras espero.` | `¿Habrá algún indicador del tiempo restante? Con eso me entretengo mientras espero.` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 657 | `¿habrá algún indicador del tiempo restante? Ojalá no se nos pase el tiempo.` | `¿Habrá algún indicador del tiempo restante? Ojalá no se nos pase el tiempo.` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 805 | `¿habrá algún indicador del tiempo restante? Estoy a punto de irme, así que avísame.` | `¿Habrá algún indicador del tiempo restante? Estoy a punto de irme, así que avísame.` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 821 | `¿habrá algún indicador del tiempo restante? Quedan pocos segundos para decidir.` | `¿Habrá algún indicador del tiempo restante? Quedan pocos segundos para decidir.` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 1779 | `¿el mapa marca las pistas o hay que explorar? Léelo bien antes de aceptar.` | `¿El mapa marca las pistas o hay que explorar? Léelo bien antes de aceptar.` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 3031 | `¿el mapa marca las pistas o hay que explorar? Quizás el recetario tenga una pista más.` | `¿El mapa marca las pistas o hay que explorar? Quizás el recetario tenga una pista más.` |

*Nota de la fila `dana.json:58`: además de la mayúscula tras `¿`, la palabra `Listo.` va con mayúscula injustificada tras una coma (`pasar, Listo.`) → `pasar, listo.` (gravedad baja).*

### Pregunta sin signo `¿` de apertura (6 casos) — gravedad: media

| Archivo | Línea | Texto actual | Texto propuesto |
|---|---|---|---|
| `Resources/NarrativeV8/FullProfiles/andrea.json` | 58 | `Ya, la cocina está abierta? Me dieron ganas de pasar, sí?` | `Ya, ¿la cocina está abierta? Me dieron ganas de pasar, sí?` |
| `Resources/NarrativeV8/FullProfiles/conny.json` | 4221 | `Y la cebolla? La compraste ya?` | `¿Y la cebolla? ¿La compraste ya?` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 58 | `Wena, la cocina está abierta? Me dieron ganas de pasar, o no?` | `Wena, ¿la cocina está abierta? Me dieron ganas de pasar, o no?` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 640 | `Cuánto falta para completar la barra? Podrías revisar mi número de pedido?` | `¿Cuánto falta para completar la barra? ¿Podrías revisar mi número de pedido?` |
| `Resources/NarrativeV8/FullProfiles/nikol.json` | 3572 | `Ese plato viene del congelador? Entonces toca descongelar, qué bonito, sí?` | `¿Ese plato viene del congelador? Entonces toca descongelar, qué bonito, sí?` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 641 | `Habrá algún indicador del tiempo restante? Podrías revisar mi número de pedido?` | `¿Habrá algún indicador del tiempo restante? ¿Podrías revisar mi número de pedido?` |

### Exclamación sin signo `¡` de apertura (18 casos) — gravedad: media

| Archivo | Línea | Texto actual | Texto propuesto |
|---|---|---|---|
| `Resources/NarrativeV8/FullProfiles/bastian.json` | 2304 | `Siii! Qué servicio! Vuela esa cocina!` | `¡Siii! ¡Qué servicio! ¡Vuela esa cocina!` |
| `Resources/NarrativeV8/FullProfiles/andrea.json` | 2271 | `A ver, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡A ver, mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/belial.json` | 2223 | `Ya, compa, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Ya, compa, mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/dana.json` | 2254 | `Ya, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Ya, mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/erin.json` | 2271 | `Mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 838 | `Se nota que le pusieron cariño a la presentación, precioso, qué rico!` | `¡Se nota que le pusieron cariño a la presentación, precioso, qué rico!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 1942 | `Hola! La radio puede cambiar de proveedor si una canción falla, qué rico!` | `¡Hola! La radio puede cambiar de proveedor si una canción falla, ¡qué rico!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 2062 | `Feliz cumpleaños, chef! Que no falte la torta!` | `¡Feliz cumpleaños, chef! ¡Que no falte la torta!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 2212 | `Esto es un espectáculo! Esa cocina está volando!` | `¡Esto es un espectáculo! ¡Esa cocina está volando!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 3066 | `! No todas las pruebas funcionan, pero esta quedó buena, precioso!` | `¡No todas las pruebas funcionan, pero esta quedó buena, precioso!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 4411 | `Vi a dos personas discutiendo cuál empanada es mejor, precioso, qué rico!` | `¡Vi a dos personas discutiendo cuál empanada es mejor, precioso, qué rico!` |
| `Resources/NarrativeV8/FullProfiles/jorge.json` | 4662 | `! La próxima pruebo otra cosa de la carta, qué rico!` | `¡La próxima pruebo otra cosa de la carta, qué rico!` |
| `Resources/NarrativeV8/FullProfiles/juan.json` | 2278 | `Te explico, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Te explico, mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/nico.json` | 2299 | `Mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/rafa.json` | 2286 | `Ya, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Ya, mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/tori.json` | 2277 | `A ver, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡A ver, mira cómo se mueve esa cocina, está a toda velocidad!` |
| `Resources/NarrativeV8/FullProfiles/zack.json` | 2221 | `YAAA! Qué rápido! Esto está demasiado bueno.` | `¡YAAA! ¡Qué rápido! Esto está demasiado bueno.` |
| `Resources/NarrativeV8/FullProfiles/zack.json` | 2236 | `Oye, mira cómo se mueve esa cocina, está a toda velocidad!` | `¡Oye, mira cómo se mueve esa cocina, está a toda velocidad!` |

---

## Observaciones (contenido, no ortografía) — requieren decisión humana

1. `Resources/DialogueModifiers/dialogue_mod_lucas.asset:22` menciona "queso" y `:23` habla de "bodega" y maduración de quesos, siendo Lucas el vendedor de muebles y puertas (`vendor_lucas.asset`). Parece una línea copiada del comerciante equivocado.
2. `Resources/DialogueModifiers/dialogue_mod_sofia.asset` (líneas 22-24) habla de "especias" y "merkén", mientras `vendor_sofia.asset` vende "Parcela de Cultivo Decorada" y `NPC/npc_sofia.asset:22` habla de "plantas ornamentales, lámparas y faroles". Los tres textos describen rubros distintos para el mismo NPC.
3. `Resources/NPC/npc_condimentos.asset` no tiene `npcName` visible en el escaneo (los demás NPCs sí), conviene verificar el saludo completo del puesto.
4. El archivo `LEEME_COMO_AGREGAR_MUSICA.txt` solo se escribe si no existe (`CustomRadioManager.InitDirectory`), así que aplicar las correcciones de las líneas 331-334 no actualizará el LEEME de partidas ya creadas.

## Fuera del alcance declarado (informativo, no incluido en la tabla principal)

- `Scripts/Narrative/Chapters/Chapter08_ResenasFeedback.cs:113` → `"Buena receta! "` y `:132` → `"Excelente servicio! Recomendado."` (falta `¡`; el texto alimenta las reseñas del cuaderno).
- `Scripts/Narrative/Chapters/Chapter19_TutorialOnboarding.cs:99` → `"Bienvenido a Villa del Chef! Tu objetivo es servir clientes."` (falta `¡`; la documentación indica que este capítulo tiene código sin conectar, conviene verificar si llega a verse).
- Comentarios con mojibake (`pequeÃ±o`, `importaciÃ³n`) en `Scripts/Building/KitchenFurniturePresentation.cs`, `Scripts/Save/SaveData.cs` y `Scripts/Core/Editor/Protocol26Uat.cs`: no son visibles para el jugador.

---

## Qué NO se pudo comprobar

1. **Cobertura por lectura línea por línea.** Los subagentes de escaneo no devolvieron resultados utilizables, así que los ~107 archivos de `Scripts/UI`, los 6 de `Customers`, `TutorialManager.cs` y los 23 de `Phone` se revisaron con búsquedas dirigidas (faltantes de tilde en cadenas, signos de apertura/cierre, mojibake, palabras repetidas, puntuación pegada, texto en inglés visible, etiquetas de botón largas) y no arrojaron hallazgos, **no** con una lectura completa palabra por palabra. Es posible que existan erratas puntuales (una coma de más o de menos, un "esta/está" mal usado) que estas búsquedas no detectan.
2. **Diálogos de clientes leídos en su totalidad:** `customer_dialogue_catalog.asset` (945 líneas, 186 `text:`) sí se leyó completo y está limpio; los 30 archivos de `customer_moments_catalog/*.asset` se revisaron por patrón, no leídos uno por uno.
3. **Ancho de botones:** no hay capturas de pantalla disponibles en esta revisión, por lo que no se pudo medir si etiquetas largas (p. ej. `PhoneUIController.cs:3560` "Consultar Carta y Recetas de la Casona", `PauseMenuUI.cs:561` "📍 Mover Pad en Pantalla (Arrastrar)") desbordan su botón en 1920x1080 ni en móvil.
4. **NarrativeV8/FullProfiles y Profiles:** se revisaron por patrón (signos, mayúsculas tras `¿`, palabras sin tilde). No se leyó cada línea de los ~25 JSON, por lo que pueden quedar fallos de sintaxis de frase (sujeto omitido, concordancia) sin detectar.
5. **No se ejecutó Unity ni se compiló nada** (prohibido por la consigna): no hay cambios de código propuestos en este informe, solo texto.
6. **Textos provenientes de otro agente** (`PhoneUIController*.cs`, `ExpansionConstructionSequence.cs`, `QaLaunchOptions.cs`) quedaron excluidos y no fueron revisados.
