# Villa del Chef — Cocina y electrodomésticos V3

Paquete revisable de fuentes y parches para `seba5010/My-project`, base `499c87b676c56843599fd007056c62cbcaeec37f`. Amplía la mecánica de parrilla y la interfaz V2 aprobada al resto de elaboraciones; incorpora catálogo y distribución modular según la foto.

## Lo incluido

- Interacción física por chef/ayudante, preparación por círculos, temporizador y recogida en aparatos de cocina/crafteo/conservación.
- Recetario por estación y elaboración. Insumos al inventario; platos/bebidas al pase mediante transporte.
- 101 elaboraciones de receta y 28 conversiones adicionales catalogadas, más acciones contextuales de frío. Cantidades, entradas exactas por etapa, tiempo, nivel y destino en el CSV/Markdown.
- Recetas para insumos asados/fritos/cocidos que pedían los platos existentes. Pino/caldo pasan a Cocina, conservando trabajos antiguos del Procesador.
- Batidora: dos mezclas. Juguera: tres bebidas. Nuevos insumos y receta de queque para cerrar la cadena de repostería; crafteo de queso para prensa.
- Huellas compactas, escala visual proporcionada y mesones para aparatos pequeños; plano con tres casillas de pasillo central y pase al comedor.
- Guardado aditivo v6 y herramientas de auditoría/configuración/plano en Unity Editor.

## Elegir UN parche

Si usas el repositorio base sin las entregas anteriores:

```bash
git apply --check cocina_completa_v3.patch
git apply cocina_completa_v3.patch
```

Si ya aplicaste exactamente el ZIP V2 con el menú de referencia:

```bash
git apply --check actualizar_v2_a_v3.patch
git apply actualizar_v2_a_v3.patch
```

No aplicar ambos. Si `--check` falla, la base tiene diferencias: revisar antes de copiar archivos encima. `archivos_modificados/` contiene los fuentes completos de la revisión para comparar; no es el repositorio entero ni un ejecutable. `manifest.json` identifica cada archivo y su hash. No se hicieron commit/push.

## Abrir en Unity

1. Importar y verificar compilación.
2. Ejecutar `Tools > Villa del Chef > Producción > Auditar catálogo`, fuera de Play.
3. Asignar frente/espalda/perfil de batidora y juguera en `Producción > Configurar batidora o juguera`. No se encontró arte oficial de esos aparatos en la base: el instalador requiere los tres sprites antes de crear muebles.
4. Revisar `Cocina modular > Plano y proporciones` para escenas existentes. Los restaurantes nuevos intentan el plano automáticamente; partidas con distribución guardada mantienen sus posiciones y reciben las proporciones compactas. El editor permite reordenar con Undo y validación de obstáculos.
5. Ejecutar Play desde 00_Boot y los casos de QA documentados. Confirmar recorrido, escalas respecto del chef, colisiones, rotación y guardado en la escena real y Android.

## Límites de esta revisión

Se verificaron sintaxis C#, referencias y cobertura de datos, geometría/conectividad modelada del plano y aplicación/reconstrucción exacta de ambos parches. No hay Unity ni compilador C# aquí: faltan compilación, auditorías dentro del Editor, Play Mode, Animator, APK y revisión visual real.

Los iconos de dos mezclas, tres bebidas y el queque son provisionales reutilizados; faltan sprites direccionales de los dos muebles nuevos. No se han modificado texturas originales. Cafetera no recibe recetas inventadas sin ingredientes configurados. Los tiempos/precios de recetas nuevas son balance inicial.

## Archivos de consulta

- `Cocina_Ordenada_Propuesta.png`: plano de diseño con sprites existentes; no captura del juego ejecutado. B/J indican arte pendiente.
- `Catalogo_Produccion.csv` y `.md`: catálogo completo por aparato/etapa.
- `Assets/_Projet/Documentation/ALL_APPLIANCES_PRODUCTION.md`: mecánica e integración.
- `Assets/_Projet/Documentation/KITCHEN_LAYOUT_DESIGN.md`: medidas, posiciones y aceptación visual.
- Los dos PNG de referencia V2 conservan la composición de menú y preparación aprobada.
