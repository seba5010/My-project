# PROMPT PARA ANTIGRAVITY / COPILOT — MENÚS EXTERNOS

Trabaja en https://github.com/seba5010/My-project (rama nueva). Usa el ZIP VillaDelChef_UI_Menus_Externos_v2: SOLO interfaces fuera de teléfono.

1. Audita escenas, prefabs, Canvas, UI controllers, bootstrap y dependencias reales; no inventes rutas.
2. Importa PNG de Assets/_Projet/Art/UI/MenusExternos. Point filter, no compression, sin mipmaps, 9-slice según nombres. No reemplaces assets del teléfono.
3. Rediseña en fases: HUD + comandas, estaciones de cocina + experimentar, comerciantes, construir + decoración, diálogos, menús principal/pausa, inventario exterior, tutoriales y notificaciones. Reutiliza APIs y datos existentes.
4. Texto oscuro TMP; no letras blancas. 9-slice sólo para marcos/botones. Precios CLP dinámicos, sin valores fijos. Lista de comandas y productos dentro de ScrollRect, header fijo.
5. Evita superposiciones con UI del teléfono y pausa. Mantén joystick Android, input focus y safe areas. No duplica misión ni menús del teléfono.
6. Incluye pruebas EditMode/PlayMode, inspección de capturas a 16:9 Windows y formato Android, corregir NullReference/UI si aparece.
7. Guarda bitácora, cambios y problemas. No fusionar main sin pruebas. No declares integrado si sólo copiaste PNG.
