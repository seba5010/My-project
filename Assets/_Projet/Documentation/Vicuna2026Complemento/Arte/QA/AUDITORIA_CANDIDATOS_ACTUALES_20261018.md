# Auditoría de candidatos patrimoniales actuales — 18 de octubre de 2026

Responsable: Codex / subagente `word_city_audit`, por encargo de Codex principal. Registro previo: `VIC26-CIUDAD-ARTE-LECTURA-01` en [AI_SESSION_LOG.md](../../../AI_SESSION_LOG.md). Documento de evidencia para CW-02 de [DELEGACION_CIUDAD_ACTUAL.md](../../../DELEGACION_CIUDAD_ACTUAL.md).

La revisión compara archivos existentes con las fotografías locales aportadas en el Word. Se abrieron con `view_image` los candidatos y las láminas identificadas abajo. No se generó ni editó arte, no se integraron assets y no se operó Unity. Los hashes se comprobaron de nuevo al persistir esta auditoría y siguen coincidiendo con la revisión visual registrada. Esta revisión no aprueba candidatos ni declara terminada la ciudad.

## Archivos y huellas comprobadas

Rutas de candidatos bajo `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/`:

| Archivo | Resolución PNG | SHA256 |
|---|---|---|
| [cand_torre_bauer_almenada_v2.png](../../../../Art/Environment/VicunaGeo2026/Candidatos/cand_torre_bauer_almenada_v2.png) | 64 × 128 | `8B3B6DAF297CA57F452C9AFF0AF0F4894338F80B4B14067513A9A653FF1E4F13` |
| [cand_torre_bauer_almenada_v3.png](../../../../Art/Environment/VicunaGeo2026/Candidatos/cand_torre_bauer_almenada_v3.png) | 64 × 128 | `8B3B6DAF297CA57F452C9AFF0AF0F4894338F80B4B14067513A9A653FF1E4F13` |
| [cand_memorial_rostro_mistral_v3.png](../../../../Art/Environment/VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v3.png) | 96 × 64 | `C9BA2817B8E8EFF2C9551C4C435DBA5BC381E6F428822284E633E22673298657` |
| [cand_memorial_rostro_mistral_v4.png](../../../../Art/Environment/VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v4.png) | 96 × 64 | `C9BA2817B8E8EFF2C9551C4C435DBA5BC381E6F428822284E633E22673298657` |

**Torre v3 = v2 y memorial v4 = v3 por SHA256.** El número de versión no demuestra aquí una corrección nueva. No se localizaron versiones numeradas posteriores a torre v3 o memorial v4 en esa carpeta durante la revisión. Si cambia cualquiera de estos hashes, se necesita una revisión del archivo nuevo; esta auditoría no lo cubre automáticamente.

Comprobación realizada con `Get-FileHash -Algorithm SHA256 -LiteralPath ...`; dimensiones leídas de la cabecera PNG. No se modificaron los archivos al inspeccionarlos.

## Referencias locales y límites de procedencia

- Torre: [foto_recorte_torre_bauer.jpg](foto_recorte_torre_bauer.jpg), vinculada en la ficha local a `02_image2.jpg`, publicación del Museo Gabriela Mistral. La publicación se atribuye a 2026; no se comprobó fecha de toma de la fotografía.
- Memorial: [foto_recorte_memorial_mistral.jpg](foto_recorte_memorial_mistral.jpg), vinculada a `03_image3.jpg`, Camino a Gabriela Mistral. No se comprobó fecha de captura ni funcionamiento del agua.
- [FICHA_COMPARATIVA_PATRIMONIAL_PLAZA.md](../FICHA_COMPARATIVA_PATRIMONIAL_PLAZA.md): documento anterior consultado; sus recomendaciones y afirmaciones de fidelidad no acreditan los archivos actuales por sí solas.

Las fotos permiten contrastar formas visibles. En esta revisión no se verificaron externamente fechas, autoría, especie de madera, tipo de roca, altura física o restauraciones. Esas afirmaciones quedan pendientes de comprobación de fuente cuando sean necesarias; no se deducen de los colores de un sprite.

## Observaciones de la torre actual

El candidato conserva rasgos de identificación: rojo, molduras claras, reloj y dentado superior. Esto acredita presencia de esos motivos gráficos, no fidelidad de todo el edificio.

Frente a la fotografía local, el candidato presenta un cuerpo estrecho y casi rectangular, reloj muy dominante, vanos oscuros pareados y detalles claros/amarillos en el remate. La foto muestra tramos inferiores que se ensanchan hacia el suelo, vanos blancos más pequeños y una corona roja ancha y maciza. El dentado superior por sí solo no resuelve la diferencia de volumen ni la relación entre remate, reloj y cuerpo.

**Pendiente para CW-02:** comparar silueta y proporciones con la referencia elegida, resolver explícitamente el remate macizo y justificar cualquier adaptación artística. No atribuir a la foto ornamentos o aberturas que no permite comprobar. Hace falta captura posterior a escala de juego para evaluar lectura, contacto con el suelo y relación con la cuadra.

## Observaciones del memorial actual

El candidato evita la fuente azul ornamental y el busto clásico. Esa ausencia no acredita todavía el memorial correcto.

En el PNG actual se lee una roca triangular empinada sobre zócalo, con bandas diagonales regulares y rasgos faciales apenas legibles. La fotografía muestra una masa pétrea baja y horizontal, con nariz, cuencas y volumen facial reconocibles mirando hacia arriba. La lectura baja/reclinada no queda acreditada por la variante actual; la textura estriada no sustituye la silueta y anatomía del rostro.

**Pendiente para CW-02:** resolver masa pétrea, postura reclinada y rostro legible; cotejar las facciones y el recinto con la fotografía. No volver a panel vertical, busto o fuente genérica. Conservar versiones previas; cualquier corrección se entrega en una nueva variante reservada y acompañada de comparativa fiel al PNG entregado.

## Comparativas desincronizadas

Se inspeccionaron también:

| Lámina local | Observación |
|---|---|
| [qa_comparativa_torre_bauer_con_foto.png](qa_comparativa_torre_bauer_con_foto.png) | Etiqueta una torre v2 de remate rojo macizo y cuerpo ensanchado que no coincide visualmente con el PNG v2/v3 actual de los hashes anteriores. |
| [qa_comparativa_memorial_mistral_con_foto.png](qa_comparativa_memorial_mistral_con_foto.png) | Etiqueta un memorial v3 horizontal con rostro reconocible que no coincide visualmente con el PNG v3/v4 actual de los hashes anteriores. |
| [qa_comparativa_estatuas_y_rostro_fotos.png](qa_comparativa_estatuas_y_rostro_fotos.png) | Presenta los diseños actuales más simplificados junto a las fotos; hace visibles las diferencias descritas en esta auditoría. No demuestra aprobación. |

La ficha anterior todavía recomienda torre sin versión y memorial v2. Su cuerpo se conserva como historial, con advertencia inicial enlazada a este informe. Las frases de «100% coherencia» o «fidelidad histórica» de las láminas no sustituyen la correspondencia entre PNG, versión, hash y referencia.

**Antes de integrar:** Antigravity debe conciliar el archivo efectivamente entregado con su versión/hash, ficha y comparativa; Codex revisa esa entrega por asset. No se puede aprobar un PNG actual usando una lámina que muestra otro dibujo, aunque coincida el nombre de versión.

## Configuración declarada y comprobaciones pendientes

Los `.meta` de torre v3 y memorial v4 declaran Sprite Single, PPU 16, Point, compresión 0 y pivote `(0.5, 0)`. Esto comprueba configuración escrita; no sustituye importación o ejecución real de Unity.

Quedan pendientes escala en escena, contacto/sombra de suelo, orden de dibujo, oclusión, huellas/colliders, relación con puertas y paso libre. Ningún recorrido ni prueba de servicio fue ejecutado en esta revisión. Los 45 POI documentales tampoco equivalen a 45 fachadas, predios o puertas verificados.

## Dictamen limitado y siguiente paso

CW-02 continúa pendiente: partir de estos PNG exactos, corregir las diferencias de forma, conservar originales y entregar comparativas actualizadas con procedencia y versiones coherentes. La integración de NVIDIA depende de esa revisión por asset y de la coordinación vigente.

No se aprueban ni integran estos candidatos. Este dictamen se limita a las diferencias visibles frente a las fotografías locales y a la desincronización documental; no es un diagnóstico de funcionamiento del juego ni una verificación histórica externa.

VERDICT: FAIL -- fidelidad visual de los candidatos actuales no acreditada frente a las referencias locales.
