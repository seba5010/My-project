# Reanudar Villa del Chef (pausa del 25 de diciembre de 2026)

La programación quedó detenida para formatear el PC. Este documento dice qué guardar, cómo dejar el PC listo y qué falta hacer, en orden.


## PAUSA DEL 26-dic a las 20:15 (leer primero; lo de abajo es de pausas anteriores)
El dueño pidió pausar todo. No quedó nada corriendo. El código compila. Nada de hoy está en git.

**Para seguir, en este orden:**
1. Antigravity (cuota desde las 20:43): `bash /d/tmp_render_vdc/SECCIONES_241.sh` y, al terminar, `bash /d/tmp_render_vdc/MAPA_240.sh`. Encargos en `Reports/Dispatch/agy/`.
2. Probar con `Reports/Dispatch/ciudad_233.ps1` y luego `Reports/Dispatch/secciones.ps1` (nunca con Unity abierto). Última vez: ciudad 78 de 81; secciones 1 falla y S10 con 208 MB, causa explicada en SECCIONES_241.
3. Codex, cuadros de pelea: `python Reports/Dispatch/arte/cola_frames.py` (sigue solo desde rafa_2; su límite volvía cerca de las 20:56).
4. Fachadas de Chacabuco dibujadas y sin instalar: `Reports/Dispatch/arte/fachadas/chacabuco.py`. Faltan dos respuestas del dueño: si las aprueba con los nombres El Carrito Cojo y La Cataplasma, y si la vereda va de cuadros o gris.
5. Después: fachadas de la plaza (norte y poniente) con las fotos de `_Drop_Archive/ReferenciasLocales` 01 a 23; pruebas completas 222; recorridos pc13 y movil14; copiar el juego a `D:\escritorio\Villa del Chef`.

## 0. Estado al 25-dic a las 23:45
El código compila sin errores. La última prueba completa (pasada 191) dio 3.155 pasadas, 0 fallas y 9 sin ejecutar.
- **En curso:** pasada 192, compilación y recorrido `movil2` en modo celular. En la 192 falla `DineroChileno_EveryCoinAndBillHasItsOwnDrawing` hasta que estén los billetes.
- **Dibujos de pelea (Antigravity, cuota desde las 03:27):** orden Diego Serena, Sebas, Mario, Belial y el resto, primero todos en negro. `Reports/Dispatch/arte/cadena_pelea.py 6 0` sigue sola hasta terminar. Regla: comparar cada lámina con la ilustración original (`pelea_arte/ref`) y rechazarla si no es fiel. Medida aprobada: Conny, Camilo y Seba.
- **Billetes:** orden `Reports/Dispatch/agy/DINERO_3.txt`; se instalan con `empaqueta_dinero.py`. Mostrar al dueño antes.
- **Hojas negras arregladas en 11 personajes** con `recorta_uniformes.py`; las anteriores están en `Reports/Dispatch/arte/uniformes_negros/antes`.
- **Pendiente de arte:** uniformes blancos dañados de Diego Serena, Erin, Mario y Mati; Juan con camisa gris al levantar cajas; Luis, Nikol y Yisus (Codex, 26-dic 19:33).
- **Partida larga (camp3):** terminada, sin pérdidas al continuar ni al reabrir.

## 1. Antes de formatear

- [ ] Copiar la carpeta completa `D:\escritorio\juego creado\My project` a un disco externo. GitHub no tiene los respaldos, las conversaciones ni las fotos de la ciudad.
- [ ] Guardar aparte la clave de NVIDIA (`C:\Users\seba5\.nvidia_api_key.txt`), o crear otra después.
- [ ] Si también se borra el disco D, copiar además `D:\escritorio\Villa del Chef` (el juego compilado), los videos y mapas de `D:\escritorio` y `D:\herramientas\dsh`.

**El trabajo del 25 de diciembre está en GitHub** (`https://github.com/seba5010/My-project`, rama `main`). La escena de la ciudad, `05_Vicuna.unity`, pesa demasiado para GitHub: su versión completa está comprimida en `Respaldo_Escenas/`, con instrucciones en `LEEME.md`.

Estas carpetas nunca van a GitHub, así que solo se salvan copiándolas: `Respaldo_PC_2026-12-24/`, `Respaldo_PC_2026-12-25/`, `_Drop_Archive/` (referencias y fotos de la ciudad) y `Builds/`. El repositorio es público y los respaldos tienen conversaciones y partidas.

## 2. Después de formatear

1. Instalar Unity Hub y Unity **6000.6.2f1** con Windows y Android, Git, Node 24, Python 3.10 y 3.11, Antigravity, Claude Code y Codex. Iniciar sesión en cada uno.
2. Dejar el proyecto en la misma ruta: `D:\escritorio\juego creado\My project`.
3. Devolver memoria, conversaciones, skills y partidas con la tabla de `Respaldo_PC_2026-12-24/LEEME_PRIMERO.md`, usando los archivos de `Respaldo_PC_2026-12-25/`, que son más nuevos.
4. Abrir el proyecto en Unity y esperar a que importe. Se crearán solos los `.meta` de cuatro archivos nuevos: `Junta3Logica`, `PeleaLogica`, `Junta3UI` y `VsJunta3EditModeTests`.
5. Decirle a Claude: «lee REANUDAR_AQUI.md y continúa».

Servidor, desde `villa_chef_api/`:

```powershell
py -3.10 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
```

El módulo de Rust `salas_rs` se compila aparte con `cargo build --release` en `villa_chef_api/salas_rs`. El archivo `salas_rs.dll` que resulta se copia como `.venv\Lib\site-packages\salas_rs.pyd`. En este PC maturin fallaba con "Acceso denegado", y hubo que usar la copia de `llvm-ar.exe` de Unity como `dlltool.exe`. Si se conserva el disco D, Rust sigue en `D:\herramientas\rust`.

**Hecho tras el formateo (2026-12-25):** Python 3.10.11 está en `D:\Python310` (con Pillow y numpy), `.venv` ya apunta ahí y Rust sigue en `D:\herramientas\rust`. Para `cargo` hay que definir `RUSTUP_HOME`, `CARGO_HOME` y `PYO3_PYTHON=D:/Python310/python.exe`, y agregar `cargo\bin` y `llvm` al PATH.

Para iniciar el servidor de prueba: `$env:DEBUG="1"; .\.venv\Scripts\python.exe manage.py runserver`. Sin `DEBUG` exige `DJANGO_SECRET_KEY`.

## 3. Cómo quedó el juego

| Parte | Estado |
|---|---|
| Restaurante, último build comprobado | Pasada 176: 3.078 pruebas buenas y 3 fallidas de 3.090. El recorrido automático sirvió 6 clientes y no perdió ninguno. Las 3 fallas se corrigieron después, sin repetir la pasada. |
| Código actual | Compila sin errores para editor, PC y Android. **No se ha abierto en Unity ni jugado.** |
| Panel de objetivo, botón del teléfono y música nuevos | Puestos, sin revisar en pantalla. |
| Chef VS Chef (junta 3 y pelea) | Programado y jugado solo en el juego compilado. Pelea en tiempo real con combos, interfaz propia (barra de vida en forma de sartén), escenario, público y efectos. Probada también por red, con apuesta de monto libre entre dos personas. Sigue cerrado al público. |
| Banco 5010 | Cuenta de ahorro en el teléfono: 1 % por día trabajado, hasta $500.000. La sucursal con depósito a plazo y préstamos queda para la ciudad. |
| Multijugador por internet | Pantalla de salas con código, programada y sin probar. |
| Servidor Django y Rust | Rust: 15 de 15 pruebas. Django: 84 de 84. Guarda los resultados del VS, tiene ranking, borra cuentas y registra el nivel. Probado con dos jugadores conectados por red (2026-12-25). |

## 4. Qué hacer, en orden

### A. Comprobar lo que ya está escrito
1. `python Reports/Dispatch/precompila.py`: debe dar 0 errores.
2. Copiar `Reports/Dispatch/unity_pass176.ps1` como pasada 177, con recorrido `tour13`. Corre pruebas, compila y juega sola. Unity debe estar cerrado.
3. Mirar en las capturas: el panel de objetivo (que quepa "PRÓXIMO OBJETIVO · COBRAR · ★x/5"), el botón del teléfono, los personajes quietos, la mesa de la caja y los clientes sentados. Escuchar la música.
4. Copiar el build bueno a `D:\escritorio\Villa del Chef`.

### B. Terminar Chef VS Chef y el multijugador
1. Con el build de desarrollo listo y Unity cerrado: `powershell -File Reports/Dispatch/vs_auto.ps1 -name vs1`. Juega sola una partida contra la máquina y otra entre dos copias con el servidor local.
2. Las carpetas de `-qaDir` y `-qaCodigo` tienen que estar dentro del proyecto: lo que se ejecuta desde esta carpeta corre con permisos bajos y no puede escribir afuera. En `player.log`, las líneas `[QA vs]` deben mostrar ventas cruzadas iguales, un solo ganador y el récord que manda el servidor.
3. Revisar en las capturas `vs_*` el tablero, la pelea y la sala.
   Con `-apuesta 7500` las dos copias apuestan solas; `graba_vs.ps1` graba una partida para video y `video de introduccion/tiktok_peleas/guion.py` arma el TikTok.
4. Para probar a mano: `VillaDelChef.exe -probar-vs`, teléfono, Multijugador, "ACTIVAR PRUEBA VS".
5. Para jugar de verdad por internet falta contratar un servidor y poner su dirección. Decide el dueño.
6. Cuadros de pelea por chef: los dibuja Antigravity con `Reports/Dispatch/arte/cadena_pelea.py` (retoma sola lo que falte). Quedan en `Reports/Dispatch/pelea_arte/hojas`; se miran y se pasan al juego con `empaqueta_pelea.py`. Cada personaje lleva 5 imágenes: 2 de negro, 2 de blanco y 1 de caminar con los dos trajes. Van listos Camilo, Conny y Seba en negro, de 32. La hoja de caminar se guarda como `id_paso`; la primera (Camilo) hay que mirarla y copiarla a `pelea_arte/guia/poses_3.jpg` para que la cola pida las demás. La interfaz se arma con `interfaz_pelea.py` y se instala con `pasa_interfaz.py`.

Reglas acordadas: 3 rondas. Las 2 primeras son de conectar 3, de 90 segundos cada una, y gana la ronda quien vende más (5 % o menos de diferencia: nadie la gana). Si quedan iguales, la tercera es la pelea: rompen los tableros, aparece el VS y pelean en tiempo real con pad y botones (60 segundos o nocaut), nunca por turnos. Controles de PC: A/D mover, W saltar, J puño, K patada, L defensa. El plan completo está en el capítulo 66 del Documento Maestro.

### C. Mapa y fotos de la ciudad
1. Mapa v2: el script es `mapa2.py` y la imagen `_Drop_Archive/ReferenciasLocales/MAPA_LUGARES_v2.png`. Falta:
   - destapar el punto 23 (SuperBodega aCuenta), cubierto por el nombre del Museo de Arte Sacro;
   - agregar los lugares 65 a 76 (cafeterías y reposterías), entre ellos el 67, Heladería El Gelatto, Gabriela Mistral 436;
   - agregar el 77, Hostal Ashpai, Gabriela Mistral 180, y crear su carpeta;
   - revisar otros alojamientos: Hostal Al Yaras, Esquina Elquina, Las Delicias;
   - dejarlo en `D:\escritorio\Mapa de Vicuna v2.png` y actualizar `INDICE.md`.
2. Fotos: hay 547 descargadas y **ninguna repartida todavía**. Están en `Respaldo_PC_2026-12-25/trabajo_claude/scratchpad/fotos/`, con su origen en `fuentes.json`. La lista de elegidas está en la sección 6. Al copiarlas, anotar la fuente y "solo referencia privada, no publicar".
3. Quedan 41 carpetas sin fotos. Hacer una página con un enlace de Street View por lugar para capturarlas a mano: Google no permite la descarga masiva.
4. La ciudad se construye después de lanzar el restaurante.

### D. Arte
1. Constructor: el dueño eligió la **opción C**, en versión normal (no chibi) para la cinemática. Faltan sus hojas (Antigravity). Referencia: `Reports/Dispatch/constructor/v3/modelo_c.jpg`.
2. Cinemática de la obra: detenida hasta que el dueño apruebe el constructor terminado. Propuesta en `Reports/Dispatch/cinematica_obra/propuesta/`.
3. Codex vuelve el 26 de diciembre a las 19:33. Su cola está en `Reports/Dispatch/agy_tareas_respaldo/cola_codex.md`. Primero la J (revisar todas las hojas), después A, B, C, F, D, E, G, H, I y las hojas de pelea.
4. Luis, Nikol y Yisus: rehacer en chibi. Luis y Nikol están ocultos en el juego.

### E. Detalles
1. Créditos de la música nueva en `LEGAL_MANIFEST_AND_ATTRIBUTIONS.md` y `AUDIO_MANIFEST_AND_COVERAGE.md`.
2. Ortografía: 67 hallazgos en `Reports/L4_12/AGENTES/TEXTOS.md`. Los más graves son cinco `¿?` sueltos en `FullProfiles/sebas.json`.
3. Rediseño de los demás menús: auditoría en `Reports/L4_12/AGENTES/AUDITORIA_MENUS.md`.
4. Prueba en un teléfono Android real.

## 5. Decisiones que esperan al dueño
- Aprobar el constructor terminado, y con eso la cinemática.
- Dar el visto bueno al rediseño de los otros menús.
- Aprobar a María, Valentín v3 y el cuello de Luife.
- Elegir servidor para el juego por internet.
- Autorizar la subida a GitHub.

## 6. Fotos elegidas (código de la imagen → carpeta)
- 01: 6ba04337ce
- 06: b89bd51524, c07f8aa25d
- 07: 82e415e554 (382c3eaca9 y 686a19147f están retocadas, no confiar)
- 09: 194374251b
- 10: 88473c7a29, 7aa01e7c06, 2f4b4d8022
- 12: ebf945f13b, ee759d3eaa, 2e7dd9bf95, 9d2cca40c5
- 13: 12489cb18c
- 15: 708d8b2abf, b326e07d39, d0d8c7be53, 6c1b469afe
- 16: 890826ba07
- 20: e16a969779
- 24: 348a46b379
- 25: fc8aaff0c3, 0feebfa0d2, 914e4ff9a0, b988726064
- 27: 8f9261bb4f, ca2920ee5e, 52694498ae
- 28: edd6548323, 014c53a3fc, 073f0738e9, b8ee63492f
- 32: 2d95bc5c59, 9313402645
- 36: 49b9637789, dea3df9508, 3f218df847
- 40: 61cd8fa5ca, a59113a176, 427f089a50
- 43: b58e31f102, f9b7391432
- 46: e1a634eddd, e7268ca0f6
- 51: 1b7d6a1d0e, b489019b8f, 7f210934cd, 088f88f815, 134ceeff4e
- 53, 63 y 05: 9b5b958c15, 242c16ac05, 57e27bc239, 190af0bf69, c7fbc763ae

No usar las fotos con escolares (carpetas 41 y 44).

## 7. Reglas que siguen vigentes
- Nada se sube a GitHub sin que el dueño lo pida.
- No tocar el arte protegido: comida de los lotes 01 a 08, memorial de Gabriela Mistral v5 y Torre Bauer v4.
- No borrar arte viejo ni candidatos.
- El lanzamiento es solo el restaurante y la intro, en Android y PC. Ciudad, internet y ranking van después.
- El resto está en `AGENTS.md`.
