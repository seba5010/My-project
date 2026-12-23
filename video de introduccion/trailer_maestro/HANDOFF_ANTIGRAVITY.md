Hola Antigravity. Tomas el relevo del tráiler maestro de Villa del Chef, que hasta ahora llevaba Claude. Responde siempre en español. Tu trabajo es terminarlo: revisar la versión v2, renderizarla y después hacer los 3 cortes verticales.

=== CONTEXTO ===
- Proyecto HyperFrames: D:\escritorio\juego creado\My project\video de introduccion\trailer_maestro
- Las escenas NO se editan a mano. Las genera construir_trailer.py (escribe index.html y compositions\*.html). Cambia el .py y regenera con:
  ..\motor_video\.venv\Scripts\python.exe construir_trailer.py
- preparar_assets.py ya armó los assets en assets\: personajes en 5 cuadros de saludo, chibis, comida, campo, muebles, iconos de UI, key art con logo, fuente Fredoka, música, SFX y 17 clips 1920x1080 recortados del video de referencia. No hace falta volver a correrlo.
- CLI: node C:/Users/seba5/.claude/skills/hyperframes/scripts/plugin-cli.mjs <comando>. Los útiles son check --json, snapshot --at 1,2,3, preview --background y render.
- Vista previa: http://localhost:3002/#project/trailer_maestro
- Revisión anterior: REVIEW.md, en esta misma carpeta.

=== ESTADO ACTUAL ===
- v1 renderizada en video de introduccion\terminado\Villa_del_Chef_Trailer_v1.mp4. Tiene 4 fallos, ya corregidos en el código:
  - en el segundo 4 se colaba la pantalla Milagros;
  - el clip de servir partía con un cuadro de otra escena;
  - en la hora punta salía una calle con tiendas;
  - el collar terminaba en otra diapositiva.
- v2 está aplicada en el código, PERO NO RENDERIZADA. Cambios:
  - recortes limpios de cada clip;
  - cortinilla diagonal teal/café/dorada al iniciar las escenas chef, huerto, phone, milagro y final;
  - música balanceada (antes la hora punta sonaba 8 LU más fuerte que el lofi del día);
  - grilla de 29 y placa de servir arregladas;
  - chibi de Carlos celebrando reparado: su cuadro fila 15 col 0 de la hoja del juego trae un cuerpo duplicado, así que se usa la col 1 (Alex usa la col 3 porque la 0 y la 1 están de espalda). Si usas otros cuadros de las hojas, revisa que no estén rotos: la fila 14 de Carlos también viene dañada.
  check da 0 errores. Duración: 79,3 s.
- Ventanas limpias de cada clip (más allá aparecen transiciones del video original; NO las uses):

  | Clip | Usable (s) |
  |---|---|
  | c_cook | 0–2,3 |
  | c_empty | 0–2,2 |
  | c_order | 0–2,1 |
  | c_rush1 | 0–4,0 |
  | c_serve | 0,8–3,6 |
  | c_collar | 0–2,2 |
  | c_kitchen | 0–2,9 |
  | c_street1 | 0–2,4 (letrero CAFÉ ELQUI desde el 3,0) |

  El resto de los clips está limpio entero.

=== GUION (v2 aprobado por el dueño; el completo está en video de introduccion\CONSENSO_IA\GUION_TRAILER_MAESTRO.md) ===
Sin voz. Solo texto en pantalla, música del juego y SFX. Duración aproximada: 80 s.

| # | Escena | Inicio (s) | Contenido |
|---|---|---|---|
| 1 | hook | 0,0 | ¡HORA PUNTA! sobre Andrea enojada (clip real, globo ¡Llevo rato esperando!). Tarjeta diagonal ANDREA con el globo «¡Oiga, chef! ¿Y mi pedido?». Negro con PRIMERO, LO PRIMERO… |
| 2 | pueblo | 5,6 | calle y plaza: UN PUEBLO. UN LOCAL. |
| 3 | chef | 10,6 | selector real del juego + ELIGE TU CHEF. Cuatro parejas en paneles diagonales saludando (Seba/Andrea, Juan/Millaray, Nico/Dafne, Mario/Conny). Grilla 29 AMIGOS PARA ELEGIR. |
| 4 | build | 17,6 | local vacío con muebles reales cayendo: TU RESTAURANTE, / TUS REGLAS. Después ¿TE QUEDA CHICO? con 4 tarjetas Huerto, Terraza, Taller, Mercado y ¡AMPLÍALO! |
| 5 | huerto | 25,4 | DEL HUERTO… con 7 ingredientes reales en estallido, luego clip cocinando con …DIRECTO AL SARTÉN |
| 6 | cocina | 31,4 | CON TU AYUDANTE (Belial). HORNEA, FRÍE, ASA… Grilla RECETAS DE ACÁ con 12 platos chilenos con nombre. |
| 7 | serve | 39,4 | SIRVE Y COBRA, monedas, ¡Y LA PROPINA! |
| 8 | progreso | 42,9 | pantalla de maestría con la primera estrella y ¡SUBE DE NIVEL! |
| 9 | phone | 46,9 | EL PUEBLO / EN TU BOLSILLO con teléfono y 9 apps reales (la radio se llama solo Radio) |
| 10 | rush | 51,3 | ¡OTRA VEZ! con cortes rápidos de 0,5 a 0,8 s, placa HORA PUNTA y ¡LA PACIENCIA SE ACABA! |
| 11 | milagro | 59,3 | ¡USA UN MILAGRO! (solo la fila superior), Tiempo Lento, chef con «¡Tranqui!», Andrea celebra con corazones |
| 12 | noche | 63,7 | Nico: «Le faltan tres cristales… ¿Me ayudas a buscarlos?», collar, negro con AL CERRAR, / EMPIEZA OTRA HISTORIA. |
| 13 | final | 71,3 | key art con logo (sin el Toca para comenzar), 13 chibis celebrando, PRÓXIMAMENTE · PC · CELULAR, ¡SÍGUENOS! y fundido a negro |

Música:
- hora_pico desde su segundo 20 en el gancho
- lofi de día desde su segundo 12, de pueblo a phone
- hora_pico en rush y milagro
- noche desde su segundo 27 en noche y final

=== TU TAREA ===
1. Mira la vista previa y snapshots densos de la v2: un cuadro por segundo, por ejemplo con ffmpeg fps=1. Revisa:
   - que no se cuele ninguna transición del video original;
   - que ningún texto tape algo importante;
   - que no aparezca ningún nombre prohibido.
   Corrige en construir_trailer.py si hace falta, regenera y corre check (0 errores).
2. Renderiza la v2 y mide la sonoridad: debe quedar entre -16 y -14 LUFS integrados, sin saltos grandes entre escenas. Medición con ffmpeg -af ebur128.
   render -q delivery --gpu --browser-gpu -o ../terminado/Villa_del_Chef_Trailer_v2.mp4
   No borres la v1.
3. Revisa el MP4 final cuadro a cuadro (las capturas del CLI no siempre muestran lo mismo que el render).
4. Arma los 3 cortes verticales para TikTok (1080x1920), en este orden. Cada uno va en su propio proyecto o composición dentro de video de introduccion\, reutiliza los mismos assets y mantiene el mismo estilo: fuente Fredoka, café #3b2418, crema #fff4dc, dorado #f2b33d, teal #1f5c5a y pixel art con image-rendering pixelated.
   a) Hora punta (~20 s): gancho, cortes rápidos, milagro y Andrea celebrando.
   b) Del huerto a la mesa (~20 s): ingredientes, cocina, recetas, servir y cobrar.
   c) Elige tu chef (~18 s): selector, paneles de personajes y grilla de los 29.
   Los tres cumplen esto:
   - cierran con el logo, PRÓXIMAMENTE y ¡SÍGUENOS!;
   - el gancho va en los primeros 2 s;
   - todo se entiende sin sonido;
   - textos dentro de la zona segura: evita los 250 px de abajo y la franja derecha que tapa la interfaz de TikTok.
5. Por cada video: check con 0 errores, snapshot, revisar los frames y renderizar a video de introduccion\terminado\.
6. Al final escribe video de introduccion\trailer_maestro\INFORME_ANTIGRAVITY.md con lo hecho, las rutas de los MP4, las mediciones de audio y cualquier duda.

=== REGLAS OBLIGATORIAS (no negociables) ===
- PROHIBIDO commit, push, reset, checkout, clean o borrar archivos. No se sube nada a Git.
- SIN VOZ DE IA ni narrador TTS. Tampoco agregues voces ni quejas grabadas: el dueño decidió dejar a Andrea como está.
- Nunca mostrar ni escribir Vicuña, valle, Valle de Elqui, Elqui ni Radio Elqui. Usa el pueblo, tu pueblo o la ciudad en crecimiento; la radio es la radio.
  - De la pantalla Milagros usa solo la fila superior (hay uno llamado Fuego Sagrado de Elqui).
  - No recortes clips nuevos desde videos de referencia\trailer.mp4 sin revisar rótulos y letreros.
- Solo arte real del juego. No inventes personajes, frases ni personalidades: el elenco son amigos reales del dueño. No agregues frases nuevas fuera del guion.
- No tapes los logos de marcas en la ropa de los personajes.
- No modifiques arte protegido del juego (comida Lotes 01 a 08, memorial de Gabriela Mistral v5, Torre Bauer v4) ni nada dentro de Assets\.
- Los chilenismos de CONSENSO_IA\CHILENISMOS_TRAILER.md son SOLO referencia: no los metas sin que el dueño lo pida.
- No detengas procesos que tú no iniciaste.
- Calidad antes que velocidad: si algo se ve barato, simple o con un corte sucio, corrígelo antes de entregar.
