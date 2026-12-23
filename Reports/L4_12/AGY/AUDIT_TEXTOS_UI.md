# Auditoría de textos de UI — Villa del Chef (L4_12 / AGY)

- **Fecha**: 2026-12-22
- **Alcance de lanzamiento**: `02_Restaurant` + intro `03_Prologue`, Android y PC.
- **Bloques revisados**: textos visibles al jugador en `Assets/_Projet/Scripts/UI/**`, `Scripts/Managers/TutorialManager.cs` (+ `ContextualTutorialManager.cs`, mismo directorio), controladores del teléfono (`PhoneUIController*.cs`) e intro (`PrologueController.cs`).
- **Criterios**: faltas de ortografía, tildes ausentes, mezcla de inglés y español, mensajes confusos o demasiado largos/truncados para móvil, y topónimos (Vicuña / valle / Elqui) en pantallas que salen en videos.
- **Método**: solo lectura del código fuente. **No se ejecutó Unity**, no se modificó código, arte, escenas ni `QuestSO`, y no se hizo ningún commit.
- **Verificación**: los 12 hallazgos están leídos línea por línea en el archivo indicado; no se reporta nada deducido ni inventado. Las líneas complementarias citadas dentro de un mismo hallazgo fueron abiertas y confirmadas.
- **Fuera de alcance**: cadenas serializadas dentro de `03_Prologue.unity` / `02_Restaurant.unity` y textos de `QuestSO` en `Resources/Quests` (la consigna limita la auditoría a los scripts indicados).

---

## 1. Tabla de hallazgos (12)

| # | Archivo:línea | Texto actual | Texto propuesto | Severidad | Escenario |
|---|---|---|---|---|---|
| 1 | `Scripts/Phone/PhoneShopService.cs:510-511` | `Compra confirmada: {n} producto(s), {u} unidad(es) por {total}. Ya estan en tu inventario.` / `Pedido confirmado: … Llegaran al buzon en 2 minutos reales.` | `Compra confirmada: {n} productos, {u} unidades por {total}. Ya están en tu inventario.` / `Pedido confirmado: … Llegarán al buzón en 2 minutos.` | **Alta** | Teléfono > Tienda > "Confirmar compra del carrito" (mensaje de estado en pantalla) |
| 2 | `Scripts/Phone/PhoneShopService.cs:403` (también `:381`, `:415`, `:420`, `:426`, `:498`) | `El carrito esta vacio. Agrega productos desde la tienda.` (+ `Ya se esta procesando el carrito.`, `…que ya no esta en el catalogo.`, `…Quitalo del carrito…`, `Cantidad o precio no valido…`, `Fallo el guardado. Se revirtio la compra…`) | `El carrito está vacío. Agrega productos desde la tienda.` (y tildes en los otros 5: *está, procesando, catálogo, Quítalo, válido, Falló, revirtió*) | **Alta** | Teléfono > Carrito: cualquier error o confirmación de compra |
| 3 | `Scripts/UI/StoryCampaignUI.cs:160` (también `:162`, `:164`) | `CRONICAS DE VILLA DEL CHEF … desbloquear cada capitulo.` (+ `…reputacion y recuerdos…`, `Otono - Semana de la Cocina Chilena`) | `CRÓNICAS DE VILLA DEL CHEF … desbloquear cada capítulo.` (+ `reputación`, `Otoño`) | **Alta** | Teléfono > Misiones > "Libro de Historias", pestañas Actos / Progreso / Calendario |
| 4 | `Scripts/UI/PhoneUIController.Multijugador.cs:34` (también `:66-67`) | `Chef VS Chef QA: … "Bloqueado (R35)"` (+ `Requiere certificación 100% base (puedes activar QA Playtest aquí para revisar).`, botón `ACTIVAR QA PLAYTEST VS`) | `Modo Chef VS Chef: disponible próximamente` (+ `Se habilita en una actualización futura.`, botón `MÁS TARDE`) | **Alta** | Teléfono > app Multijugador (jerga interna + inglés al jugador) |
| 5 | `Scripts/UI/PhoneUIController.MusicUnified.cs:202` (también `:554` y `Scripts/UI/Music/InGameMusicJukeboxUI.cs:140`) | botón `Play` (junto a `Pausar` / `Cargando`) y `▶ Play` en el jukebox del restaurante | `Reproducir` / `▶ Reproducir` | **Media** | Teléfono > Radio Elqui (lista y controles) y HUD del restaurante (jukebox) |
| 6 | `Scripts/Managers/ContextualTutorialManager.cs:120` | `Subir de nivel desbloquea nuevas recetas en el recetario, equipamiento para el restaurante y opciones comerciales en los puestos de la villa.` | `Subir de nivel desbloquea nuevas recetas en el recetario, mobiliario y equipo para tu restaurante.` | **Media** | `02_Restaurant`: banner flotante "📈 NIVELES Y PROGRESIÓN" al subir de nivel (en el lanzamiento no existen puestos de la villa) |
| 7 | `Scripts/Managers/TutorialManager.cs:226` | `Toca la mesa para tomar el pedido. Retira el plato y sirve en la mesa. Avanzas al cobrar.` | `Toca la mesa para tomar el pedido. Cuando el plato esté listo, retíralo de la estación y sírvelo en la mesa; al cobrar avanzarás.` | **Media** | `02_Restaurant`: panel del tutorial, paso 3 "Servicio al Comensal" |
| 8 | `Scripts/UI/PrologueController.cs:539` | `…Con tu {outfitDesc}, el restaurante está listo para su preparación.\n\nRevisa la cocina, planifica tus compras y abre cuando lo decidas.` | `…Con tu {outfitDesc}, el restaurante está listo para abrir.\n\nRevisa la cocina, planifica tus compras y ábrelo cuando quieras.` | **Media** | `03_Prologue`: pantalla final de bienvenida (paso 5), presente en videos de introducción |
| 9 | `Scripts/UI/PhoneUIController.cs:1411` | `if (desc.Length > 42) desc = desc.Substring(0, 41).TrimEnd() + "…";` → objetivos partidos a la mitad, p. ej. `Busca fragmentos de recetas oc… (1/3)` | Objetivo completo en 2 líneas, cortado en límite de palabra y sin truncar a 41 caracteres | **Media** | Teléfono > Inicio, widget "PRÓXIMO OBJETIVO" (desbordes/truncado en móvil) |
| 10 | `Scripts/UI/RecipeMasteryUI.cs:601` | `📜 Requiere encontrar {n} fragmentos de recetas ocultos en el valle.` | `📜 Requiere encontrar {n} fragmentos de recetas ocultos en el restaurante.` | **Media** | `02_Restaurant`: modal MAESTRÍA, receta bloqueada por fragmentos (con ciudad bloqueada las 3 pistas están en el restaurante, `RecipeDiscoveryWorldBootstrap.cs:113-120`) |
| 11 | `Scripts/UI/PhoneUIController.cs:3210` (también `:3298`, `:3347-3349`) | `Vicuña · Valle de Elqui, Chile` (+ `Jornada en Vicuña`, cita `…la historia del Elqui` / `— Casona Gastronómica de Vicuña`) | `Restaurante Villa del Chef` (+ `Jornada de servicio`, cita sin topónimo: `…la historia de la casa`) | **Baja** | Teléfono > Mi perfil (pantalla habitual en videos de juego) |
| 12 | `Scripts/UI/PhoneUIController.cs:2366` (también `Scripts/Phone/PhoneShopService.cs:366`) | `Llegan al buzón en 120 s` y comparación `Directo $X vs Paquete $Y (+120 s)` | `Llegan al buzón en 2 min` y `Directo $X / Paquete $Y (+2 min)` | **Media** | Teléfono > Tienda > tarjeta "Modo de entrega" y comparación del carrito (el tutorial dice "2 min", `TutorialManager.cs:43`) |

---

## 2. Arreglo sugerido por hallazgo (2 líneas)

1. **`PhoneShopService.cs:510-511`**: cambiar `producto(s)` / `unidad(es)` por plural fijo (`productos`, `unidades`) y reponer tildes (`están`, `Llegarán`, `buzón`); en `:511` sustituir `2 minutos reales` por `2 minutos`. Es el primer mensaje que ve el jugador tras comprar.
2. **`PhoneShopService.cs:403` (+381, 415, 420, 426, 498)**: reponer tildes en bloque — `está`, `vacío`, `procesando`, `catálogo`, `Quítalo`, `válido`, `Falló`, `revirtió`. Todo el grupo se muestra por `SetStatus(result)` (`PhoneUIController.cs:2530`) y por `AddInfoText("Revisa tu carrito: " + reason)` (`PhoneUIController.cs:2411`).
3. **`StoryCampaignUI.cs:160`**: corregir `CRONICAS` → `CRÓNICAS` y `capitulo` → `capítulo`; en `:162` `reputacion` → `reputación` y en `:164` `Otono` → `Otoño`. El `Text` inicial de cada pestaña nunca se destruye (`RuntimeContent`, línea 179), así que el texto queda visible al abrir el libro.
4. **`PhoneUIController.Multijugador.cs:34`**: eliminar `QA` y `(R35)` del texto del jugador, dejando `Modo Chef VS Chef: disponible próximamente`; en `:66-67` reemplazar `certificación 100% base` y `QA PLAYTEST` por lenguaje de jugador (`Se habilita en una actualización futura` / `MÁS TARDE`), conservando el código de QA solo en comentarios.
5. **`MusicUnified.cs:202`**: sustituir `Play` por `Reproducir`; aplicar lo mismo en `:554` (`MusicButton(buttons, "Play", …)`) y en `InGameMusicJukeboxUI.cs:140` (`"▶ Play"` → `"▶ Reproducir"`), cumpliendo R29 (Radio Elqui íntegramente en español).
6. **`ContextualTutorialManager.cs:120`**: quitar `los puestos de la villa` porque con el lanzamiento solo-restaurante no existen y el mensaje guía a algo inaccesible; dejar la mención a comercios para cuando `CityAccessConfig.IsCityAccessAllowed` sea verdadero (patrón ya usado en `:94-101`).
7. **`TutorialManager.cs:226`**: reescribir la frase telegráfica `Avanzas al cobrar` como instrucción completa con verbo (`al cobrar avanzarás`) y precisar de dónde se retira el plato (`de la estación`), evitando la ambigüedad de "sirve en la mesa" sin origen.
8. **`PrologueController.cs:539`**: `listo para su preparación` no expresa nada; usar `listo para abrir` (el restaurante inicia cerrado, línea 563). Este texto es el cierre del prólogo `03_Prologue` y es el que aparece en los videos de introducción.
9. **`PhoneUIController.cs:1411`**: ampliar el corte a 60 caracteres partiendo en límite de palabra (`TrimEnd` sobre el último espacio) y subir a 2 líneas la altura del `Text` del widget; así no se cortan palabras a la mitad (regla R27: sin textos truncados).
10. **`RecipeMasteryUI.cs:601`**: con la ciudad bloqueada los fragmentos se esconden en el comedor/despensa del restaurante (`RecipeDiscoveryWorldBootstrap.cs:113-120`), por lo que `en el valle` es incorrecto en el lanzamiento; usar `en el restaurante` (mismo criterio ya aplicado en `PhoneUIController.RecipeBook.cs:304`).
11. **`PhoneUIController.cs:3210`**: reemplazar el bloque de topónimos de la ficha de perfil (`:3210`, `:3298`, `:3347-3349`) por textos neutros de la casa; si el propietario prefiere mantener la marca territorial Vicuña/Elqui en estas pantallas, debe confirmarlo expresamente antes de tocar nada.
12. **`PhoneUIController.cs:2366`**: unificar la unidad de entrega a `2 min` (constante `PhoneShopPricing.DeliverySeconds = 120` convertida a minutos) también en `PhoneShopService.cs:366` (`(+120 s)` → `(+2 min)`), para que el jugador no vea dos unidades distintas para el mismo tiempo.

---

## 3. Notas de cierre

- Los hallazgos 1, 2 y 3 son de ortografía pura (tildes ausentes) y son los de mayor impacto: son mensajes de confirmación y pantallas que el jugador lee con frecuencia.
- Los hallazgos 4 y 5 son la mezcla de inglés y español detectada; el 4 añade jerga de desarrollo (`QA`, `R35`, `Playtest`).
- Los hallazgos 7, 8, 9 y 12 son mensajes confusos o partidos para móvil; el 6 y el 10 guían al jugador a contenido que en el alcance de lanzamiento (solo restaurante) no está disponible.
- Los hallazgos 10 y 11 son los dos casos con topónimos (valle / Vicuña / Elqui) en pantallas que salen en videos; el 11 requiere decisión explícita del propietario (neutralizar o mantener la marca territorial).
