# Reparacion de animaciones de comerciantes — 2026-10-28

## Alcance

Se repararon las hojas normales de Amelia, Bruno, Elena, Lucas, Marina, Sofia y Tomas. Cada resultado conserva el contrato Unity de 4 columnas por 16 estados, 128x128 px por celda y 512x2048 px por hoja.

Los PNG de identidad en `Assets/_Projet/Art/Characters/NPC/npc_*.png` y las hojas fuente de `Art/Characters/Friends/` se utilizaron solo como referencias y no fueron modificados.

## Modo de generacion

- Herramienta: ImageGen integrado de Codex.
- Modo: edicion guiada por imagen de referencia, fondo transparente.
- Referencia primaria: imagen aprobada del NPC, usada para identidad, rostro, cabello, vestuario, accesorios y paleta.
- Referencia secundaria: personaje creado por el usuario, usada unicamente como patron de anatomia, escala, direccion y lenguaje de movimiento.

## Prompts finales

### Locomocion 4x8

Crear una hoja pixel art transparente de 4 columnas por 8 filas preservando exactamente la identidad del NPC de la primera referencia y usando la segunda solo como patron de movimiento. Filas: Idle Down, Walk Down, Idle Up, Walk Up, Idle Left, Walk Left, Idle Right y Walk Right. Cada fila contiene cuatro fotogramas progresivos; las caminatas alternan brazos y piernas con apoyo, paso y elevacion, y los reposos usan respiracion/parpadeo sutil. Sin etiquetas, grilla, sombras, objetos ni miembros recortados.

### Acciones 4x8

Crear una hoja pixel art transparente de 4 columnas por 8 filas preservando exactamente la identidad del NPC. Filas: Cook Down, Cook Up, Cook Left, Cook Right, Think, Pickup, Carry/Serve y Celebrate. Cada fila contiene cuatro fases semanticamente distintas, con utensilios, caja o plato solo cuando corresponde. Think y Pickup permanecen separados; las acciones de medio cuerpo conservan la altura anatomica erguida mediante piernas completas.

## Normalizacion y control

`build_merchant_motion_sheets.py` segmenta ambas fuentes por columna, elimina contaminacion entre filas, normaliza cada pose a una celda de 128x128, alinea los pies a `y = 122` y compone las dos rutas existentes por NPC:

- `movimientos_rnormal_reconstructed.png` — hoja usada por CharacterSO y clips.
- `movimientos_{npc}_rnormal_reconstructed.png` — alias historico, mantenido y reimportado con 64 slices.

Resultados:

- 7 NPC y 448 fotogramas validados.
- 64 fotogramas RGBA unicos por NPC.
- 16 estados y 4 fotogramas por clip.
- PPU 16, Filter Mode Point, compresion desactivada y pivote Bottom Center.
- 14/14 hojas Unity PASS en `unity_relink_validation.csv`.
- 7/7 CharacterSO/NPCSO/Animator PASS.
- Suite EditMode: 354/354 PASS.

## Evidencia visual

Las tiras con linea roja de piso estan en `visual_strips/` y se replicaron en `Temp/QA_V2/{npc}/qa_strip_{npc}.png` para la revision exigida por el proyecto.

El agente de reparacion no ejecuto `git commit` ni `git push`. Durante las verificaciones se detecto que un proceso externo del repositorio creo y sincronizo el commit `64f3f8bf` (`actualizacion`) con `origin/main`; no se intento reescribir ni revertir ese historial sin autorizacion humana.
