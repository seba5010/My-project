# 04 — Plan de reconstrucción de la plaza

## Puertas de integración

1. **Auditoría:** completada con decisión NO-GO para reemplazo directo.
2. **Coordenadas:** autoridad y pruebas focales listas; anclas B–D pendientes de revisión visual.
3. **Prototipo seguro:** clonar `02_Restaurant`, excluirlo de Build Settings, bloquear generador legado y conservar mecánicas.
4. **Terreno:** crear calles/veredas/soleras/plaza por capas; medir discontinuidades y número de renderers.
5. **Patrimonio:** instanciar una sola Torre v4 y un solo memorial v5; integrar iglesia y escenario sin modificar PNG.
6. **Paisajismo:** usar únicamente assets aprobados y composición fotográficamente fundada.
7. **Movimiento:** perfiles por contexto, grafo peatonal, asientos reales, sorting por pies y recuperación temporal de atasco.
8. **Integración:** entrada del restaurante, reloj, faroles, guardado y servicio completo.
9. **QA:** GEO/MOVE/NPC/LIGHT/SAVE/GAME, capturas 16:9 y 20:9 y ciclo horario.
10. **Promoción:** sólo tras aprobación visual del propietario; entonces evaluar integración a la escena principal.

## Reglas de rollback

- `02_Restaurant.unity` no se modifica durante el prototipo.
- El prototipo no entra en Build Settings.
- Cada generador sólo puede borrar objetos con propiedad explícita bajo su raíz generada.
- Contenido manual y patrimonio viven en raíces separadas.
- Una falla de regresión detiene la promoción, no se oculta modificando pruebas.

## Criterio de la próxima iteración

Crear terreno diagnóstico caminable sin arte nuevo, medir el recorrido real y producir capturas Unity. Hasta entonces no se colocan vegetación, fachadas ni mobiliario final.
