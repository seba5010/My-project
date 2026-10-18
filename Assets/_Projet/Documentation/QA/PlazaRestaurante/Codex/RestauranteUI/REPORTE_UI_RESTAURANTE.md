# Teléfono, menú, Personal y carta — integración comprobada

18 de octubre de 2026. Unity 6000.6.2f1. Codex coordinó implementación, pruebas y dos subagentes: `capturas_ui_audit` (carta/auditoría visual) y `word_city_audit` (Word, arte patrimonial y reparto). Se preservaron cambios externos existentes.

## Cambios entregados

- Teléfono con marco original visible, transiciones con tiempo independiente de la pausa, entrada liberada al cerrar y ajuste a pantalla. Seis accesos: Tienda, Paquetes, Música, Chat, Mi perfil y **Carta**. Galería de platos existentes en Inicio; PNG originales conservados.
- Carta de recetas reales: categorías, imagen, precio, tiempo, desbloqueo e ingredientes/utensilios. La copia probada contiene 77 recetas finales. La lista compactada muestra tres platos completos en la captura de escritorio. Consultarla no compra, cocina ni añade existencias.
- Menú y subpantallas con transiciones, control de dobles acciones y ajuste vertical. Opciones/Créditos ocultan los botones inferiores. La franja de ubicación cubre la instrucción incrustada de inicio cuando el menú ya está abierto y usa texto oscuro legible.
- Personal usa un Canvas de pantalla, límites seguros y directorio de Friends con scroll y máscara. Se corrigieron las letras gigantes, el recuadro blanco sin selección y el acabado del marco/botones. Navegar el directorio no contrata ayudantes.

## Evidencia actual

**VERDICT: PASS — 57 comprobaciones, 18 capturas, cero errores durante el recorrido y salida nativa 0.** Snapshot `20261018T230536Z-4545a0`. Las 46 fuentes UI del proyecto coincidían por SHA256 con la copia probada al publicar. `git diff --check` de los cinco archivos UI intervenidos terminó con salida 0.

[Índice de las 18 capturas](Runs/20261018T230536Z-4545a0/CAPTURAS.md), [resultado completo](Runs/20261018T230536Z-4545a0/unity-ui-result.json), [auditoría independiente del pie](Runs/20261018T230536Z-4545a0/AUDITORIA_VISUAL_AGENTE.md), [fuentes probadas](Runs/20261018T230536Z-4545a0/source-hashes.json) y [resumen para herramientas](ENTREGA_ACTUAL.json).

Se ejecutaron las escenas reales 02_Restaurant y 01_MainMenu en una copia aislada con guardado propio `VillaDelChefQA/RestaurantUIQA`. Se comprobó 1600×900 y 540×960: teléfono abierto/cerrado con Time.timeScale=0, seis apps, recetas/detalle, límites de pantalla, Personal/scroll y ausencia de contratación al navegar, opciones repetidas, volver y créditos. También se abrieron y capturaron Inventario, Misiones y Mercado.

[Teléfono vertical](Runs/20261018T230536Z-4545a0/phone-home-portrait.png) · [Carta](Runs/20261018T230536Z-4545a0/phone-dish-menu-desktop.png) · [Personal vertical](Runs/20261018T230536Z-4545a0/restaurant-staff-selection-portrait.png) · [Menú vertical](Runs/20261018T230536Z-4545a0/main-menu-portrait.png).

## Historial visual preservado

El run [anterior](Runs/20261018T225955Z-52828e/CAPTURAS.md) pasó 56 comprobaciones funcionales, pero su [auditoría visual](Runs/20261018T225955Z-52828e/AUDITORIA_VISUAL_AGENTE.md) detectó texto de ubicación demasiado claro. Conserva ese FAIL. Entre ambos snapshots sólo cambió MainMenuVisualController dentro de las 46 fuentes UI; la nueva revisión independiente confirmó el pie legible en escritorio, vertical y Opciones. La auditoría anterior ya inspeccionó Carta y Personal; no se usa para aprobar los defectos de personajes.

Los PNG/JSON sueltos en esta carpeta son históricos y pertenecen a intentos previos. La entrega actual es exclusivamente `Runs/20261018T230536Z-4545a0/`. El protocolo para otros agentes está en [INDICE_CAPTURAS.md](INDICE_CAPTURAS.md). Arnés exacto conservado como texto en [Harness](Runs/20261018T230536Z-4545a0/Harness/RestaurantUIQARunner.cs.txt); logs completos dentro de cada run.

## Límites y tareas pendientes

Es QA de GameView, sin dispositivo físico ni regresión completa de cocina/economía/guardado. Para renderizar, el arnés pasó temporalmente los Canvas overlay a modo cámara y usó la cámara real. El indexador Search del Editor produjo una excepción antes del recorrido; está en el log y no se presenta como reparado. Las escenas principales, Build Settings, partidas reales y arte original no se modificaron por estas pruebas. No hubo commit/push.

**NVIDIA / programación:** corregir datos de preview de Belial (normalPreview/portrait apuntan a una hoja completa) y frames recortados de Friends ambientales. Leer SPRITESHEET_INGESTION_GUIDE.md, reservar archivos, inspeccionar tiras con guía roja y aportar capturas; no asumir geometría uniforme ni cambiar sprites masivamente. Después ejecutar CW-01/CW-03 según [reparto](../../../../DELEGACION_CIUDAD_ACTUAL.md).

**Antigravity / arte:** corregir torre y memorial contra las referencias del Word. La [auditoría patrimonial](../../../../Vicuna2026Complemento/Arte/QA/AUDITORIA_CANDIDATOS_ACTUALES_20261018.md) encontró candidatos duplicados entre versiones y siluetas incorrectas; no están aprobados para integrar.

La ciudad documental conserva prueba independiente de 24 comprobaciones y 45 referencias. La ciudad artística completa y el recorrido real plaza→entrada→mesa→pedido→servicio→salida siguen pendientes. La entrega de UI no los certifica.
