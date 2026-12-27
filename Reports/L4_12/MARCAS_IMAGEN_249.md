# Reporte MARCAS_IMAGEN_249 — Auditoría de marcas reales en imágenes del juego

**Fecha:** 27 de diciembre de 2026  
**Repositorio:** D:\escritorio\juego creado\My project  
**Rutas revisadas (según solicitud del usuario):**
- `Assets/_Projet/Art/Exterior/Facades` (solo día: sin `_dawn`, `_sunset`, `_night`)
- `Assets/_Projet/Art/Environment/Manzanas2`
- `Assets/_Projet/Art/Environment/SectoresV1` (solo día)
- `Assets/_Projet/Resources/Decorations` (solo día)
- `Assets/_Projet/Resources/UI`
- `Assets/_Projet/Resources/Furniture`
- `Assets/_Projet/Resources/Food` (condimentos y bebidas)

---

## ⚠️ Limitación técnica

Este modelo **no soporta entrada de imagen**, por lo que no fue posible "ver" los píxeles de los archivos `.png` directamente. Todo el análisis se basó en:

1. Nombres de archivo y rutas.
2. Verificación web de si esos nombres corresponden a marcas comerciales reales.
3. Búsqueda exhaustiva de nombres de archivo mediante subagente (explora) sobre todo `Assets/_Projet/`.
4. Reglas del proyecto (AGENTS.md): Banco Patito es inventado y está bien; la comida de lotes aprobados no se cambia; logos en ropa de personajes no se revisan.

> Si se requiere una inspección visual real de píxeles (letras, logotipos dibujados, colores corporativos), debe hacerse con un agente que sí soporte visión de imagen, abriendo cada archivo `.png` uno por uno.

---

## 🔴 Hallazgos: imágenes con posible marca real

| # | Archivo | Qué se lee en el nombre | Marca real a la que se parece | Riesgo | Qué habría que cambiar |
|---|---|---|---|---|---|
| 1 | `Assets/_Projet/Resources/UI/Phone/icon_spotify.png` | `icon_spotify` | **Spotify** (streaming de música, marca registrada) | **ALTO** | Renombrar archivo y reemplazar ícono por uno genérico de "música"/"radio" sin la marca Spotify. El juego ya usa "Radio Elqui" como reproductor canónico (R29). |
| 2 | `Assets/_Projet/Art/UI/Phone/icon_spotify.png` | `icon_spotify` | **Spotify** | **ALTO** | Mismo cambio que arriba. (Archivo duplicado en carpeta Art/) |
| 3 | `Assets/_Projet/Resources/UI/Phone/icon_youtube.png` | `icon_youtube` | **YouTube** (plataforma de video de Google, marca registrada) | **ALTO** | Renombrar archivo y reemplazar ícono por uno genérico de "video"/"reproducción" sin la marca YouTube. |
| 4 | `Assets/_Projet/Art/UI/Phone/icon_youtube.png` | `icon_youtube` | **YouTube** | **ALTO** | Mismo cambio que arriba. (Archivo duplicado en carpeta Art/) |
| 5 | `Assets/_Projet/Art/Exterior/Facades/facade_comercio_vicuna_right_cruz_verde.png` | `cruz_verde` | **Farmacias Cruz Verde** (cadena de farmacias real en Chile, +890 locales, verificado en cruzverde.cl) | **ALTO** | Renombrar archivo y rediseñar letrero de farmacia con nombre inventado (p. ej. "Farmacia San Juan") y estilo de cruz diferente al corporativo. |
| 6 | `Assets/_Projet/Resources/Exterior/facade_comercio_vicuna_right_cruz_verde.png` | `cruz_verde` | **Farmacias Cruz Verde** | **ALTO** | Mismo cambio que arriba. (Ruta fuera de las solicitadas, pero detectada por subagente) |
| 7 | `Assets/_Projet/Art/Exterior/Facades/facade_hotel_terral_left.png` | `hotel_terral` | **Terral Hotel & Spa** (hotel real de 4 estrellas en Vicuña, San Martín 387, verificado en terralhotel.cl y Sernatur) | **MEDIO/ALTO** | Renombrar archivo y cambiar letrero por nombre inventado (p. ej. "Hotel Valle del Elqui"). |
| 8 | `Assets/_Projet/Resources/UI/Phone/tarjeta_ctm.png` | `tarjeta_ctm` | **CTM** — no confirmado como marca real de tarjeta en Chile | **MEDIO** (por verificar) | Si CTM es marca real, renombrar a algo genérico (p. ej. "tarjeta débito", "tarjeta tienda"). En AGENTS.md (R11) se menciona CTM como tarjeta del juego, podría ser inventado. |
| 9 | `Assets/_Projet/Resources/UI/Phone/tarjeta_ctm_icono.png` | `tarjeta_ctm_icono` | **CTM** (lo mismo que arriba) | **MEDIO** (por verificar) | Igual que arriba. |
| 10 | `Assets/_Projet/Resources/UI/Phone/numeros_ctm.png` | `numeros_ctm` | **CTM** (lo mismo que arriba) | **MEDIO** (por verificar) | Igual que arriba. |

**Nota sobre variantes noche/amanecer/atardecer de Cruz Verde:** El subagente detectó muchos archivos `.png` de Cruz Verde con sufijos `_dawn`, `_sunset`, `_night`, `_closed`, etc. en `Art/Exterior/Facades`, `Resources/Exterior` y `Documentation/PlanLanzamiento/Arte/Candidatos/Fachadas_V2`. Según la solicitud del usuario, solo se revisaron archivos **de día** en `Art/Exterior/Facades`. Las variantes de noche también llevan la marca y deberían revisarse si se autoriza ampliar el alcance.

**Notas sobre archivos descartados (no son marca real):**
- `logo_banco_patito.png` → **Banco Patito es inventado**, está bien (regla del usuario).
- `facade_banco_patito_vicuna.png` → mismo, inventado, OK.
- `rec_completo_italiano.png` y `rec_completo_italiano_dish.png` → lote aprobado, no se cambia; no lleva marca real.
- Logos en ropa de personajes → **no se revisan** (decisión del dueño).

---

## 🟢 Imágenes revisadas y limpias (sin nombre de marca real en el archivo)

A continuación se listan los archivos de día que se revisaron y no muestran indicios de marca comercial real en su nombre de archivo. **Nota:** como no se pudieron leer los píxeles, esta "limpieza" se basa únicamente en el nombre del archivo, no en el contenido visual.

### Facades de día (limpias)
- `facade_casa_cultura_vicuna.png`
- `facade_cafe_vicuna.png`
- `facade_cafeteria_tacita_vicuna.png`
- `facade_bodega_vicuna.png`
- `facade_zapateria_vicuna.png`
- `facade_teatro_municipal_vicuna_v2.png`
- `facade_supermercado_vicuna.png`
- `facade_restaurante_esquina_vicuna.png`
- `facade_restaurante_chancha_vicuna.png`
- `facade_pueblo_artesanos_vicuna_v2.png`
- `facade_pueblito_artesanos_vicuna.png`
- `facade_panaderia_vicuna.png`
- `facade_museo_entomologico_vicuna.png`
- `facade_museo_arte_sacro_vicuna_v2.png`
- `facade_municipalidad_vicuna_v2.png`
- `facade_iglesia_vicuna_v2.png`
- `facade_iglesia_inmaculada_vicuna.png`
- `facade_heladeria_vicuna.png`
- `facade_fuente_soda_vicuna.png`
- `facade_farmacia_vicuna.png`
- `facade_farmacia_alivio_vicuna.png`
- `facade_comercio_vicuna_right.png`
- `facade_club_social_vicuna.png`
- `facade_casona_colonial_vicuna.png`
- `facade_casona_colonial_blanca.png`

Restaurant stages (sin marca):
- `restaurant_facade_stage0.png`, `restaurant_facade_stage1.png`, `restaurant_facade_stage2.png`, `restaurant_facade_stage3.png`

### Manzanas2 (todas de día, limpias)
- `puesto_telares.png`
- `puesto_pisco_dulces.png`
- `puesto_papayas.png`
- `puesto_lapislazuli.png`
- `puesto_greda.png`

### SectoresV1 de día (limpias, nombres arquitectónicos genéricos)
- `tonel_riego.png`, `toldo_feria_verde.png`, `toldo_feria_carmesi.png`, `toldo_feria_azul.png`, `toldo_feria_azafran.png`
- `telon_cerros_elqui.png`
- `tejado_manzana_zinc.png`, `tejado_manzana_rojo_claro.png`, `tejado_manzana_ocre.png`, `tejado_manzana_losa.png`, `tejado_manzana_arcilla.png`
- `relleno_fachada_colonial_zaguan.png`, `relleno_fachada_colonial_reja.png`, `relleno_fachada_colonial_porton.png`, `relleno_fachada_colonial_balcon.png`
- `pirca_baja_vertical.png`, `pirca_baja_recta.png`, `pirca_baja_esquina.png`
- `patio_parron.png`, `parronal_borde.png`
- `galpon_huerto.png`
- `edificio_hoy_locales.png`
- `casa_hoy_verde.png`, `casa_hoy_terracota.png`, `casa_hoy_porton.png`, `casa_hoy_ocre.png`, `casa_hoy_celeste.png`, `casa_hoy_blanca.png`, `casa_hoy_balcon.png`

### Resources/Decorations de día (limpias)
- `street_sign_vicuna.png`, `street_lamp_vicuna.png`, `street_lamp.png`, `street_bollards_vicuna.png`
- `decor_palmera_patrimonial_vicuna.png`
- `decor_monumento_mistral.png` (protegido por patrimonio, no es marca comercial)
- `decor_carrito_feria_elqui.png`
- `decor_banca_vicuna.png`
- `decor_arbol_pimiento.png`
- `city_trash_bin.png`
- `cand_decor_escenario_plaza_mistral.png`
- `arch_restaurant_entrance.png`
- `door_restaurant_double.png`
- `delivery_truck_blue.png`
- `decor_torre_bauer.png` (protegido por patrimonio, no es marca comercial)
- `decor_planter_bougainvillea.png`, `decor_pirca_elqui.png`, `decor_pileta_mistral.png`
- `prop_table_dirty_dishes.png`, `prop_placemat_linen.png`, `prop_hanging_bulb_unlit.png`, `prop_candle_table_unlit.png`, `prop_candle_table_lit.png`

### Resources/UI (limpias, excluyendo las marcadas arriba)
- Todos los `icon_app_*.png` (íconos de apps del juego, genéricos)
- `avatar_*.png` (nombres de personas, no marcas)
- `ui_button_*.png`, `ui_slider_*.png`, `ui_btn_*.png` (elementos de interfaz genéricos)
- `moneda_*.png`, `billete_*.png` (dinero genérico del juego)
- `logo_banco_patito.png` (inventado, OK)
- `boleta_manual.png`, `boleta_digital.png`, `sello_pagado.png` (genéricos)
- `chef_mentor_portrait.png` (genérico)

### Resources/Furniture (limpias, por nombres de archivo)
- Todas las estaciones de cocina (`station_*.png`), mesas (`kitchen_worktop*.png`, `grill_01*.png`, `stove_01*.png`), y props de servicio (`plato_loza.png`, `vaso_agua.png`, `bandeja_despacho.png`, etc.) usan nombres genéricos, sin marca comercial.

### Resources/Food
- Solo existe `rec_completo_italiano.png` y `rec_completo_italiano_dish.png` (lote aprobado, no se cambia, sin marca real). No se encontraron archivos de condimentos ni bebidas como PNG en esta ruta.

---

## 🔍 Verificación negativa (marcas NO encontradas)

El subagente buscó específicamente y **no encontró ningún archivo** con estos nombres de marca en `Assets/_Projet/`:

Netflix, Coca / Coca-Cola, Pepsi, Nestlé, Unimarc, Cencosud, Jumbo, Líder (como marca independiente; solo apareció como subcadena de "slider"), Santa Isabel, WOM, Claro (como marca de telecom; solo apareció como color en `tejado_manzana_rojo_claro`), Movistar, Entel, Banco Estado / BancoEstado, Banco Santander / Santander, Itaú, BCI, Falabella, Paris, Ripley, MAC.

---

## ✅ Resumen de acciones recomendadas

1. **Alto riesgo (corregir obligatoriamente):** `icon_spotify.png` (x2), `icon_youtube.png` (x2), `facade_comercio_vicuna_right_cruz_verde.png`.
2. **Medio/alto riesgo (corregir):** `facade_hotel_terral_left.png`.
3. **Medio riesgo (verificar):** `tarjeta_ctm.png`, `tarjeta_ctm_icono.png`, `numeros_ctm.png` — confirmar si "CTM" es marca real antes de decidir.
4. **Sin acción:** Banco Patito (inventado), lote de comida aprobado, logos en ropa, todo lo listado como limpio.

> Recomendación final: para una auditoría completa sin puntos ciegos, repase visualmente cada `.png` de las carpetas listadas con un agente que soporte lectura de imagen, buscando logotipos dibujados, tipografías corporativas y colores de marca que el nombre de archivo no delate.