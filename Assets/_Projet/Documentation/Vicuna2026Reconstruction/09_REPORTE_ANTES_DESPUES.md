# 09 — Reporte antes/después

## Antes

- Plaza procedural 28×28.
- Escena alternativa: 1.188 GameObjects y 1.164 SpriteRenderers.
- Jugador limitado a `(-22,-16)..(22,16)` y cámara a `(-25,-18)..(25,25)`.
- Generador destructivo sobre seis raíces y recreación automática desde bootstrap.
- Posible doble representación urbana entre objetos `Town_*` y ciudad runtime.

## Después de los ciclos 1–2 (estructura, no reconstrucción visual)

- Nueva escena segura `02_Restaurant_Vicuna2026_Prototype.unity`, copia del restaurante funcional.
- Escena principal sin cambios y prototipo fuera de Build Settings.
- 11 anclas únicas bajo una autoridad espacial común.
- Bounds del prototipo `(-60,-60)..(60,60)` y velocidad exterior experimental 1,8.
- Guard legado presente y detectable por bootstrap, pero con `buildOnStart=false`; no reconstruye la maqueta dentro del prototipo.
- Panorama antiguo desactivado únicamente en la copia.
- Patrimonio protegido intacto.

## Evidencia visual

**Pendiente.** No se fabrican capturas: el prototipo todavía no tiene terreno sustituto y una captura actual mostraría vacío fuera del restaurante. La primera comparación visual válida se producirá después del Ciclo 3, desde el mismo punto de cámara, con escena, resolución, hora y commit/HEAD identificados.

## Después de migrar la escena alternativa

- `02_Restaurant_Plaza` pasó de 1.188 GameObjects/1.164 SpriteRenderers sin jugador
  funcional a la misma base jugable de 240 GameObjects/111 SpriteRenderers que
  `02_Restaurant`.
- Conserva cámara, jugador, bootstrap, entrada y GUID de Build Settings.
- La escena anterior está recuperable en `Scenes/Legacy`.
- Los generadores legacy no pueden reescribir silenciosamente las escenas de
  producción.

Esto corrige la divergencia funcional; no constituye aprobación visual final.
