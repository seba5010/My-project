# Iconos de personajes para chat

Generado: `2026-10-27T21:41:35+00:00`

Iconos de cabeza + hombros derivados de los frames frontales existentes. No se modificó ningún PNG, `.meta`, `CharacterSO` ni `NPCSO` original.

## Contenido

- **36 personajes** (elenco + comerciantes).
- **512 / 256 / 128 px** por icono.
- `square/`: PNG cuadrado con fondo transparente.
- `circle/`: PNG circular con esquinas transparentes.
- `circle_bg/`: PNG circular con fondo crema `#F4EBDE`.
- `preview/`: hojas de contacto para QA visual.
- `manifest.json` / `manifest.csv`: mapa personaje -> archivo.
- `hq/`: versión HQ suavizada 512/1024 (ver `hq/README.md`).

## Uso rápido

- Avatar cuadrado: `square/512/<id>.png`
- Avatar circular transparente: `circle/512/<id>.png`
- Avatar circular con fondo: `circle_bg/512/<id>.png`
- Versiones ligeras: `256` y `128`.
- Máxima calidad suavizada: `hq/square/1024/<id>.png`.

## Notas técnicas

- Fuente elenco: `Assets/_Projet/Generated/CharacterFramesV2/<id>/<frame>.png`.
- Fuente comerciantes: `Assets/_Projet/Art/Characters/NPC/npc_<id>.png`.
- Recorte: parte superior del cuerpo (`62%`) con `8%` de margen transparente.
- Centrado horizontal sobre la cabeza, no sobre el cuerpo completo.
- Escalado nearest-neighbor para conservar el pixel art.
- El pack `hq/` usa Lanczos con alpha premultiplicado + unsharp sutil.
- `zack` usa el frame `024`; su frame `000` está de espaldas.
- En Unity: importar como `Sprite` y usar `Filter Mode: Point` para el pack principal.

## Versión HQ

`hq/` contiene una versión suavizada en 512/1024, pensada para pantallas grandes o avatares que se muestran a más de 512 px. Conserva el mismo recorte y no modifica el pack pixel-art. Ver `hq/README.md`.

## Regenerar

```powershell
python Tools/CharacterIcons/generate_character_icons.py
python Tools/CharacterIcons/generate_character_icons_hq.py
```

## Personajes

| Personaje | ID | Frame | Icono cuadrado 512 |
|---|---|---|---|
| Alex | `alex` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/alex.png` |
| Amaro | `amaro` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/amaro.png` |
| Andrea | `andrea` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/andrea.png` |
| Andres Arica | `andres_arica` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/andres_arica.png` |
| Bastian | `bastian` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/bastian.png` |
| Belial | `belial` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/belial.png` |
| Benja Bacaba | `benja_bacaba` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/benja_bacaba.png` |
| Camilo | `camilo` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/camilo.png` |
| Carlos | `carlos` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/carlos.png` |
| Conny | `conny` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/conny.png` |
| Dafne | `dafne` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/dafne.png` |
| Dana | `dana` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/dana.png` |
| Diego Serena | `diego_serena` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/diego_serena.png` |
| Diego Vallenar | `diego_vallenar` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/diego_vallenar.png` |
| Duvan | `duvan` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/duvan.png` |
| Erin | `erin` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/erin.png` |
| Jorge | `jorge` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/jorge.png` |
| Juan | `juan` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/juan.png` |
| Mario | `mario` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/mario.png` |
| Maty Hermano | `maty_hermano` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/maty_hermano.png` |
| Mauricio | `mauricio` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/mauricio.png` |
| Millaray | `millaray` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/millaray.png` |
| Nico | `nico` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/nico.png` |
| Nikol | `nikol` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/nikol.png` |
| Rafa | `rafa` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/rafa.png` |
| Seba | `seba` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/seba.png` |
| Sebas | `sebas` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/sebas.png` |
| Tori | `tori` | `000.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/tori.png` |
| Zack | `zack` | `024.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/zack.png` |
| Amelia | `amelia` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/amelia.png` |
| Bruno | `bruno` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/bruno.png` |
| Elena | `elena` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/elena.png` |
| Lucas | `lucas` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/lucas.png` |
| Marina | `marina` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/marina.png` |
| "Sofía" | `sofia` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/sofia.png` |
| "Tomás" | `tomas` | `npc.png` | `Assets/_Projet/Generated/CharacterIcons/square/512/tomas.png` |
