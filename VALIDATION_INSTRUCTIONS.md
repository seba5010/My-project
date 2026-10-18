# Instrucciones para Ejecutar la Validación de Calidad de la Ciudad de Vicuña

## Requisitos Previos
1. Unity 2022.3 o superior instalado y funcionando.
2. El proyecto "Villa del Chef" abierto en Unity Editor.
3. Los assets necesarios para la ciudad deben estar presentes en las carpetas de Resources (ver abajo).

## Pasos para Ejecutar la Validación

### Opción 1: Usando el Menú de Unity (Recomendado)
1. En Unity Editor, abra la escena de prueba: `Assets/_Projet/Scenes/TestVicunaQA.unity`
2. Asegúrese de que la escena esté activa en el editor.
3. Vaya al menú: **Tools > Villa del Chef > Urbanismo > Ejecutar QA Completo de Vicuña**
4. Observe la consola de Unity para los resultados de la validación.

### Opción 2: Usando el Menú para Abrir la Escena y Ejecutar la Validación
1. Vaya al menú: **Tools > Villa del Chef > Urbanismo > Abrir Escena de Prueba y Ejecutar Validación**
2. Esto abrirá automáticamente la escena de prueba y ejecutará la validación.
3. Observe la consola de Unity para los resultados.

### Opción 3: Ejecutar desde Línea de Comandos (Si los problemas de paquetes están resueltos)
Si ha resuelto los problemas de paquetes faltantes (ver abajo), puede ejecutar:
```
"C:\Program Files\Unity\Hub\Editor\<tu_version>\Editor\Unity.exe" -batchmode -projectPath "d:\escritorio\My project" -executeMethod VillaDelChef.Validation.VicuñaCityQAValidator.RunQAFromMenu -quit -logFile "d:\escritorio\My project\Unity.log"
```

## Solución de Problemas de Paquetes Faltantes
Si ve errores como:
```
An error occurred while resolving packages:
  Project has invalid dependencies:
    com.unity.modules.adaptiveperformance: Package [com.unity.modules.adaptiveperformance@1.0.0] cannot be found
    ...
```
Estos son módulos integrados de Unity. Para solucionarlo:
1. Abra Unity Editor y el proyecto.
2. Vaya a **Window > Package Manager**.
3. En el Panel de Paquetes, asegúrese de que esté mostrando "Unity Registry".
4. Busque y instale los paquetes faltantes (por ejemplo, "Adaptive Performance", "Physics 2D", etc.).
5. Alternativamente, puede intentar reinstalar los módulos desde el Hub de Unity en la sección de instalaciones de Unity.

## Qué Valida el Sistema de QA
El sistema de validación verifica los siguientes aspectos conforme a `AGENTS.md`:
1. **PPU Standards**: Pixels Per Unit correcto (16 para la mayoría, 32 para muebles, 100 para NPCs).
2. **Filter Mode**: Debe ser Point (no filter).
3. **Compression**: Debe ser None.
4. **Palette Richness**: Riqueza de colores (mínimo de 4-6 tonos por material, 1.500-2.500 colores únicos para vegetación).
5. **Micro-details**: Presencia de detalles como remaches, vetas, etc.
6. **Contact Shadows**: Sombras de oclusión ambiental en la base de los objetos.
7. **No Primitive Designs**: Prohibición de diseños geométricos simples o placeholders.
8. **Vicuña Specific Elements**: Presencia de elementos específicos de Vicuña (Torre Bauer, Iglesia Inmaculada, etc.).
9. **Food Art Standards**: Los alimentos deben cumplir con el estándar del "Completo Italiano" (64x64, isométrico 3D, etc.).

## Interpretación de los Resultados
La validación producirá un informe en la consola que indicará:
- Qué pruebas pasaron y cuáles fallaron.
- Mensajes detallados para cada fallo.
- Una cuenta final de pruebas pasadas y falladas.

Si alguna prueba falla, deberá:
1. Identificar el asset o la configuración que causó el fallo.
2. Corregir el asset (por ejemplo, reimportarlo con la configuración correcta) o regenerarlo siguiendo las instrucciones de Antigravity.
3. Volver a ejecutar la validación hasta que todas las pruebas pasen.

## Notas Importantes
- La validación solo verifica los assets que se cargan mediante `Resources.Load`. Asegúrese de que los assets estén en una carpeta `Resources` o en una ruta que se pueda cargar de esta manera.
- Los assets generados por Antigravity deben seguir las instrucciones en `INSTRUCCIONES_ANTIGRAVITY.md`.
- Después de generar o corregir assets, puede ser necesario reimportarlos en Unity para que cambien sus ajustes de importación (PPU, Filter Mode, Compression).

## Próximos Pasos
1. Ejecute la validación para ver el estado actual de los assets.
2. Si hay fallos, use las instrucciones de Antigravity para generar o corregir los assets necesarios.
3. Repite la validación hasta que todas las pruebas pasen.
4. Una vez que la validación pase, puede considerar la ciudad de Vicuña reconstruida con éxito y lista para usar en el juego.