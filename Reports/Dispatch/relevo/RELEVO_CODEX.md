# Relevo de Claude a Codex (2026-12-28, 20:10)
El dueño (Seba) pidió: "manda a codex a ser tu relevo que se encargue de todo lo pendiente". Responde siempre en español, corto y con palabras simples. Lee AGENTS.md completo primero. Avanza en este orden y anota cada paso en Reports/Dispatch/relevo/AVANCE.md.

## Reglas que no cambian
- Nada de git (ni commit, ni push, ni checkout, ni reset). El repo es público. No borrar archivos ajenos.
- No tocar arte protegido ni sus .meta, QuestSO.cs, SaveData.cs, SaveManager.cs ni el formato de la partida. No tocar ProjectSettings/Android. Pruebas nunca con la partida real.
- No poner la dirección del servidor, correos, llaves ni chats de amigos en ningún archivo del repo. villa_chef_api/mini_pc es trabajo del dueño: no tocar.
- No cerrar programas que no abriste. Un solo Unity a la vez; mientras Unity compile, prueba o arme el juego, no editar .cs ni agregar archivos en Assets. Ventanas siempre con -monitor 1.
- Sin instalar programas, sin servicios pagados, sin modelos locales. No descargar música ni fotos al juego.
- No usar nunca -qaGanaAsaltos. No instalar la intro nueva ni la cinemática de la obra: el dueño no las aprobó.
- Si algo necesita una decisión del dueño, anótalo en AVANCE.md y sigue con otra cosa.

## 1. PRIMERO: pelea grabada (pedido de hoy)
"graba una pelea entre seba y luis bruna en el cerro de la virgen". Seba = id `seba`. Luis Bruna = id `luis` (gorra con montaña, lentes azules). Ambos tienen lámina negra; `luis` está oculto como jugable, y hay que comprobar que -qaChefs lo acepte sin hacerlo jugable para el público.
Comando (PowerShell): Reports/Dispatch/graba_vs.ps1 -name seba_luis -chefs "seba,luis" -juego pelea -extra "-qaEscenario cerro"
Saca cuadros y sonido en Reports/QA_Capturas/seba_luis/video. Usa el juego ya armado en Builds/Windows/VillaDelChef. Unir con ffmpeg (video de introduccion/motor_video/.venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe), H.264 yuv420p y audio AAC, a "Reports/QA_Capturas/Seba vs Luis Bruna - Cerro de la Virgen.mp4". Mirar varios cuadros: que sean ellos dos, que el fondo sea el cerro y que haya sonido. Sin voz agregada.

## 2. Arreglar las pruebas que fallaron
Salida: Reports/L4_12/pass292/editmode.xml (leer con D:/tmp_render_vdc/fallas.py). Correr todo: bash /d/tmp_render_vdc/pase292.sh (unos 8 min).
Compilación rápida: D:/Python310/python.exe Reports/Dispatch/precompila.py (deben salir 4 líneas con 0 errores).
Fallas vistas (el XML puede tener más):
- TutorialPrimerClienteEditModeTests (A6_ExplainQuestsAndFinish..., CompraAnteriorAlPasoNoCuenta...), TutorialToStoryEditModeTests.Shortcuts..., TutorialUiEditModeTests.NextAndSkipButtons...: aparecieron tras integrar el tutorial con pistas (TutorialManager, TutorialUI, CookingStation, CustomerController). Averiguar si la falla es del código o si la prueba describe el orden antiguo. No debilitar pruebas para que pasen.
- VicunaCity2026EditModeTests: Manzanas1_FachadasSolidas... (hueco en X=52) y RestaurantFrontage... (frente de 8, ahora 5): son por mi cambio de la fachada, ver abajo. Ojo: falta comprobar que el hueco x 52..53,5 no deje un espacio feo.

## 3. Lo que cambié hoy, sin probar en el juego
- RedVialCiudad.cs: tramos de calle que no existen (Infante al norte de y 117; Carrera Pinto x -23..15 y al oriente de 101). Los autos ya no pasan por ahí. Faroles igual (StreetLampRuntimeSpawner).
- Puerta del restaurante en la ciudad: estaba detrás del edificio. Ahora va delante de la puerta dibujada (sur). Fachada subida 2,25; llegada (56,-13.4) en ShopTransitionManager, RestaurantExitDoorTrigger y 02_Restaurant.unity; RestaurantFacadeStage ajusta el muro; escena Ciudad_S14_Chacabuco.unity; constructor VicunaCity2026; GuiaCiudad (paso en x 52,7). 05_Vicuna.unity no se tocó.
- RestaurantBootstrap no deja al jugador sobre la calzada. Pruebas nuevas en TransporteCiudadEditModeTests.
- Integrados antes: mapa (M_MAPA), tutorial (E_TUTORIAL), rendimiento del servidor (72 pruebas bien).
Falta: armar con bash /d/tmp_render_vdc/ciudad303.sh, probar -qaTutorial ayuda, -qaTutorial 1, ciudad de noche, -transporte y salir/entrar del restaurante.

## 4. Copias de agentes en D:\vdc_ag
Integrar: D:/Python310/python.exe D:/vdc_ag/integra.py TAREA --ver, y sin --ver. "choques" mayor que 0 no se escribe: se mezcla a mano. Encargos en Reports/Dispatch/oc/*.txt.
- D_PUERTAS terminó. Revisar con cuidado VendorBuilding.cs: pone la puerta al norte cuando la calle está al norte, pero las fachadas tienen la puerta dibujada abajo y no al centro. No integrar eso tal cual. No pisar RestaurantDoorTrigger.
- C_CIUDAD: ya tomé lo bueno. NO integrar.
- U_MAPA2 quedó a medias (se cayó internet): revisar qué hay o hacerlo. Imagen lista: Resources/UI/Mapa/ciudad_mapa.png, cubre x -96..247, y -88..193.
- Sin hacer: I_MISIONES, O_RING, F_LUZ, J_POOL, S_CIUDAD_LINEA, K_NUBE.
- Consenso: Reports/L4_12/consenso_proyecto (2 votos). Preparar resumen; decide el dueño.

## 5. Defectos vistos en las capturas (tour303)
Mensajes: "Bandeja" pegado al borde. Radio Elqui: "Compartir lo que escucho" se sale de la tarjeta. Teléfono: el objetivo se corta abajo. Pausa: "Guardar y salir" pisa el marco y "Normal" casi no se lee. Transferencias: capturar de nuevo, salió a medio aparecer.

## 6. Arte
Uniformes blancos: siguen andrea, reinaldo, jerry, juan, luis_oscar, gabriel, luis, amaro, bastian, dafne, dana, diego_vallenar, diego_serena, duvan, erin, valentin, jorge, mauricio, camilo, conny, seba; andres_arica al final. Cola: Reports/Dispatch/arte/cola302_codex.sh (una sola tarea de Codex a la vez). Instalar con TRAJE=blanco bash Reports/Dispatch/arte/prepara24.sh ID, mirar la comparación y luego empaqueta_pelea.py. Después ropa normal, luis/nikol/yisus chibi y personal de los locales. Objetos y fondos solo al terminar los personajes.
Listos sin instalar: fondo del ring (gimnasio Munizaga), hospital, bicicleta, scooter, saco.

## 7. Esperan respuesta del dueño (no decidir)
Calle del gimnasio; precio y sueldo del ayudante; intro nueva; veredas; subida a git; repo privado; nombres de locales nuevos.
Lista completa de 32 puntos: Reports/Dispatch/encargos/LISTA_302.md.

## 8. Orden del dueño (20:25): delegar
"la idea de codex es que delegue a open code, antigravity, deepseek". Codex dirige, revisa e integra; no programa lo que ellos pueden hacer. Claude dejó corriendo: OpenCode (I_MISIONES, S_CIUDAD_LINEA), Antigravity (F_LUZ, K_NUBE), DeepSeek con Nemotron (O_RING).
- Una tarea está lista cuando aparece INFORME.md en D:\vdc_ag\TAREA. Revisar con integra.py TAREA --ver, corregir, integrar y compilar.
- Para pedir algo nuevo: escribir el encargo en Reports/Dispatch/oc/NOMBRE.txt y agregar el nombre en Reports/Dispatch/relevo/PEDIDOS.txt. Los agentes se lanzan desde fuera del espacio de Codex, que no puede abrirlos ni abrir Unity o el juego.
- Lo que haya que probar en Unity o en el juego también va en PEDIDOS.txt.
- La pelea de Seba y Luis la graba Claude: no repetirla.
- Seba vs Luis ya grabado y armado por Claude. F_LUZ y K_NUBE quedan con Codex (ya los tenía). Antigravity no puede entrar: el dueño debe iniciar sesión.
- Listas para revisar e integrar: O_RING (DeepSeek; el JSON va en Assets/_Projet/Resources/Interiores, no en Assets/Resources; el fondo se busca en la carpeta de interiores) e I_MISIONES (OpenCode; se cruza con lo que ya hiciste en misiones y RestaurantPayments, tomar solo lo que falte).
- 21:05: el dueño pide que Codex siga con los dibujos. Lista y medidas en Reports/Dispatch/relevo/LISTA_DIBUJOS.md. La fila de uniformes blancos parte sola cuando termine este relevo.
