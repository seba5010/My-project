# 07 — Iluminación día/noche

## Estado actual verificado por código

- `DayNightVisualController` desactiva el overlay heredado y lo deja sin raycast.
- El tinte sólo se aplica a renderers bajo `Scenery_Background`, `Environment_Background` o `Sky_Background`.
- Los renderers jugables se fuerzan a material Sprite-Unlit para conservar legibilidad.
- Faroles, fachadas y puestos disponen de controladores específicos.
- El prototipo desactiva sus copias de `Scenery_Background`, `Scenery_Left` y `Scenery_Right`; la escena principal permanece intacta.

## Riesgos abiertos

- El terreno nuevo aún no existe, por lo que LIGHT-001 no puede comprobarse visualmente.
- Falta validar 06:00, 12:00, 18:00, 21:00 y 00:00 dentro del prototipo.
- La iglesia, Torre y escenario no están instanciados en el prototipo.
- Se debe confirmar que ninguna raíz de terreno nuevo reciba nombres reservados para fondos tintados.

## Contrato del prototipo

- `01_Ground` nunca se registra como fondo tintable.
- Luces decorativas se renderizan detrás del objeto y sin halos frontales sobre gameplay/UI.
- La variante nocturna protegida de Torre Bauer no se modifica.
- No se acepta un PASS hasta contar con capturas Unity comparables de las cinco horas.
