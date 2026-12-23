El módulo que encierra el mostrador (62,66) es el puesto "pisco_dulces" (i=4) en la línea 2121: su caja (x 60..65, y 68..72) bloquea la celda (62,67) y, al expandirse 0.35, también (62,66), cortando el paso vertical desde el zaguán. El puesto "papayas" (i=3) en x 38..43 deja libre su mostrador (41,66) porque la columna 41 no es tapada por flores (x 39..40) ni lámpara (x 45..46).

Cambio mínimo: mover el puesto "pisco_dulces" una celda al oeste (dx 7 → 6) para que su caja quede en x 59..64 y deje libre la columna 62 en y 67.

```diff
--- a/Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs
+++ b/Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs
@@ -2118,7 +2118,7 @@
                          }
                          // Pisco y dulces sube una fila para que su mostrador no quede encerrado
                          // entre las flores frontales, la lámpara y el borde este (análisis DS_PUEBLITO).
-                         else Module(stall, i == 3 ? -14 : 8, i == 3 ? 3 : 4, 6, 5);
+                         else Module(stall, i == 3 ? -14 : 7, i == 3 ? 3 : 4, 6, 5);
                      }
                      Module(tree, -2, 6, 4, 6);
```

---
nvidia/nemotron-3-ultra-550b-a55b · 10 s · uso {'prompt_tokens': 2555, 'completion_tokens': 435, 'total_tokens': 2990, 'prompt_tokens_details': {'cached_tokens': 0}, 'completion_tokens_details': {'reasoning_tokens': 0}}