# Auditoría visual completa de personajes

Fecha de cierre: 2026-10-25

## Alcance verificado

- 29 identidades de `Art/Characters/Friends`.
- 87 vestuarios canónicos: Normal, ChefBlack y ChefWhite para cada identidad.
- 64 fotogramas por vestuario: 16 estados de cuatro fotogramas.
- 5.568 fotogramas totales.
- Tiras visuales de los 29 personajes con línea roja de piso en `Temp/QA_V2/{id}/qa_strip_{id}.png` y copia persistente en `Logs/CharacterAnimationQA/`.

## Correcciones aplicadas

- Segmentación individual de hojas heredadas y columnas desalineadas, evitando fragmentos sueltos o cuerpos cortados.
- Recomposición anatómica de 126 fotogramas parciales sin anclar la cintura al piso.
- Corrección de direcciones y orden de estados en Alex, Dafne y Zack.
- Reparación de estados de cocina incorrectos en Andrés Arica, Bastian, Benja Bacaba, Carlos, Dana y Diego Vallenar.
- Reparación de acciones dañadas de recoger/transportar y de fotogramas aislados en Juan, Duvan y Nico.
- Restauración de comida visible en todas las bandejas reparadas de Alex y Amaro.
- Reconstrucción de las variantes ChefBlack y ChefWhite faltantes para Camilo, Millaray, Nico, Nikol, Rafa, Seba, Sebas y Tori.
- Reconstrucción de variantes incompletas de Diego Serena, Mario y Maty Hermano mediante transferencia de uniforme dentro de la misma identidad.
- Restauración de Pensar, Recoger, Transportar y Celebrar de Zack con pose corporal compatible y reimplantación de su propia cabeza/orientación para conservar identidad.

## Verificación visual y estructural

- 87/87 hojas son PNG RGBA de 512×2048.
- 5.568/5.568 celdas contienen píxeles; cero fotogramas vacíos.
- El extremo inferior de todas las siluetas cae en las filas 123–124 de cada celda de 128 px.
- Las tiras finales muestran personajes completos, utilería visible y las cuatro muestras de cada estado representativo.
- No quedan defectos visuales conocidos de corte, piezas flotantes, dirección errónea o bandejas vacías en las tiras revisadas.

## Verificación en Unity

- Unity 6000.6.2f1 terminó en código 0.
- 29 personajes enlazados.
- 87/87 vestuarios con estado `PASS`.
- 5.568 sprites importados.
- 1.392 clips de animación.
- 5.568 keyframes enlazados a sus hojas correctas.
- Importación configurada como Sprite Multiple, PPU 16, FilterMode Point, sin compresión y sin mipmaps.
- Sin errores de compilación ni excepciones del reconstruidor en el log final.

## Protección patrimonial

- No se modificaron los PNG fuente de `Art/Characters/Friends`.
- No se modificaron alimentos ni sus metadatos.
- No se modificaron `worker_helper.png`, `npc_tomas.png` ni `worker_tomas.asset`.
- No se realizó commit ni push.

## Evidencia

- `character_reconstruction_report.json`: inventario y procedencia por vestuario.
- `unity_relink_validation.csv`: validación por hoja, clips y keyframes.
- `Logs/CharacterReconstruction/unity_batch_final.log`: ejecución final de Unity.
- `Logs/CharacterAnimationQA/*_geometry.csv`: geometría muestreada por personaje.
