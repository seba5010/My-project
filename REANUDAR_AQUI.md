# Reanudar Villa del Chef (pausa del 25 de diciembre de 2026)

La programación quedó detenida para formatear el PC. Este documento dice qué guardar, cómo dejar el PC listo y qué falta hacer, en orden.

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

Para iniciar el servidor de prueba: `$env:DEBUG="1"; .\.venv\Scripts\python.exe manage.py runserver`. Sin `DEBUG` exige `DJANGO_SECRET_KEY`.

## 3. Cómo quedó el juego

| Parte | Estado |
|---|---|
| Restaurante, último build comprobado | Pasada 176: 3.078 pruebas buenas y 3 fallidas de 3.090. El recorrido automático sirvió 6 clientes y no perdió ninguno. Las 3 fallas se corrigieron después, sin repetir la pasada. |
| Código actual | Compila sin errores para editor, PC y Android. **No se ha abierto en Unity ni jugado.** |
| Panel de objetivo, botón del teléfono y música nuevos | Puestos, sin revisar en pantalla. |
| Chef VS Chef (junta 3 y pelea) | Programado, sin probar. Sigue cerrado al público. |
| Multijugador por internet | Pantalla de salas con código, programada y sin probar. |
| Servidor Django y Rust | Rust: 12 de 12 pruebas. Django: 73 de 75; las 2 fallas eran comprobaciones mal escritas, se corrigieron y las 6 de partidas pasaron. Falta repetir las 75 juntas. |

## 4. Qué hacer, en orden

### A. Comprobar lo que ya está escrito
1. `python Reports/Dispatch/precompila.py`: debe dar 0 errores.
2. Copiar `Reports/Dispatch/unity_pass176.ps1` como pasada 177, con recorrido `tour13`. Corre pruebas, compila y juega sola. Unity debe estar cerrado.
3. Mirar en las capturas: el panel de objetivo (que quepa "PRÓXIMO OBJETIVO · COBRAR · ★x/5"), el botón del teléfono, los personajes quietos, la mesa de la caja y los clientes sentados. Escuchar la música.
4. Copiar el build bueno a `D:\escritorio\Villa del Chef`.

### B. Terminar Chef VS Chef y el multijugador
1. Partida contra la máquina, sola, con el build de desarrollo:
   `VillaDelChef.exe -qaDir "D:\tmp\vs1" -qaScene 02_Restaurant -qaNoIntro 1 -qaVs practica`
2. Partida entre dos copias con el servidor encendido. En las dos, además de lo anterior:
   - primera: `-qaVs crear -qaCodigo "D:\tmp\sala.txt"`
   - segunda: otra carpeta en `-qaDir`, `-equipo 2 -qaVs entrar -qaCodigo "D:\tmp\sala.txt"`
   - Borrar `sala.txt` antes de empezar. Las dos juegan igual para forzar el empate y la pelea.
   - En `player.log`, las líneas `[QA vs]` deben mostrar ventas cruzadas iguales y un solo ganador.
3. Revisar en las capturas `vs_*` el tablero, la pelea y la sala.
4. Para probar a mano: `VillaDelChef.exe -probar-vs`, teléfono, Multijugador, "ACTIVAR PRUEBA VS".
5. Para jugar de verdad por internet falta contratar un servidor y poner su dirección. Decide el dueño.
6. Hojas de pelea por chef (Codex): guardia, golpe rápido, golpe fuerte, cubrirse, recibir, caer y ganar. Mientras tanto usa las poses que ya existen.

Reglas acordadas: 90 segundos, gana quien vende más. Si la diferencia es de 5 % o menos, pelean a puños. El plan completo está en el capítulo 66 del Documento Maestro.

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
