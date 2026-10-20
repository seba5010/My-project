# CW-02 — Revisión patrimonial Torre Bauer y Memorial Mistral

Fecha: 2026-10-20, America/Santiago.  
Responsable de esta variante: Codex, apoyo de arte.  
Estado: **REVISADO_PARA_INTEGRACION — pendiente de aprobación visual del propietario y sin integración en escena.**

## Alcance

Se crearon únicamente dos variantes nuevas. No se sobrescribieron candidatos anteriores, no se modificaron escenas, mapas, colliders ni código y no se ejecutó Unity. Antes de escribir en `Assets` se esperó el cierre del proceso Unity ajeno PID `36572`.

## Torre Bauer v4

- Archivo: `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_torre_bauer_almenada_v4.png`.
- Resolución: 64×128 RGBA; 3.509 colores; alfa `(0,255)`.
- SHA256: `18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59`.
- Diferencias corregidas: base ensanchada y escalonada, fuste segmentado por cornisas claras, vanos pequeños, reloj moderado, corona roja maciza almenada y ausencia de pináculo/esfera amarilla.
- Coincidencia limitada: conserva la lectura patrimonial principal de la foto local. La perspectiva 3/4 y el edificio bajo son adaptación artística para juego, no una reconstrucción arquitectónica métrica.
- Comparativa sincronizada: `torre-nueva-vs-referencia.png`.

## Memorial Mistral v5

- Archivo: `Assets/_Projet/Art/Environment/VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v5.png`.
- Resolución: 96×64 RGBA; 1.978 colores; alfa `(0,255)`.
- SHA256: `D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8`.
- Diferencias corregidas: masa pétrea baja y horizontal, un único rostro reclinado mirando hacia arriba, nariz/cuenca/labios legibles, moteado mineral irregular, piedras perimetrales y sombra de contacto.
- Elementos eliminados: panel vertical, placa, inscripción, bandas diagonales regulares, busto y fuente azul.
- Comparativa sincronizada: `memorial-nuevo-vs-referencia.png`.

## Pipeline y contrato Unity

- Fuentes generadas mediante la herramienta integrada de generación de imágenes a partir de las fotografías locales y los candidatos rechazados usados solo como contraste.
- Reducción técnica por supersampling con Lanczos hasta 64×128 y 96×64, preservando alfa.
- `.meta`: `TextureType=Sprite`, `SpriteMode=Single`, `PPU=16`, `FilterMode=Point`, `Compression=None`, pivote `(0.5,0)`.
- GUID torre: `b7b81f1433924e53b8fbad8ab7a155f1`.
- GUID memorial: `bf21519fd2e64184a160d9df4efb18a8`.

## Referencias y límites

- Torre: `foto_recorte_torre_bauer.jpg`; fecha de captura no verificada.
- Memorial: `foto_recorte_memorial_mistral.jpg`; fecha de captura no verificada.
- La revisión confirma correspondencia visual y contrato de archivo, no escala, sorting, colisión ni recorrido en escena.
- CW-03 no debe integrar estas variantes hasta la aprobación visual del propietario. No se realizó commit ni push.

## Prompt de producción resumido

- Torre: torre roja completa, base ensanchada, tramos con cornisas blancas, vanos apuntados pequeños, reloj moderado y remate macizo almenado; pixel art premium, luz superior izquierda, fondo transparente, sin pináculo ni ornamentos amarillos.
- Memorial: un solo rostro de piedra reclinado en masa horizontal baja, nariz/cuenca/pómulos/labios legibles, granito moteado, piedras de borde y sombra de contacto; fondo transparente, sin segundo rostro, panel, placa, busto, agua ni fuente.
