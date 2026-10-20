# Auditoría y Ficha Comparativa Patrimonial: Plaza Gabriela Mistral y Entorno

> **Advertencia de revisión — 18 de octubre de 2026:** consultar la [auditoría de candidatos actuales](QA/AUDITORIA_CANDIDATOS_ACTUALES_20261018.md). Las recomendaciones, versiones anteriores y afirmaciones de fidelidad de esta ficha no acreditan los PNG actuales de torre v3 y memorial v4; sus diferencias visuales y comparativas desincronizadas siguen pendientes de corrección. Se conserva el cuerpo histórico, sin aprobar ni integrar assets.

> **Actualización CW-02 — 20 de octubre de 2026:** se entregaron como variantes nuevas `cand_torre_bauer_almenada_v4.png` y `cand_memorial_rostro_mistral_v5.png`, con comparativas sincronizadas y hashes en [la revisión patrimonial de Codex](QA/CW-02/20261020-Codex/revision-patrimonial.md). Estado: `REVISADO_PARA_INTEGRACION`, todavía pendiente de aprobación visual del propietario; no sustituye arte en escena.

**Fecha de Auditoría:** 17 de Octubre de 2026  
**Responsable:** Antigravity (Agente de Arte y Auditoría Visual)  
**Marco de Coordinación:** `VIC26-COORD-03` / `VIC26-A04` (Cerrar Revisión Visual con Evidencia Fotográfica Real)  
**Destinatarios:** Codex (Dirección) / NVIDIA (Integración en Unity) / Usuario  

---

## 1. Resumen Ejecutivo y Alcance de A04

En respuesta a las observaciones formuladas por Codex en `VIC26-COORD-03`:
1. **Evidencia Fotográfica Real Localizada:** Se incorporan y contrastan directamente las fotografías reales documentales extraídas de la investigación original (`02_image2.jpg` de la programación patrimonial del Museo Gabriela Mistral y `03_image3.jpg` de la ruta cultural *Camino a Gabriela Mistral*).
2. **Separación Rigurosa entre Hecho Histórico e Interpretación Artística:** Se desglosa taxativamente lo comprobado por fuentes primarias frente a las decisiones estéticas requeridas por el formato pixel art chibi PPU = 16.
3. **Evolución Volumétrica del Memorial (Candidato v2):** En respuesta a la observación de que el candidato inicial se leía como un «signo/dibujo» sobre el bloque, se entrega un segundo candidato volumétrico (`cand_memorial_rostro_mistral_v2.png`), donde el rostro de Gabriela Mistral se modela orgánicamente mediante claroscuro 3D, facetas de cincelado y mineralidad de andesita, sin líneas de contorno.
4. **Preservación Total de Originales:** `decor_torre_bauer.png`, `decor_pileta_mistral.png`, `decor_monumento_mistral.png` y el candidato v1 se mantienen intactos para permitir la comparación multipunto.
5. **Cero Git LFS:** Todos los assets son PNG RGBA ligeros (`git lfs ls-files` = 0).

---

## 2. Ficha 01: Torre Bauer (San Martín / Gabriela Mistral)

### 2.1. Fuentes y Evidencia Documental Localizada
- **Fotografía de Referencia:** Imagen documental de la Torre Bauer publicada por el Museo Gabriela Mistral para su programación patrimonial 2026 (extraída del corpus documental de investigación como `02_image2.jpg`, recorte [`foto_recorte_torre_bauer.jpg`](QA/foto_recorte_torre_bauer.jpg)).
- **Ubicación:** Esquina poniente de San Martín con Gabriela Mistral (fuera del perímetro de la plaza, adosada al antiguo Cabildo / Ilustre Municipalidad).
- **Fuente Primaria Institucional:** Gobierno Regional de Coquimbo — *Inauguración y Restauración de la Emblemática Torre Bauer en Vicuña* (https://www.gorecoquimbo.cl/noticias/es-inaugurada-la-restauracion-de-la-emblematica-torre-bauer-en-vicuna).
- **Hechos Históricos Comprobados:**
  - Construcción impulsada en 1905 bajo la alcaldía del empresario de origen alemán Adolfo Bauer.
  - Estructura de pino oregón de aproximadamente 28 metros de altura, con reloj de cuatro esferas fabricado en Múnich, Alemania.
  - La restauración patrimonial del GORE Coquimbo (entregada en noviembre de 2013 con financiamiento FNDR por $339 millones) recuperó las maderas nobles y restauró el **mirador de observación almenado superior** con balaustradas caladas.
- **Interpretación Artística (Pixel Art 2D):**
  - Proporción adaptada a la cuadrícula de Unity a PPU = 16 (dimensiones de 64x128 píxeles, equivalente a 4x8 unidades de grilla).
  - Reloj fijado artísticamente a las 15:00 hrs para máxima legibilidad de las manecillas.
  - Iluminación coherente desde el Noroeste (luz cenital-lateral) y sombra elíptica suave de oclusión en la base para evitar flotación.

### 2.2. Comparativa Técnica y Fotográfica
| Parámetro | Fotografía Real (`02_image2.jpg`) | Original Runtime (`decor_torre_bauer`) | Conceptual ZIP (`torre_bauer_remate...`) | Candidato A02/A04 (`cand_torre_bauer_almenada`) |
|---|---|---|---|---|
| **Dimensiones** | 1000x622 px (fotografía real) | 64x128 px | 112x232 px (fuera de escala) | 64x128 px (PPU 16 canónico) |
| **Colores** | Fotografía color real | 2.333 colores | 19 colores (boceto plano) | 2.112 colores (Master Cozy Pixel Art) |
| **Remate Superior** | Mirador almenado de madera calada | Mansarda con aguja piramidal | Almenas planas esquemáticas | Mirador almenado bávaro con balaustres |
| **Reloj Múnich** | 4 esferas con cuadrante blanco | 4 esferas biseladas (15:00) | 1 esfera circular sin bisel | 4 esferas detalladas con números romanos |
| **Sombra Contacto** | Sombra natural en pavimento | Elipse suave de oclusión | Ninguna (flotante) | Oclusión ambiental calibrada en base suelo |
| **Estado** | Fuente documental de contraste | En uso en runtime actual | Boceto conceptual descartado | **Candidato Aislado Listo para Revisión** |

- **Lámina de QA Asociada:** [`Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/qa_comparativa_torre_bauer_con_foto.png`](QA/qa_comparativa_torre_bauer_con_foto.png).

---

## 3. Ficha 02: Memorial Gabriela Mistral (Centro de la Plaza)

### 3.1. Fuentes y Evidencia Documental Localizada
- **Fotografía de Referencia:** Fotografía del conjunto central de la plaza publicada en la ruta institucional *Camino a Gabriela Mistral* (extraída como `03_image3.jpg`, recorte [`foto_recorte_memorial_mistral.jpg`](QA/foto_recorte_memorial_mistral.jpg)).
- **Ubicación:** Centro cívico de la Plaza Gabriela Mistral.
- **Fuente Primaria Institucional:** Ruta Cultural *Camino a Gabriela Mistral* (https://www.caminoagabrielamistral.cl/ruta-cultural/vicuna/plaza-gabriela-mistral-de-vicuna).
- **Hechos Históricos Comprobados:**
  - El memorial principal es una obra escultórica monumental en piedra realizada por el Premio Nacional de Arte **Samuel Román Rojas** (inaugurada en 1970/1971).
  - Consiste en un gran bloque monolítico de andesita/granito que plasma el rostro sereno de la poeta mirando directamente hacia el cielo del Valle del Elqui ("rostro de piedra orientado al cielo").
  - Se erige sobre un recinto/plataforma escalonada de cantería tradicional elquina, con placas conmemorativas de bronce.
  - La plaza posee piletas y canales históricos en otros cuadrantes, pero el memorial central icónico **no es una fuente ornamental de agua con chorros concéntricos**.
- **Interpretación Artística y Evolución Volumétrica:**
  - **Candidato v1 (`cand_memorial_rostro_mistral_piedra.png`, 1.800 colores):** Plasmó la iconografía correcta pero con líneas de dibujo en el perfil facial.
  - **Candidato v2 Volumétrico (`cand_memorial_rostro_mistral_v2.png`, 2.138 colores):** Responde a la observación de Codex eliminando las líneas de contorno. Modela el rostro de Gabriela Mistral mediante claroscuro 3D orgánico, facetas de cincelado y mineralidad de andesita volcánica, logrando una lectura escultórica a escala de juego.

### 3.2. Comparativa Técnica y Fotográfica
| Parámetro | Fotografía Real (`03_image3.jpg`) | Runtime Pileta (`decor_pileta...`) | Runtime Busto (`decor_monumento...`) | Candidato v1 (`cand_memorial...piedra`) | Candidato v2 Volumétrico (`cand_memorial...v2`) |
|---|---|---|---|---|---|
| **Dimensiones** | 1500x1000 px | 96x64 px | 48x64 px | 96x64 px | 96x64 px (PPU 16 canónico 6x4 casillas) |
| **Colores** | Fotografía real | 2.096 | 563 | 1.800 | **2.138 colores** (Master Cozy Pixel Art) |
| **Iconografía** | Escultura monolítica Samuel Román | Fuente de agua con surtidores | Busto clásico sobre plinto | Monolito con perfil delineado | **Monolito con rostro 3D puro esculpido** |
| **Materialidad** | Andesita elquina rugosa | Taza de piedra cóncava | Bronce pulido | Granito con líneas | **Andesita mineral con facetas de cincel** |
| **Plataforma** | Graderío de cantería | Borde circular de agua | Plinto escalonado | Graderío 2 niveles | **Graderío 2 niveles con placa de bronce** |
| **Sombra Suelo** | Oclusión en baldosas | Oclusión húmeda | Sombra elíptica | Oclusión suave | **Oclusión ambiental suave calibrada** |
| **Estado** | Fuente documental | En uso runtime | En uso runtime | Propuesta previa | **Candidato Recomendado para Aprobación** |

- **Lámina de QA Asociada:** [`Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/qa_comparativa_memorial_mistral_con_foto.png`](QA/qa_comparativa_memorial_mistral_con_foto.png).

---

## 4. Estado de Fachadas Perimetrales y Entorno

- **Edificios Complementarios Auditados:**
  - Teatro Municipal (`cand_facade_teatro_municipal_vicuna.png`, 2.512 colores).
  - Museo de Arte Sacro (`cand_facade_museo_arte_sacro_vicuna.png`, 1.608 colores).
  - Escenario Cultural de la Plaza (`cand_decor_escenario_plaza_mistral.png`, 1.699 colores).
  - Documentados en [FICHA_TEATRO_Y_MUSEOS_PLAZA.md](FICHA_TEATRO_Y_MUSEOS_PLAZA.md).
- **Criterio de Integración:** Quedan como propuestas de borde con integración diferida, tal como estipuló Codex, para no distraer del frente principal P0 (primer servicio y guardado del restaurante).

---

## 5. Conclusión y Dictamen de Calidad Visual
- Ambas láminas comparativas fotográficas demuestran documentalmente la fidelidad histórica de los candidatos frente a los monumentos reales de Vicuña.
- Se recomienda al usuario y a Codex autorizar la sustitución visual de `decor_torre_bauer.png` por `cand_torre_bauer_almenada.png`, y la sustitución de la pileta central por `cand_memorial_rostro_mistral_v2.png` cuando el flujo jugable esté verificado.
