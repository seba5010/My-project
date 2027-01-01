# Encargo 294: menu para configurar los controles tactiles
Pedido del dueno (en su celular 20:9, 1080x2400): "el pad lo noto muy chico podrias generar un menu para configurar el tamano y el orden y posicion dentro de la pantalla".
Archivos base: Scripts/UI/MobileTouchControlsUI.cs, VirtualJoystick.cs, UI/Multiplayer/ControlesPelea.cs, PauseMenuUI.cs, PhoneUIController (Ajustes), Input/EntradaActual.cs. Ya existe un modo de mover el joystick (StartEditMode/EndEditMode, PlayerPrefs TouchPad_*): amplialo, no hagas uno paralelo.

1. Tamano de fabrica mas grande. Hoy: joystick 128, accion 80 (unidades del canvas). Que el joystick mida cerca de 27 % del alto de la pantalla y la accion cerca de 18 %, sin tapar HUD, telefono, COBRAR ni comandas. Quien ya tenia una posicion guardada la conserva.
2. Pantalla "MIS CONTROLES" a pantalla completa, sobre el juego oscurecido, con los controles REALES en su lugar. Dos pestanas: RESTAURANTE Y CIUDAD (joystick, accion) y PELEA (pad, puno, patada, defensa, salto).
   - Tocar un control lo elige (borde dorado). Se arrastra con el dedo a cualquier parte.
   - Tamano del elegido: botones - y + grandes y porcentaje, de 60 % a 200 %. Transparencia tambien (30 % a 100 %).
   - Botones rapidos: CHICO, NORMAL, GRANDE (todos a la vez), y ZURDO / DIESTRO (espejo de todo).
   - RESTAURAR, CANCELAR, GUARDAR. Atras/ESC = cancelar (usa UIInputFocusGuard como los otros menus; mundo y camara quietos mientras este abierto; en la pelea contra maquina, pausar solo si ya existe pausa, nunca en linea).
   - Nada puede quedar fuera del area segura. Si dos controles se tapan mas de un tercio, aviso en texto y no deja GUARDAR.
3. Entradas: Pausa (boton CONTROLES), Ajustes del telefono y menu principal > Opciones si ya hay seccion de controles. Solo cuando MobileTouchControlsUI.IsMobilePlatform(); en PC no se ve nada (R28).
4. Guardado: PlayerPrefs, nunca la partida. Posicion como fraccion del area segura (sirve en cualquier pantalla y al cambiar escala de interfaz), tamano y transparencia por control. Pasa los TouchPad_* viejos una sola vez.
5. El radio del joystick, la perilla, la zona de toque y el modo flotante escalan con el tamano. El pad y botones de la pelea leen lo mismo al crearse y al volver del menu, para jugador 1 en su vista.
6. Logica pura aparte y probada (clase nueva DisposicionControles): fraccion<->posicion, limites, espejo, solape, porcentajes, migracion. Prueba tambien 16:9, 20:9 y 4:3, y que PC no crea nada.
Informe: Reports/L4_12/CONTROLES_294.md
