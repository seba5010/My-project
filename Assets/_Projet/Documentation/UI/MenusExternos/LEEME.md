# ASSETS — MENÚS EXTERNOS DE VILLA DEL CHEF v2

**Alcance específico:** todo lo que se ve **fuera del teléfono**. No contiene menús de aplicaciones del teléfono.

Cantidad total: **383 PNG individuales**, con fondos, 9-slice, sprites con transparencia, íconos, HUD, estaciones, construcción, comercio, diálogos, decoración y estados. Las capturas de la carpeta Previews son propuestas de composición, no prefabs.

## Para instalar
1. Descomprime este ZIP y copia el contenido de `Unity/Assets/` dentro de la carpeta `Assets/` del proyecto Unity; no copies sobre scripts existentes sin revisar.
2. Permite la reimportación. El script `Assets/_Projet/Editor/VillaChefExteriorUIImporter.cs` configura assets en reimportación; está dentro de Editor y no debe entrar en el Player Android.
3. Importa fondos y sprites por familias; para los llamados `_9slice` usa `Image.type=Sliced` con bordes configurados por el importador o manualmente.
4. Crea prefabs reutilizables para HUD, comandas, cocina, NPC y pausa; asigna eventos originales de los controladores reales.
5. **No pongas texto sobre el PNG; usa TMP color oscuro `#32261D`.**
6. Sigue `Documentacion/PLAN_INTEGRACION_MENUS_EXTERNOS.md` y verifica PlayMode + Android.

## Notas
- Los 9-slice tienen bordes sugeridos; revisar si el tamaño final es muy pequeño.
- Las imágenes de previews no incluyen la lógica real del juego.
- El kit no modifica tu repositorio GitHub ni modifica partidas guardadas.
- Los precios y valores vistos en previews son ilustrativos, no precios reales de Chile.
- No contiene sonidos ni voces.
