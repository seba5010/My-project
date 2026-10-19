# Brief de corrección CW-02 — Torre Bauer y Memorial Mistral

Fecha: 2026-10-18, America/Santiago.
Redacción: OpenCode (apoyo documental), a partir de `AUDITORIA_CANDIDATOS_ACTUALES_20261018.md` y de las fotografías locales.
Corrección de arte: **Antigravity** (CW-02 de `DELEGACION_CIUDAD_ACTUAL.md`).
Revisión por asset: **Codex**. Integración: **NVIDIA** (CW-03), sólo después de la aprobación.
Estado: **ABIERTO — dictamen FAIL vigente.** Este brief no aprueba arte ni declara terminada la ciudad.

---

## 1. Alcance y reglas de entrega

Corregir **dos candidatos patrimoniales** de la cuadra frente a la Plaza Gabriela Mistral:

1. `cand_torre_bauer_almenada_*.png` — 64 × 128 px, PPU 16.
2. `cand_memorial_rostro_mistral_*.png` — 96 × 64 px, PPU 16.

Reglas obligatorias:

- **No sobrescribir** v2, v3 ni v4. La corrección se entrega como variante nueva con nombre reservado.
- **No integrar a escena** ni tocar colliders, mapas o la cuadra hasta la revisión de Codex.
- Cada entrega se registra en `AI_SESSION_LOG.md` con ID de tarea, archivos exactos, SHA256, comandos y limitaciones.
- Las láminas comparativas deben generarse **desde el PNG efectivamente entregado**; si la lámina muestra otro dibujo, la entrega se devuelve.
- Prohibido declarar "100% fidelidad" o equivalente: la referencia es una foto local con fecha de toma no verificada.

---

## 2. Evidencia actual (revalidada el 2026-10-18)

Hasheado con `Get-FileHash -Algorithm SHA256`:

| Archivo | Resolución | SHA256 | Observación |
|---|---|---|---|
| `cand_torre_bauer_almenada_v2.png` | 64×128 | `8B3B6DAF297CA57F452C9AFF0AF0F4894338F80B4B14067513A9A653FF1E4F13` | Original |
| `cand_torre_bauer_almenada_v3.png` | 64×128 | `8B3B6DAF297CA57F452C9AFF0AF0F4894338F80B4B14067513A9A653FF1E4F13` | **Idéntico a v2**: no hay corrección nueva |
| `cand_memorial_rostro_mistral_v3.png` | 96×64 | `C9BA2817B8E8EFF2C9551C4C435DBA5BC381E6F428822284E633E22673298657` | Original |
| `cand_memorial_rostro_mistral_v4.png` | 96×64 | `C9BA2817B8E8EFF2C9551C4C435DBA5BC381E6F428822284E633E22673298657` | **Idéntico a v3**: no hay corrección nueva |

Comparativas desincronizadas: `qa_comparativa_torre_bauer_con_foto.png` y `qa_comparativa_memorial_mistral_con_foto.png` muestran dibujos que **no coinciden** con estos PNG. Deben regenerarse.

Referencias locales:

- Torre: `../foto_recorte_torre_bauer.jpg` (recorte de `02_image2.jpg`, publicación del Museo Gabriela Mistral; fecha de toma no verificada).
- Memorial: `../foto_recorte_memorial_mistral.jpg` (recorte de `03_image3.jpg`, Camino a Gabriela Mistral; fecha de captura no verificada).

---

## 3. Torre Bauer — delta visual y corrección requerida

### Lo que muestra la foto

- Cuerpo de sección cuadrangular, esbelto, dividido en **dos tramos verticales** por cornisas blancas.
- **Base que se ensancha hacia el suelo** (no es un prisma recto).
- **Remate rojo macizo y ancho**, con almenas/dentado; **sin pináculo, sin esfera dorada**.
- Reloj blanco centrado en una banda blanca, de tamaño **moderado**: no domina el ancho de la torre.
- Vanos con **marco blanco** y remate apuntado, pequeños; no bloques oscuros pareados.
- Molduras blancas horizontales entre base, cuerpo, reloj y remate.
- Edificio bajo rojo adosado a la base (contexto inmediato).

### Defectos del PNG v2/v3

- Cuerpo casi rectangular y estrecho, sin ensanchamiento inferior.
- Reloj sobredimensionado (ocupa casi todo el ancho).
- Vanos oscuros pareados.
- Remate con detalles amarillos y pináculo que la foto no muestra.
- Falta la base ancha y la relación con el edificio adosado.

### Corrección requerida (nueva variante)

1. **Silueta**: base más ancha (~+20–30 % del ancho del cuerpo en el tercio inferior), con transición escalonada; conservar esbeltez del fuste.
2. **Remate**: bloque rojo macizo ancho con almenas; eliminar pináculo y detalles amarillos; cornisa blanca debajo.
3. **Reloj**: reducir a ~60–70 % del diámetro actual; banda blanca contenida y centrada.
4. **Vanos**: marcos blancos con remate apuntado, dos por tramo, más pequeños y claros; evitar bloques negros.
5. **Cornisas** blancas en los tres niveles (base, reloj, remate), con sombra inferior.
6. **Paleta**: 5–8 tonos de rojo bermellón; luz desde arriba-izquierda; sombra lateral derecha; blancos con sombra cálida.
7. **Sombra de contacto** elíptica en la base (no flotar).
8. **Técnica**: lienzo 64×128, supersampling ≥4×, reescalado Lanczos; PPU 16, Point, sin compresión, pivot `(0.5, 0)`.

### Criterio de aceptación

Comparativa lado a lado con la foto, a la misma escala, y lectura a 1× de: silueta con base ancha, remate macizo sin pináculo, reloj moderado y vanos blancos. La lámina debe declarar el SHA256 del PNG entregado.

---

## 4. Memorial Mistral — delta visual y corrección requerida

### Lo que muestra la foto

- **Masa pétrea baja y horizontal** (relación ancho:alto aproximada 2,5–3:1), recostada.
- **Rostro reclinado mirando hacia arriba**: nariz prominente, cuencas cerradas, pómulos y labios legibles.
- Piedra clara gris con moteado oscuro irregular.
- Entorno: cama de piedras hincadas (pirca), pasto, muro bajo de piedra y maceta al fondo. **No hay fuente azul ni busto clásico.**

### Defectos del PNG v3/v4

- Volumen triangular/vertical tipo montaña, no masa horizontal.
- Bandas diagonales regulares (textura genérica) que no describen el rostro.
- Placa blanca y banda con inscripción que no corresponden a la lectura facial.
- Rostro no legible.

### Corrección requerida (nueva variante)

1. **Silueta horizontal baja**: altura ≈ 35–45 % del ancho; base estable y ancha.
2. **Modelar el rostro** en perspectiva 3/4 desde arriba: nariz, cuencas cerradas, pómulos, labios. Debe leerse a 1×.
3. **Eliminar** placa, inscripción y bandas diagonales regulares; usar moteado mineral irregular con 4–6 tonos grises.
4. **Luz** desde arriba-izquierda; sombra oclusiva bajo mentón y nariz.
5. **Sombra de contacto** elíptica; piedras de borde (pirca) opcionales como contexto, sin tapar el rostro.
6. **Técnica**: lienzo 96×64, supersampling ≥4×, Lanczos; PPU 16, Point, sin compresión, pivot `(0.5, 0)`.

### Criterio de aceptación

Comparativa con la foto; rostro reconocible y masa baja/reclinada; sin fuente, busto ni panel vertical. La lámina debe declarar el SHA256 del PNG entregado.

---

## 5. Entregables

| Entregable | Nombre sugerido | Requisitos |
|---|---|---|
| Torre corregida | `cand_torre_bauer_almenada_v4.png` + `.meta` | Variante nueva; no sobrescribir v2/v3 |
| Memorial corregido | `cand_memorial_rostro_mistral_v5.png` + `.meta` | Variante nueva; no sobrescribir v3/v4 |
| Comparativa torre | `qa_comparativa_torre_bauer_v4_con_foto.png` | Generada desde el PNG v4; incluir SHA256 |
| Comparativa memorial | `qa_comparativa_memorial_mistral_v5_con_foto.png` | Generada desde el PNG v5; incluir SHA256 |
| Registro | Entrada `CW-02` en `AI_SESSION_LOG.md` | Archivos, hashes, comandos, limitaciones |

Si se elige otra numeración, **reservar el nombre antes de escribir** y documentarlo. Nunca reutilizar un nombre existente con contenido distinto.

---

## 6. Checklist de aceptación (Codex)

- [ ] El SHA256 de la variante nueva es distinto del anterior y está documentado.
- [ ] La comparativa coincide visualmente con el PNG entregado (misma silueta, mismo encuadre).
- [ ] Torre: remate macizo sin pináculo, reloj moderado, base ancha, vanos blancos, cornisas.
- [ ] Memorial: masa baja horizontal, rostro legible, sin placa ni fuente.
- [ ] `.meta`: Sprite Single, PPU 16, Filter Mode Point, Compression None, pivot `(0.5, 0)`.
- [ ] Originales v2/v3/v4 intactos.
- [ ] Sin integración a escena ni cambios de colliders/mapa antes de la revisión.
- [ ] Registro en bitácora con evidencia ejecutada (no basta con describir la intención).

---

## 7. Dependencias y siguiente paso

1. Antigravity entrega las variantes nuevas y las comparativas.
2. Codex revisa por asset (forma, hash, coherencia de la lámina).
3. Si PASS → NVIDIA integra en CW-03 y se ejecuta el recorrido plaza → puerta → mesa → servicio.
4. Si FAIL → se devuelve con causa concreta y se conserva la variante fallida como historial.

Este brief no modifica arte, no integra assets y no opera Unity.
