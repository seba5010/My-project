# Diseño profundo de sistemas — Villa del Chef (v1, 2026-12-15)

Autor: Dirección (Claude). El propietario pidió cubrir lo que no ve a simple vista. Ejemplo literal: "un poder necesita tiempo, daño, desgaste, tiempo de espera y más áreas que no conozco, por ejemplo misiones, compras o algo que reviva".

Este documento hace dos cosas:

- Fija la **lista de revisión de 16 dimensiones**. Todo sistema debe responderla antes de darse por terminado.
- La aplica completa a los **Milagros**. Luego hace una pasada rápida por los demás sistemas para destapar huecos.

Cada hueco se convierte en tarjeta del plan (`PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`). Ningún agente cierra un sistema sin recorrer esta lista.

---

## 1. Lista de revisión: las 16 dimensiones de un sistema

| # | Dimensión | Pregunta que obliga a responder |
|---|---|---|
| 1 | **Efecto** | ¿Qué cambia exactamente en el juego? ¿Sobre quién recae: jugador, ayudante, clientes, economía o mundo? |
| 2 | **Magnitud** | ¿Cuánto? Valores, multiplicadores y límites. ¿Se apila con otros bonos (estaciones, temporada, maestría)? |
| 3 | **Duración** | ¿Cuánto dura y qué pasa al terminar? |
| 4 | **Costo / desgaste** | ¿Qué se paga? Recursos, fatiga, energía, oportunidad. |
| 5 | **Recarga** | ¿Cada cuánto se puede repetir? ¿Es por elemento o global? |
| 6 | **Obtención** | ¿Cómo se consigue? Hazaña, compra, misión, evento o azar menor. |
| 7 | **Progresión** | ¿Mejora con el tiempo (niveles, maestría)? ¿Tiene techo? |
| 8 | **Enseñanza** | ¿Quién lo explica (Don Mateo, mensaje, teléfono)? ¿Cuándo aparece por primera vez? |
| 9 | **Interfaz y feedback** | Botón, estados, cuenta regresiva, sonido, partículas, aura del personaje. Cumplir R10/R14/R22/R27/R28. |
| 10 | **Misiones** | ¿Qué misiones lo usan o lo premian? |
| 11 | **Economía y compras** | ¿Aparece en la tienda del teléfono, los comerciantes o la recompensa diaria? ¿Hay riesgo de inflación? |
| 12 | **Mundo y tiempo** | ¿Cambia con el día/tarde/noche, las estaciones, el clima, el cierre del restaurante o la plaza? |
| 13 | **Otros actores** | Ayudante, clientes en grupo, comerciantes, modo Chef VS Chef (R35). |
| 14 | **Persistencia** | ¿Qué se guarda y qué no? ¿Qué pasa al cerrar la app a mitad de efecto (R19)? |
| 15 | **Bordes y abuso** | Pausa, teléfono abierto, cambio de escena, doble toque, recarga infinita, guardado corrupto. |
| 16 | **Medición** | ¿Cómo sabemos que es divertido y está balanceado? Tests, QA manual, métricas del resumen del día. |

---

## 2. Aplicación completa: Milagros (tarjeta L3-07)

| # | Decisión | Estado |
|---|---|---|
| 1 Efecto | **Manos Rápidas:** cocina +35%. **Enfoque Total:** preparación +25% y 15% de platos perfectos. **Servicio Impecable:** movimiento +30% y reputación +15%. **Tiempo Lento:** la paciencia de los clientes se gasta a la mitad de velocidad (nunca `Time.timeScale`). | ✅ código + generador |
| 2 Magnitud | Los multiplicadores se consultan en `GetActiveMultiplier` (cocina, movimiento, oro, XP, reputación, costo, paciencia). **Pendiente:** decidir si se multiplican con Frenzy y temporada o tienen tope; propuesta: tope ×1,6 total en velocidad de cocina. | ⚠ tarjeta L3-07b |
| 3 Duración | 15–20 s; Tiempo Lento 12 s (más fuerte = más corto). | ✅ |
| 4 Desgaste | Fatiga breve de 6–10 s: cocina y movimiento ×0,85, sin castigo económico. No se puede activar otro milagro durante la fatiga (GDD §17.2: "fatiga breve, no penalización larga"). | ✅ código + tests |
| 5 Recarga | Por milagro: 120 s / 180 s / 180 s / 300 s. Se puede usar otro milagro distinto mientras uno recarga. | ✅ |
| 6 Obtención | **Hazañas** (GDD §17.3): 10 clientes → Manos Rápidas; 6 recetas → Enfoque Total; 50 clientes → Servicio Impecable; nivel 8 → Tiempo Lento. El azar solo como bonus menor. Los eventos de temporada pueden regalar milagros (`SeasonManager` ya llama `TryUnlockMiracle`). | ✅ hazañas · ⚠ los milagros previos (fuego_elqui, etc.) no tienen hazaña asignada |
| 7 Progresión | Propuesta: cada 10 usos, el milagro sube de rango I→II→III con −10% de recarga por rango. Techo en rango III. | ⏳ L3-07c (post-1.0 si no alcanza) |
| 8 Enseñanza | Al desbloquear el primero, mensaje de Don Mateo en la esquina (R14): qué hace, que cansa y que recarga. Primera activación guiada. | ⏳ L3-07d (con L2-06 tutorial) |
| 9 Interfaz | Botón abajo-izquierda con estados Disponible/Activo/Fatiga/Recarga; en móvil va sobre el joystick. Íconos de Codex aprobados. **Pendiente:** integrar los íconos a `Art/UI/Miracles`, aura en el personaje (`CharacterMiracleAura` ya existe), sonido de activación propio, toast "¡Milagro desbloqueado!" y un "Milagros" en el teléfono para equipar. | ✅ botón · ⏳ L3-07e |
| 10 Misiones | Nuevas misiones: "Usa un Milagro en hora punta", "Sirve 5 platos durante Manos Rápidas" y una historia del capítulo 2 donde Don Mateo enseña el primer milagro. Requiere un nuevo `QuestType.UseMiracle` emitido en `TryActivateMiracle`. | ⏳ L3-07f |
| 11 Economía | **No se venden milagros** (evita pagar para ganar). Sí se puede vender en el teléfono "Té de cedrón del Elqui", consumible que quita la fatiga al instante (cupo 1 por día). La recompensa diaria puede dar −30 s de recarga. | ⏳ L3-07g (decisión de diseño, revisable por el propietario) |
| 12 Mundo/tiempo | Los milagros solo se activan con el restaurante abierto. De noche siguen funcionando. Si el restaurante cierra con un milagro activo, termina sin fatiga. Las recargas corren con tiempo real de juego (no avanzan en pausa). | ⚠ L3-07h: falta bloquear la activación con el restaurante cerrado |
| 13 Otros actores | **Ayudante:** Servicio Impecable también acelera al ayudante (solo `movespeed`). **Grupos de 5+ (L4-09):** Tiempo Lento afecta a todo el grupo. **Modo VS (R35):** milagros desactivados o simétricos en la arena; la partida individual queda aislada. | ⏳ L3-07i |
| 14 Persistencia | Se guardan los desbloqueados, el equipado y los puntos (`SaveData` ya tenía los campos; no se modificó `SaveData.cs`). No se guarda el efecto activo: cerrar la app con un milagro activo lo pierde sin fatiga, como decisión simple y sin abuso. | ✅ |
| 15 Bordes/abuso | Doble toque: bloqueado por estado. Pausa: usa `Time.time`, no corre en pausa. Teléfono abierto: el botón queda tapado (R14). Cambio de escena: el gestor persiste (`DontDestroyOnLoad`). Ya no existe riesgo de `timeScale` pegado. Desbloqueo idempotente. **Hallazgo:** `MiracleManager` **nunca se instanciaba**; ahora lo crea `RestaurantBootstrap`. | ✅ |
| 16 Medición | 7 tests EditMode de ciclo, hazañas y Tiempo Lento. **Pendiente:** QA Play Mode de una jornada con los 4 milagros, y línea "Milagros usados" en el resumen del día (L3-03). | ⏳ L4-08 |

**Tarjetas nuevas que nacen de esta tabla:** L3-07b a L3-07i. Prioridad 1.0: b, d, e, f, h. Las demás quedan para después de 1.0 salvo que sobre tiempo.

---

## 3. Pasada rápida por los demás sistemas (huecos detectados)

| Sistema | Dimensiones con hueco | Hueco concreto | Tarjeta |
|---|---|---|---|
| **Misiones** | 8, 9, 11 | Falta la celebración al cobrar y el tracker de esquina siempre visible (L2-07/08). Las recompensas no ofrecen variedad de objetos, solo oro y XP. | L2-07, L2-08, nueva L2-09 recompensas variadas |
| **Cocina / quemado** | 6, 10, 15 | "Revivir plato quemado" solo existe en milagros heredados sin hazaña. Decidir si es un objeto comprable (p. ej. "Salsa de rescate") o se elimina. | nueva L3-10 |
| **Clientes / paciencia** | 2, 12, 13 | La paciencia no varía con la hora (almuerzo vs. once) ni con el clima. Los grupos de 5+ no existen (L4-09). | L4-09, nueva L3-11 paciencia por franja |
| **Economía / compras** | 11, 15 | Riesgo de inflación: no hay sumideros de oro tras el nivel 15. Las compras del teléfono no tienen límite diario. Revisar precios contra ventas. | nueva L3-12 balance de economía |
| **Día / tarde / noche** | 12, 9 | 5 controladores con horarios distintos (auditoría de Codex). 226 variantes candidatas listas para revisión. | L6-06 |
| **Ayudante** | 8, 9, 13 | Los mensajes deben ir al jugador, sin popups del ayudante (UAT-008). No tiene progresión ni cansancio. | L4-07, L4-11 |
| **Plaza** | 10, 12, 13 | Sin misiones ni eventos en la plaza (L6-05), sin vida nocturna (faroles OK, falta la gente). | L6-03/04/05 |
| **Granja (huerto)** | 10, 11, 12 | Los cultivos no dependen de la estación. Falta el puente cosecha → receta → misión. | nueva L3-13 |
| **Guardado** | 14, 15 | Las misiones y los milagros ya se guardan; falta un test de "cerrar a mitad de servicio". | L4-12 |
| **Modo VS** | 13 | Bloqueado por R35 hasta certificar la base. Sin cambios. | — |

---

## 4. Cómo se usa este documento

1. Antes de cada tarjeta de sistema, el agente copia la tabla de 16 dimensiones a su entrada de bitácora y marca qué cubre.
2. Dirección rechaza una entrega que deje dimensiones sin respuesta y sin justificación.
3. Las decisiones marcadas como "propuesta" se aplican por defecto. El propietario puede revertirlas.
