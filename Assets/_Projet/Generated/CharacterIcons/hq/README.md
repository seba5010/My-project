# Iconos de personajes para chat - version HQ

Generado: `2026-10-27T21:42:53+00:00`

Version de alta resolucion y suavizada de los iconos. Parte del mismo recorte nativo que el pack principal, sin modificar ningun PNG, `.meta`, `CharacterSO` ni `NPCSO` original.

## Contenido

- **36 personajes** (elenco + comerciantes).
- **1024 / 512 px** por icono.
- `square/`: PNG cuadrado con fondo transparente.
- `circle/`: PNG circular con esquinas transparentes.
- `circle_bg/`: PNG circular con fondo crema `#F4EBDE`.
- `preview_hq/` (carpeta hermana): hojas de contacto para QA visual.
- `preview_hq/compare_pixel_vs_hq_512.png`: comparativa pixel-art vs HQ.
- `manifest.json` / `manifest.csv`: mapa personaje -> archivo.

## Uso rapido

- Maxima calidad: `square/1024/<id>.png`
- Avatar circular: `circle/1024/<id>.png`
- Avatar circular con fondo: `circle_bg/1024/<id>.png`
- Version ligera: `512`.

## Metodo

- Recorte de cabeza + hombros identico al pack principal.
- Fuente elenco: `Assets/_Projet/Generated/CharacterFramesV2`; comerciantes: `Assets/_Projet/Art/Characters/NPC`.
- Escalado Lanczos con alpha premultiplicado para evitar halos oscuros.
- Unsharp mask sutil sobre el master 1024: radio 1.5, 150%, umbral 1.
- El 512 se deriva del master 1024 con Lanczos.
- En Unity: `Filter Mode: Bilinear` o `Trilinear` para HQ; `Point` para el pack principal.
- Se evaluo Real-ESRGAN x4plus, pero se descarto porque alteraba detalles finos (logo de la gorra, ojos). Se priorizo la fidelidad al arte original.

## Pixel art vs HQ

Este pack es mas suave y esta pensado para pantallas grandes o avatares que se muestran a mas de 512 px. Si prefieres el borde nitido del pixel art, usa el pack principal: `square/512`, `circle/512`, `circle_bg/512`.

## Regenerar

```powershell
python Tools/CharacterIcons/generate_character_icons_hq.py
```

## Personajes

| Personaje | ID | Frame | Icono cuadrado HQ 1024 |
|---|---|---|---|
| Alex | `alex` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/alex.png` |
| Amaro | `amaro` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/amaro.png` |
| Andrea | `andrea` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/andrea.png` |
| Andres Arica | `andres_arica` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/andres_arica.png` |
| Bastian | `bastian` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/bastian.png` |
| Belial | `belial` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/belial.png` |
| Benja Bacaba | `benja_bacaba` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/benja_bacaba.png` |
| Camilo | `camilo` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/camilo.png` |
| Carlos | `carlos` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/carlos.png` |
| Conny | `conny` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/conny.png` |
| Dafne | `dafne` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/dafne.png` |
| Dana | `dana` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/dana.png` |
| Diego Serena | `diego_serena` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/diego_serena.png` |
| Diego Vallenar | `diego_vallenar` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/diego_vallenar.png` |
| Duvan | `duvan` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/duvan.png` |
| Erin | `erin` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/erin.png` |
| Jorge | `jorge` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/jorge.png` |
| Juan | `juan` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/juan.png` |
| Mario | `mario` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/mario.png` |
| Maty Hermano | `maty_hermano` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/maty_hermano.png` |
| Mauricio | `mauricio` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/mauricio.png` |
| Millaray | `millaray` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/millaray.png` |
| Nico | `nico` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/nico.png` |
| Nikol | `nikol` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/nikol.png` |
| Rafa | `rafa` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/rafa.png` |
| Seba | `seba` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/seba.png` |
| Sebas | `sebas` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/sebas.png` |
| Tori | `tori` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/tori.png` |
| Zack | `zack` | `024.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/zack.png` |
| Amelia | `amelia` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/amelia.png` |
| Bruno | `bruno` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/bruno.png` |
| Elena | `elena` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/elena.png` |
| Lucas | `lucas` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/lucas.png` |
| Marina | `marina` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/marina.png` |
| "Sofía" | `sofia` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/sofia.png` |
| "Tomás" | `tomas` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/hq/square/1024/tomas.png` |
