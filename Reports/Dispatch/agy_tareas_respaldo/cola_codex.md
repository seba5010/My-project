COLA CODEX (uno a la vez)
1. [hecho] CHIBI_LUIFE_V3 (molde camilo)
2. [hecho 01:47, falta lamina AGY y OK dueno] VALENTIN_MARIA_V3: dueño rechazo v2 ("horribles"). Molde: maria sobre hoja dana (lentes, pelo largo castano); valentin sobre hoja belial; estilo de referencia conny (caras simples limpias, sombreado suave). Conservar v2 con sufijo _chibi_v2.
3. [hecho 01:53, falta OK dueno] LUIFE_CUELLO: acortar cuello de luife v3 en las 3 hojas (dueño 12-23: cuello muy largo); conservar v3 con sufijo _v3_cuello_largo.
4. [hecho 01:56, solo chef, respaldos se mueven en item 7] LUIS_SIN_UPPI: borrar logo Uppi de chaquetas chef negra y blanca de luis (falta respuesta: polera de calle tambien?).
5. Integrar aprobados (ninguno de valentin/maria/luife aprobado aun).
6. [corriendo 02:07, candidato] YISUS_COMPLETO (Codex): retratos chef + hojas chibi con molde aprobado.
7. Correcciones que salgan de AUDIT_SPRITESHEETS (Antigravity), de a una.
Despues de cada entrega de arte: Antigravity arma lamina comparativa.
7. [REVERTIDO COMPLETO 02:10: auditoria medida con alfa>50, Unity usa alfa>0; hojas ya estaban bien] FIX_AUDIT_NUEVOS (dueno 12-23: SOLO personajes nuevos; no tocar amaro, diego_serena, amelia ni el resto del elenco viejo): filas 4 y 5 miran ambas a la izquierda por diseno (no es defecto). Arreglos: pies a margen inferior 6 px en sebas c16..c23 (bm 7-8) y tori c16..c23 (bm 5, ademas asentar 1-2 px la cabeza en rbchef c16,c20); ajustes de 1 px en nico, nikol, seba, camilo, millaray, rafa; luis c17==c16 y c25==c24 (frames repetidos, dar variacion de paso). Respaldos _antes_audit. QA en Reports/L4_12/AGY/QA/.
8. [hecho 02:06] MOVER_RETRATOS_LUIS: mover luis_rnchef_con_uppi.png y luis_rbchef_con_uppi.png (+.meta) de Art/Characters/Friends/luis/ a Candidatos/Personajes_Nuevos/luis/ (respaldos dentro de carpeta del elenco).
9. [dado a iceman 02:20] FIX_PASS122: CicloServicioCompletoEditModeTests.Servicio_CobraPrecio... linea 153/213 'Expected same as null But was null' (CheckOrder). Detalle Reports/L4_12/pass122/fallas_detalle.txt. Dar a Codex al terminar CIERRE_SIN_CLIENTES_ATASCADOS (o a iceman si se libera antes).
10. [pendiente, siguiente agente libre] FIX_LISTENERS_UI: verificar M1-M10 de Reports/L4_12/AGY/AUDIT_SUSCRIPCIONES.md (CookStationUI, BuildUI AddListener lambdas) y corregir solo si los botones se reutilizan.
PASS123 (2603/2583/11 fallan), detalle Reports/L4_12/pass123/fallas_detalle.txt:
- A Antigravity al terminar QA_APERTURA_DIA: FixTactilEditModeTests x6 (Set Method not found for Instance: propiedad sin setter, usar campo backing) + AudioPausaEditModeTests duplicate (Destroy en edit mode: LogAssert o DestroyImmediate en editor).
- A iceman al terminar REV_CIERRE: EconomiaDecisiones Paciencia 0.6 (esperado 29.31, real 28.85; ver si hay otro factor real o error de la prueba; NO cambiar formula).
- A Codex al terminar FIX_LISTENERS_UI: TutorialCompletoEditModeTests x3 (CheckFinalState linea 230/133).
- Antigravity QA_APERTURA_DIA dejo AperturaDiaEditModeTests.cs (02:31) pero NO escribio informe; pedirle informe de que cambio despues de FIX_PASS123_AGY.
- [pendiente, siguiente libre] FIX_ALCANCE: H-02 ocultar ACTIVAR PRUEBA VS fuera de editor/development build; H-03 lista blanca de escenas en SaveManager.GetTargetGameplayScene (02_Restaurant, 03_Prologue); H-04 opcional. H-01 (desactivar 04/05/02_Plaza en Build Settings) NO: se hace al armar el build de lanzamiento, consultar dueno.
PASS124 (2627/2614/4 fallan), detalle Reports/L4_12/pass124/fallas_detalle.txt:
- Antigravity: AperturaDia x2 (RecipeManager.<Instance>k__BackingField no encontrado; QA_RECETAS cambio Instance a campo -> BindStatic debe buscar el nombre real).
- iceman: Paciencia ratio 1.0 en vez de 0.6 (pass empezo 02:36, su fix termino 02:40: puede ser version vieja; re-verificar en pass125 antes de reasignar).
- Codex: ListenersUi Catalogo_TrasCuatroRefrescos (Single linea 83, boton null).
- [pendiente, siguiente libre] FIX_T3_RECETAS: QaDatosRecetasEditModeTests.T3 usa Assert.Ignore por 37 recetas intermedias sellPrice=0; cambiar a filtrar intermedias y exigir precio>0 y tiempo>0 en platos vendibles (ver Reports/L4_12/AGY/AUDIT_PRUEBAS_OMITIDAS.md 3.4).
- [pendiente, iceman al terminar VS] REV_REPUTACION: revisar cambios de Antigravity QA_REPUTACION_PROPINAS (propina insatisfechos, AddExperience nivel a nivel, ReviewService) que no cambien formulas ni balance.
- [hecho 06:47] REV_FUENTES_Y_TUTORIAL_UI: retomar con --resume. Hallazgo parcial: 'En restaurante' mide ~102 px a 14 pt en tarjeta de 100 px (CharacterCardUI) y saludos de mas de 2 lineas.
- [en curso 06:48] REV_CRUZADA_CODEX: SaveManager (solo lectura), Atras/gamepad, avisos, arranque, mesas/ayudante, carne.
- [07:16] Codex AGOTADO hasta 28-dic 12:05 (cuenta actual). QA_FUGAS_MEMORIA quedo con informe; ultimo turno fallo al cerrar.

=== DECISIONES DEL DUENO 2026-12-24 (revision de monos nuevos) ===
APROBADOS: jerry, luis_oscar (ademas gabriel y reinaldo aprobados antes).
RECHAZADOS -> rehacer con Codex cuando vuelva (uno a la vez, arte 100% Codex, Antigravity arma lamina comparativa despues):
A. REHACER_LUIS_CHIBI: luis NO es version chibi. Rehacer las 3 hojas movimientos_rnormal/rbchef/rnchef en chibi 512x2048 4x16 celdas 128, cabeza asentada sobre el cuello, molde de mario/conny/camilo. Conservar las actuales con sufijo _no_chibi (no borrar).
B. REHACER_NIKOL: cortes mal hechos y doble frente (frames de frente repetidos donde deberia haber otra direccion). Rehacer cortes y direcciones de las 3 hojas; verificar cada direccion a 128 px por pose. Conservar actuales con sufijo _cortes_malos. Sin gorro azul.
C. REHACER_YISUS_COMPLETO: rechazado en TODOS sus disenos (retratos normal, chef blanco y chef negro, y hojas): son copia y pega de otros monos. Rehacer desde el original del dueno en _Drop_Archive/personajes nuevos/yisus con identidad propia (cara, pelo, ropa) y molde chibi aprobado. Conservar candidatos actuales en Reports/L4_12/AGY/QA/yisus (no borrar).
Pendientes de respuesta del dueno: maria, valentin v3, luife cuello corto.

## 2026-12-24 (tarde) - pedido del dueño: NPC maestro constructor
D. NPC_CONSTRUCTOR: nuevo NPC que se vea como maestro constructor (casco amarillo, overol o chaleco de obra, martillo, cinturón de herramientas), estilo CHIBI 512x2048 igual que mario/conny (cabeza asentada sobre el cuello), con hoja de movimiento completa y retrato circular 72x72 o 104x104 con marco de madera. Retrato en Assets/_Projet/Resources/Characters/npc_constructor_portrait.png (la secuencia ExpansionConstructionSequence ya lo carga si existe). Aparece cuando el jugador compra una expansión y la construye. Calidad premium (reglas 5 y 6 de AGENTS.md), sin placeholders.
E. VIDEO_CONSTRUCCION (después de D): clip corto con el motor de videos HyperFrames del constructor levantando una sala nueva del restaurante, para mostrar al comprar una expansión; sin voz IA, sin Vicuña/valle/Elqui. Decidir con el dueño si va dentro del juego (peso en Android) o solo como video promocional.

## 2026-12-24 (noche) - Codex disponible de nuevo el 26-dic 19:33 (verificado con ping)
F. SALUDO_JERRY_LUIS_OSCAR: hacer los 5 cuadros de saludo (s1..s5, 507x900 aprox, fondo transparente, mano subiendo y bajando, mismo estilo que video de introduccion/personajes_saludo_v2/{seba,conny}) para jerry y luis_oscar, en personajes_saludo_v2/{id}/ y copia en video de introduccion/intro_personajes/assets/cast/{id}/. Luego Claude los suma a construir_intro.py y re-renderiza la intro.
Orden al volver: A (luis) -> B (nikol) -> C (yisus) -> F (saludos) -> D (constructor) -> E (video constructor, preguntar al dueno).

## G. Banco 5010 (ficticio) — arte pendiente
- `Resources/UI/Phone/icon_app_bank.png`: ícono de app del Banco 5010, mismo tamaño y estilo que `icon_app_shop.png`. Sin parecido a bancos reales.
- Máquina de tarjeta chica (sprite 32x32, PPU 16) para apoyar junto a la caja registradora.
- No tocar archivos existentes ni sus .meta. Dejar candidatos en Reports antes de instalar.

## H. Iconos de Construir, Inventario y Almacén (2026-12-24)
Reemplazar los provisorios `Assets/_Projet/Resources/UI/Phone/icon_app_build.png`, `icon_app_inventory.png` e `icon_app_storage.png`
(96x96, mismo marco crema con borde de madera que `icon_app_shop.png`). Construir: martillo y tabla; Inventario: caja con verduras;
Almacén: muebles guardados bajo una lona. `icon_app_bank.png` (G) también es provisorio. No tocar los `.meta` ni las boletas de `UI/Receipts/`.

## REGLA DEL DUEÑO 2026-12-24 (noche): chibi en el juego, humanizados para videos
- Toda hoja de movimiento (spritesheet) del juego va en versión CHIBI (512x2048, molde mario/conny). Nunca humanizada.
- Las versiones humanizadas ya creadas NO se borran ni se rehacen: quedan como personajes para videos
  (p. ej. `Reports/L4_12/AGY/tres_matrices/`, y las hojas de luis actuales al pasar a sufijo `_no_chibi`).
- No instalarlas en `Resources/Characters` ni usarlas como molde de una hoja chibi.

## I. PEDIR LA CUENTA: mano levantada (pedido del dueño 2026-12-24)
Al terminar de comer el cliente pide la cuenta (`CustomerController.RequestBillRoutine`). Hoy llama con un globo que se agita; falta el gesto.
- Por personaje jugable: 4 cuadros CHIBI sentado de frente levantando un brazo y bajándolo, celda 128x128, mismos pies, cabeza y escala que la
  última pose de `Sit` de su hoja `movimientos_extended_reconstructed.png`. Archivo aparte `{id}_levanta_mano.png` (512x128). No modificar las hojas existentes.
- Empezar con UNO (conny) como muestra y mandarlo a revisión antes de hacer el resto.
- Dejar candidatos en Reports, sin instalar.

## J. AUDITORÍA DE TODAS LAS HOJAS DE PERSONAJES (pedido del dueño 2026-12-25)
"audita todos los spreadsheets con codex cuando vuelva". Va PRIMERO en la cola, antes de A.
Alcance: las 34 hojas de cada personaje (normal, chef blanco, chef negro) y las `Extended/movimientos_extended_reconstructed.png`
(Sit filas 0-3, Jump 4-7, Eat 8-11, Talk 12-15; orden frente, espalda, izquierda, derecha; celda 128x128).
1. Mirar cada dirección a 128 px por pose y anotar en `Reports/L4_12/CODEX/AUDITORIA_HOJAS.md`: dirección equivocada, doble frente, corte, cabeza despegada,
   salto de escala entre cuadros, pies fuera de la base, objeto dibujado que no corresponde, no chibi.
2. Fallas de la fila Sit ya encontradas por Claude (hoja de contacto `D:/tmp_render_vdc/sit_all.png`):
   - luis_oscar: en cuclillas en las 4 direcciones (la captura que mandó el dueño). Es el más urgente.
   - luis: en cuclillas o piernas cruzadas. jerry y gabriel: sentados en el suelo con piernas cruzadas.
   - duvan: izquierda y derecha están DE PIE. reinaldo: trae una silla plegable dibujada dentro del sprite.
   - seba: izquierda de pie o en otra escala (la derecha está bien). nikol: pies recogidos de lado.
   - Confirmar de lado: juan, carlos, sebas (piernas muy bajas).
   - seba, salto a la derecha: el tercer cuadro mira a la izquierda.
3. Molde correcto de Sit: amaro, andrea, conny, mauricio, millaray, mario, maty_hermano. Cadera a media altura, muslos hacia adelante, pies juntos abajo;
   el juego dibuja la silla aparte (nunca dentro del sprite) y baja al personaje 0,28 a 0,38 unidades (`Chair.SitOffset`), así que NO compensar altura en el dibujo.
4. Corregir solo las filas malas, en chibi, conservando el original con sufijo `_antes_auditoria`. Tira de QA por personaje y aprobación del dueño antes de instalar.
5. FILAS DE REPOSO (F0, F2, F4, F6) CON PASOS (aviso del dueño 2026-12-25: "cuando me quedo quieto sale en movimiento").
   Claude dejó los clips Idle_* fijos en el cuadro más parado (no tocó las hojas). Lámina: `Reports/L4_12/AGENTES/personajes_quietos.png`.
   Falta REDIBUJAR porque en estas filas ningún cuadro está parado (el personaje queda congelado a medio paso):
   - amaro chef negro y blanco: F4 y F6. benja_bacaba chef negro y blanco: F4 y F6. carlos chef blanco: F4 y F6; chef negro: F6; normal: F4 (y piernas cortadas en F2, F4, F6).
   - marina: F2. andrea chef blanco: F2. erin normal, negro y blanco: F2. amelia: F2.
   - Dudosas, confirmar: bastian chef F4/F6, andres_arica chef blanco F4/F6, duvan F4/F6, belial chef negro F4/F6, juan chef negro F2.
6. UNIFORME BLANCO MAL PINTADO (una franja blanca plana encima de la ropa, bordes cortados): diego_serena, erin, mario y maty_hermano chef blanco (todas las filas);
   además filas de cocinar F10 de benja_bacaba, carlos, bastian y andres_arica chef blanco. Rehacer el uniforme como el de seba o jorge.

## K. HOJAS DE PELEA DE CADA CHEF (pedido del dueño 2026-12-25)
**ANULADA: las dibuja Antigravity y el dueño aprobó ese estilo. No hacer nada de esta sección.**
Para la tercera ronda de Chef VS Chef: los chefs rompen el tablero, aparece el VS y se pelean con puños, saltos, patadas y defensa.
El juego ya las carga solo: basta con dejar el PNG en su lugar. Mientras falte la de un chef, ese chef pelea con las poses que ya existen.

Archivo: `Assets/_Projet/Resources/Characters/Pelea/{id}_negro.png` y `{id}_blanco.png` (uniforme negro y blanco). Fondo transparente.
Medida exacta 512x1024: 4 columnas y 8 filas de 128x128. Versión CHIBI, misma escala y mismos pies que la fila de caminar de lado del personaje.
TODAS LAS FILAS MIRAN A LA DERECHA. El juego hace el espejo para el rival; no dibujar el lado izquierdo.
| Fila | Pose | Cuadros 1 a 4 |
|---|---|---|
| 1 | Guardia | puños arriba, balanceo suave que se repite |
| 2 | Puño | carga, extiende, brazo totalmente estirado, recoge. Se repite rápido (3 seguidos), así que el cuadro 1 debe calzar con el 4 |
| 3 | Patada | levanta la rodilla, gira la cadera, pierna estirada al frente, baja. El cuadro 3 también se usa en el aire como patada voladora |
| 4 | Salto | se agacha, impulso, en el aire, cae |
| 5 | Defensa | sube los brazos, los cruza frente a la cara, aguanta, empuja |
| 6 | Golpeado | cabeza hacia atrás, cuerpo doblado, tambalea, se recupera |
| 7 | Caído | pierde el equilibrio, cae, en el suelo, en el suelo con estrellas |
| 8 | Victoria | aprieta el puño, lo levanta, brazos arriba, sonríe |
La pelea es en tiempo real, con pad y botones: un puño dura 0,28 s y una patada 0,46 s. Las poses tienen que entenderse de golpe.
Los desplazamientos (avanzar, elevarse) los hace el juego: en el dibujo el cuerpo se queda al centro de su celda, sin salirse.
Tono cómico, con harina si hace falta, sin sangre. Conservar ropa, logos, cabeza y proporciones de cada personaje.
Hacer primero SOLO `conny_negro.png` como muestra, con su lámina de QA y línea roja en el piso, y esperar la aprobación del dueño antes del resto.

## L. APOYO EN HOJAS DE PELEA (2026-12-25; reemplaza a K)
El dueño quiere las hojas de los 32 personajes cuanto antes y Antigravity solo da unas 10 imágenes cada 5 horas.
1. Prueba con UNA imagen: `sebas_blanco_1`, con el mismo encargo de `Reports/Dispatch/arte/lote_pelea.py` (referencia `pelea_arte/ref`, guía `poses_1.jpg`). Claude la compara con las de Camilo, Conny y Seba.
2. Si el estilo calza, Codex hace los uniformes blancos y Antigravity sigue con los negros y las hojas de caminar. Si no calza, no seguir.
