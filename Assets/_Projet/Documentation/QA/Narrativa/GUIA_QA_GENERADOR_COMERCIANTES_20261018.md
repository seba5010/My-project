# Guía de QA — Generador de CharacterSO de Comerciantes (canónico)

- **Fecha:** 18 de octubre de 2026
- **Origen:** entrada `VDC-APOYO-DOCS-01` de la bitácora (`Documentation/AI_SESSION_LOG.md`), consolidación de generadores de comerciantes.
- **Ejecutar desde:** `Tools > Villa del Chef > Generar CharacterSO de Comerciantes`
- **Script canónico:** `Assets/_Projet/Scripts/Core/Editor/MerchantCharacterSOGenerator.cs`
- **NO usar** `MerchantCharacterAssetCreator.cs` (deprecado, sin menú propio; escribe en ruta que el runtime no carga).

---

## 0. Estado de partida verificado (18/10/2026, previo a la primera ejecución)

| Comprobación | Resultado |
|---|---|
| `Assets/_Projet/Resources/Characters` | 29 personajes existentes; **ninguno** de los 7 comerciantes (`elena`, `bruno`, `tomas`, `marina`, `amelia`, `lucas`, `sofia`) existe todavía |
| `Assets/_Projet/Resources/DialogueModifiers` | Carpeta existe, **vacía** |
| Sprites `npc_<id>.png` y `portrait_<id>.png` (7 + 7) | Presentes en `Assets/_Projet/Art/Characters/NPC/` |
| Misiones reales en `Resources/Quests` | Presentes: `quest_elena_garden`, `quest_bruno_grill`, `quest_tomas_flour`, `quest_marina_salmon`, `quest_amelia_kitchen`, `quest_lucas_terrace`, `quest_sofia_prestige` |
| `MerchantCharacterAssetCreator.cs` | Sin `[MenuItem]` (verificado: el shim no expone menú) |

Notas de identidad visual:
- `npc_tomas.png` fue inspeccionado visualmente el 18/10/2026: es el **panadero humano** (gorro y delantal). Correcto para Tomás el comerciante.
- `Resources/NPC/npc_tomas.asset` es un NPC ambiental aparte; el generador **no lo toca**.
- El "mono" reservado para uso futuro es `Art/Characters/Workers/worker_helper.png` + `Resources/Workers/worker_tomas.asset`: **no borrar ni reasignar**.

---

## 1. Precondiciones

- [ ] Unity 6000.6.x (versión vigente del proyecto) abierto en el clon de trabajo correcto; consola **sin errores de compilación**.
- [ ] Publicar la ejecución en la bitácora (ID de tarea, responsable, ruta Unity usada) si hay otros agentes trabajando; respetar reservas vigentes.
- [ ] Anotar `git status --short` antes de ejecutar (no hay que tocar escenas para esta prueba).
- [ ] No ejecutar en paralelo con otras pruebas de escena / Play Mode sobre el mismo clon.
- [ ] Si ya existieran assets de comerciantes (hoy no es el caso), respaldar `Resources/Characters` y `Resources/DialogueModifiers`.

---

## 2. Pasos y resultados esperados

### Paso 1 — Primera ejecución

Ejecutar el menú y observar la consola.

Esperado:
- 7 líneas `[MerchantCharacterSOGenerator] Creado DialogueModifiers: .../dialogue_mod_<id>.asset`
- 7 líneas `[MerchantCharacterSOGenerator] Creado CharacterSO: .../Characters/<id>.asset`
- Diálogo final: **"Se generaron/actualizados 14 assets de comerciantes correctamente."**
- Sin errores, excepciones ni warnings nuevos.

Evidencia: captura completa de la consola.

### Paso 2 — Existencia en disco (deben ser 14 assets)

```powershell
Get-ChildItem "Assets\_Projet\Resources\Characters" -Filter "*.asset" |
  Where-Object { $_.Name -match "^(elena|bruno|tomas|marina|amelia|lucas|sofia)\.asset$" }
Get-ChildItem "Assets\_Projet\Resources\DialogueModifiers" -Filter "dialogue_mod_*.asset"
```

Esperado: **7 + 7 = 14**. Los otros 29 personajes de `Resources/Characters` no deben haber cambiado (fechas de modificación intactas).

### Paso 3 — Inspección de campos (Inspector)

Para cada uno de los 7 `CharacterSO` (`<id>.asset`):

- [ ] `characterID` = `<id>`; `displayName` correcto (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía)
- [ ] `isMerchant` = **true**
- [ ] `canAppearAsCustomer` = **false** ← crítico: no debe aparecer como cliente
- [ ] `selectableAsPlayer` = **false**; `selectableAsHelper` = **false**
- [ ] `hasStoryArc` = **true**
- [ ] `merchantType` = tipo correspondiente
- [ ] `preferredAttitude`: elena=Curioso · bruno=Pragmatico · tomas=Acogedor · marina=Pragmatico · amelia=Acogedor · lucas=Pragmatico · sofia=Curioso
- [ ] `dialogueModifiers` = `dialogue_mod_<id>` (no null; pesos 0.2–0.6 y saludos cargados)
- [ ] `relatedQuests` = exactamente **3** elementos, el arco narrativo del personaje (generado por `MerchantQuestArcGenerator`; ver `GUIA_QA_ARCOS_COMERCIANTES_20261018.md`):

| id | quests esperadas |
|---|---|
| elena | `quest_elena_01`, `quest_elena_02`, `quest_elena_03` |
| bruno | `quest_bruno_01`, `quest_bruno_02`, `quest_bruno_03` |
| tomas | `quest_tomas_01`, `quest_tomas_02`, `quest_tomas_03` |
| marina | `quest_marina_01`, `quest_marina_02`, `quest_marina_03` |
| amelia | `quest_amelia_01`, `quest_amelia_02`, `quest_amelia_03` |
| lucas | `quest_lucas_01`, `quest_lucas_02`, `quest_lucas_03` |
| sofia | `quest_sofia_01`, `quest_sofia_02`, `quest_sofia_03` |

> Actualizado 19/10/2026: antes apuntaba a 1 quest lateral por comerciante (`quest_elena_garden`, etc.); esos quests laterales siguen existiendo e intactos, solo cambió la referencia del CharacterSO.

- [ ] `description` no vacía
- [ ] `normalPreview` = sprite `npc_<id>` y `portrait` = sprite `portrait_<id>`, ambos del PNG correcto de `Art/Characters/NPC/`

> El enlace de miniaturas no sobrescribe previews ya asignados manualmente y **no avisa** si no encuentra el sprite por nombre: si algún campo quedara vacío, anotar cuál y por qué.

### Paso 4 — Idempotencia (segunda ejecución)

Repetir el menú.

Esperado:
- Diálogo: **"Se generaron/actualizados 0 assets..."** (el contador solo cuenta creaciones nuevas)
- Sin assets nuevos ni duplicados.
- Los `GUID` de los 14 `.asset` (y sus `.meta`) **no cambian**.
- Sin errores en consola.

Si en la segunda pasada el contador fuera > 0 → **FAIL** (se estarían duplicando assets).

### Paso 5 — Regresión de pools (Play Mode, escena `02_Restaurant`)

- [ ] Dejar correr varios ciclos de spawn de clientes: **ningún comerciante** (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía) aparece como cliente.
- [ ] En selección de personal/creación de personaje: no aparecen como Player ni Helper seleccionables.
- [ ] Sin `NullReferenceException` ni errores nuevos en consola durante los ciclos.

### Paso 6 — Carga runtime (si existe flujo integrado)

- [ ] Verificar que `Resources.Load<CharacterSO>("Characters/elena")` (y el resto) devuelve el asset y que `dialogueModifiers` viene enlazado.
- [ ] Si aún no hay integración en escena (puestos de comerciante/diálogos en mundo), basta documentarlo como pendiente de las fases narrativas 3–5.

---

## 3. Evidencia a guardar

Carpeta: `Documentation/QA/Narrativa/Runs/<UTC>-<id>/`

- Log/captura de consola de la 1.ª y 2.ª ejecución (pasos 1 y 4).
- Capturas del Inspector: al menos `elena.asset` completo + un campo clave (preview/portrait) de los otros 6.
- Salida de PowerShell del paso 2.
- `git status --short` de los `.meta` involucrados (prueba de GUIDs estables).
- Resultado **PASS/FAIL por paso**.

---

## 4. Criterios y recuperación

**PASS:** pasos 1–4 correctos, paso 5 sin incidencias, 14 assets con campos y sprites correctos, idempotente.

**FAIL:** anotar el paso exacto, adjuntar evidencia y **no borrar los assets a mano** sin decisión del usuario (hoy nada los referencia aún, pero podrían referenciarse durante la prueba). Reportar en la bitácora con ID de run y siguiente paso.

---

## 5. Fuera de alcance

- Ejecución de Unity por parte de la IA de apoyo: la sesión Unity la controlan root/NVIDIA.
- Arcos narrativos de 3 misiones: **autorados** en `MerchantQuestArcGenerator` (`quest_<id>_01..03`); su ejecución y QA tienen guía propia: `GUIA_QA_ARCOS_COMERCIANTES_20261018.md`. Bloques por actitud/relación/orden y puestos de comerciante en escena siguen pendientes (fases 3–5).
- Integración en escenas (puestos de comerciantes, diálogos en el mundo).
- Commits/push: requieren autorización expresa del usuario.
