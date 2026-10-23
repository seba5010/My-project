# Patrimonio visual inmutable: Gabriela Mistral y Torre Bauer

## Directiva del propietario

El Memorial de Gabriela Mistral v5 y la Torre Bauer v4 son diseños canónicos definitivos del juego Villa del Chef. **No son reemplazables.** Ningún agente, desarrollador, importador, generador, herramienta de setup o proceso automático puede borrarlos, sustituirlos, rediseñarlos, simplificarlos, recolorearlos, sobreescribirlos o cambiar sus metadatos sin autorización humana previa y expresa del propietario.

Una solicitud general para mejorar la plaza, regenerar la ciudad, ordenar assets, crear variantes nocturnas o ejecutar herramientas masivas no constituye autorización para modificarlos.

## Identidades canónicas

### Memorial de Gabriela Mistral v5

- Diseño: rostro pétreo reclinado mirando al cielo, basado en el memorial real de la Plaza Gabriela Mistral.
- Resolución: 96x64 RGBA.
- Fuente canónica: `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v5.png`.
- SHA-256 canónico: `D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8`.
- Copias activas protegidas:
  - `Assets/_Projet/Art/Environment/Decorations/decor_monumento_mistral.png`
  - `Assets/_Projet/Resources/Decorations/decor_monumento_mistral.png`
- Respaldo de alta resolución: `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/20261020-Codex/source_memorial_mistral_v5_supersampled.png`.
- Comparativa aprobada: `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/20261020-Codex/memorial-nuevo-vs-referencia.png`.

### Torre Bauer v4

- Diseño: torre patrimonial roja almenada, volumétrica y basada en referencia fotográfica; no la torre gris/verde alternativa.
- Resolución: 64x128 RGBA.
- Fuente canónica: `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_torre_bauer_almenada_v4.png`.
- SHA-256 canónico: `18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59`.
- Copias activas protegidas:
  - `Assets/_Projet/Art/Environment/Decorations/decor_torre_bauer.png`
  - `Assets/_Projet/Resources/Decorations/decor_torre_bauer.png`
  - `Assets/_Projet/Art/Environment/Decorations/decor_torre_bauer_night_lit.png`
  - `Assets/_Projet/Resources/Decorations/decor_torre_bauer_night_lit.png`
- Respaldo de alta resolución: `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/20261020-Codex/source_torre_bauer_v4_supersampled.png`.
- Comparativa aprobada: `Assets/_Projet/Documentation/Vicuna2026Complemento/Arte/QA/CW-02/20261020-Codex/torre-nueva-vs-referencia.png`.

## Contrato técnico obligatorio

- `TextureType = Sprite (2D and UI)`.
- `SpriteMode = Single`.
- `Pixels Per Unit = 16`.
- `Filter Mode = Point`.
- `Compression = None`.
- Los GUID activos deben conservarse.
- La variante nocturna de la Torre Bauer debe mantener el mismo edificio v4. Solo puede modificarse iluminación interior de forma quirúrgica si el propietario lo autoriza expresamente.

## Prohibiciones

- No reemplazar el rostro por un busto, pedestal, estatua genérica, fuente o monumento distinto.
- No reemplazar la Torre Bauer v4 por la torre gris/verde, una torre de fantasía u otra interpretación.
- No usar `File.Copy(..., true)`, regeneradores procedurales ni sincronizadores masivos sobre las rutas protegidas.
- No borrar candidatos, fuentes supersampled, comparativas QA ni `.meta`.
- No aprobar cambios por recuento de colores, compilación o tests solamente: cualquier intervención autorizada exige comparación visual y aprobación del propietario.

## Recuperación

Si una copia activa cambia o desaparece:

1. Detener la herramienta o agente que produjo la colisión.
2. Comparar el SHA-256 activo con el hash canónico de este documento.
3. Restaurar desde la fuente canónica correspondiente, conservando el `.meta` y GUID de la ruta activa.
4. Restaurar también la copia equivalente en `Resources`; para la Torre, verificar ambas variantes `_night_lit`.
5. Validar PPU, Point y Compression None en Unity.
6. Registrar el incidente y la recuperación en `AI_SESSION_LOG.md`.

Este documento solo puede modificarse para reforzar la protección o por instrucción expresa del propietario. No puede utilizarse para autorizar un reemplazo implícito.
