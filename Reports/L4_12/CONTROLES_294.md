# Encargo 294: menú "MIS CONTROLES"

## Cambios (Assets/_Projet/Scripts)
- UI/DisposicionControles.cs (nuevo): lógica de tamaño, posición (fracción del área segura), límites, espejo, solape, guardado y migración de TouchPad_*.
- UI/MisControlesUI.cs (nuevo): pantalla con pestañas Restaurante y ciudad / Pelea, arrastre, tamaño 60-200 %, transparencia 30-100 %, CHICO/NORMAL/GRANDE, ZURDO/DIESTRO, pad fijo o que sigue el dedo, RESTAURAR, CANCELAR, GUARDAR. Atrás cancela.
- UI/MobileTouchControlsUI.cs: joystick 27 % y acción 18 % del alto; radio y perilla escalan; el modo de edición antiguo abre la pantalla nueva; corregido el desfase del pad flotante.
- UI/Multiplayer/ControlesPelea.cs: pad y botones leen lo guardado, dentro del área segura.
- UI/PauseMenuUI.cs: botón CONTROLES (reemplaza el submenú antiguo).
- UI/PhoneUIController.Apps.cs: botón CONTROLES en Ajustes (solo celular).
- UI/UIInputFocusGuard.cs: mundo y cámara quietos mientras está abierto.
- UI/MiracleHUDButton.cs: se sube si el joystick o la acción quedan debajo.
- Core/Editor/ControlesTactilesEditModeTests.cs (nuevo). Ajustadas 3 pruebas antiguas (MobilePassL403, PausaOpciones, QaPausaAjustes).

## No comprobado
- No se abrió Unity: las pruebas EditMode solo se compilaron, no se corrieron.
- Aspecto y arrastre real en pantalla (celular 20:9), incluido el borde dorado y que no tape comandas ni COBRAR (calculado, no visto).
- Menú principal > Opciones no tiene sección de controles, así que no se agregó entrada ahí.
