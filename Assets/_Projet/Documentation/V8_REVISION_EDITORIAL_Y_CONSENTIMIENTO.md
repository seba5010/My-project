# V8 — Revisión editorial y consentimiento

Estado: **REVISIÓN EDITORIAL OBLIGATORIA / PUBLICACIÓN BLOQUEADA**

Fecha de importación: 2026-10-27
Rama de trabajo: `fix/qa-integral-gravitas-2026-10-27` (cambios V8 sin commit)
Fuente: paquete V8 “Villa del Chef 7590 — Conversaciones Vivas”.

## Alcance

- Se conservan las **6.900 líneas V7** existentes.
- Se agregan **690 líneas V8** nuevas: 23 perfiles × 30 líneas.
- Se importan únicamente los **23 perfiles reducidos** en
  `Assets/_Projet/Resources/NarrativeV8/Profiles/`.
- No se reemplazan `CharacterSO`, `NPCSO`, `DialogueManager`,
  `CustomerOrderDialoguePresenter` ni sus `.meta`.
- Las líneas V8 son `flavor_only`: no otorgan XP, dinero, objetos, misiones,
  propinas, reservas ni cambios de mesa.

## Revisión editorial

Todas las líneas V8 nuevas incluyen `editorial_review_required: true` en el
catálogo de origen. Antes de publicar o promocionar el contenido:

1. Revisar tono, humor, modismos chilenos, dobles sentidos y adecuación de edad.
2. Confirmar que los ejemplos de escenas son ficción y no afirman relaciones,
   eventos o opiniones del mundo real.
3. Confirmar que no se mezclan identidades:
   - `seba` y `sebas` son personajes distintos.
   - `diego_serena` y `diego_vallenar` son personajes distintos.
   - Alias confirmados: Diego Rojas → `diego_serena`;
     Benja Inacap T → `benja_bacaba`.
4. Revisar que Bastián use “señor” sólo cuando corresponda al jugador `seba`.
5. Confirmar que Camilo no use “uwu” en las líneas nuevas.

## Consentimiento para personajes basados en personas reales

**No publicar, promocionar ni distribuir** diálogos, retratos, nombres o
referencias de personajes inspirados en personas reales hasta obtener
consentimiento explícito, informado y documentado de cada persona o de su
representante legal.

El consentimiento debe cubrir, como mínimo:

- uso del nombre, apodo, apariencia o rasgos reconocibles;
- contexto ficcional y posibles dobles sentidos;
- plataformas, territorios y plazo de publicación;
- derecho de revisión y retiro;
- ausencia de implicación de relaciones, opiniones o hechos reales.

Si no existe consentimiento, el contenido debe permanecer en el build interno
de QA, sin publicación ni materiales de marketing.

## Criterios de aceptación pendientes

- [ ] Revisión editorial línea por línea de las 690 líneas V8.
- [ ] Consentimiento documentado para cualquier personaje basado en persona real.
- [ ] Validación visual en 16:9 y 20:9 (panel inferior, contraste, sin oclusión).
- [ ] Prueba en dispositivo Android con APK Development.
- [ ] Confirmación de que el guardado real no fue alterado por las pruebas.

## Estado de QA técnico (2026-10-27)

- EditMode V8: **30/30 PASS** (`2026-10-27T18:40:29Z`).
- Regresiones de fiesta, pedidos, QuestManager, DialogueManager y SaveManager,
  más gate Nico (nivel 12 + misión aceptada): **99/99 PASS**
  (`2026-10-27T18:42:15Z`).
- PlayMode UAT de burbuja/cola: **4/4 PASS** (`2026-10-27T18:41:22Z`),
  con guardado aislado en `Library/V8Uat/`.
- Validador de datos: **OK** (23 perfiles, 6.900 V7 intactas, +690 V8,
  7.590 IDs únicos).
- Guardado real: restaurado a su contenido original y mtime
  `2026-10-27 01:34:32`; las corridas finales usan un save aislado.
- QA visual 16:9/20:9: **NOT_RUN** (sin captura/evidencia real).
- APK Android Development en dispositivo: **NOT_RUN** (sin dispositivo/evidencia).
- Commit/push: **NO AUTORIZADO / no realizado**.

## Evidencia técnica

- `python 05_QA/validar_v8.py`: OK — 23 perfiles, 6.900 líneas V7 intactas,
  +690 V8, 7.590 IDs únicos; 16 plantillas y 186 ejemplos coherentes.
- El validador de datos **no** sustituye compilación Unity, pruebas PlayMode ni
  revisión visual/dispositivo.
