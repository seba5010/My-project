# Rescate visual y regresión pre-Android — 2026-10-23

## Alcance

Esta revisión preserva los diseños aprobados, corrige la presentación de personajes causada por el atlas y certifica los casos funcionales automatizados del Protocolo 26. No modifica Android ni autoriza reemplazos artísticos.

## Patrimonio visual no reemplazable

La directiva canónica se mantiene en `PATRIMONIO_VISUAL_INMUTABLE_GABRIELA_TORRE_BAUER.md`. El Memorial de Gabriela Mistral v5 y la Torre Bauer v4 no pueden borrarse, sustituirse, simplificarse, regenerarse ni retocarse sin autorización humana expresa.

Verificación SHA-256 realizada sobre fuentes y copias activas:

- Gabriela Mistral v5: `D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8`.
- Torre Bauer v4, incluidas las copias `_night_lit`: `18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59`.

Todas las copias verificadas coincidieron exactamente. No se reconstruyó ni se sobreescribió ningún PNG patrimonial.

## Rescate de personajes sin reemplazar sprites

`Atlas_Characters` enlazaba automáticamente toda la carpeta `Art/Characters` con máximo 2048, filtrado bilinear, rotación y tight packing. Las hojas de hasta 3720 píxeles se reducían dentro del atlas y podían producir recortes visuales incoherentes. Se aplicó una corrección reversible en la configuración del atlas:

- máximo 8192;
- Filter Mode Point;
- rotación desactivada;
- tight packing desactivado;
- `bindAsDefault = false` para que el juego use directamente los sprites fuente aprobados.

No se modificaron PNG, `.meta` individuales, rostros, vestuario ni identidad de personajes.

El analizador del Protocolo 26 ahora recupera el rectángulo fuente desde el importador. Antes medía `sprite.rect` empaquetado como si fueran coordenadas del PNG original, lo que generaba falsos fallos de pivote y altura.

## Muebles y duplicación

La especificación de almacenar y vender muebles permanece en `MUEBLES_ALMACENAR_Y_VENDER.md`. El contrato conserva la invariante de una unidad en un solo estado —colocada o almacenada— y exige saneamiento por `instanceID` y, para partidas antiguas, por identidad espacial.

Pruebas existentes de deduplicación:

- `T10_SanitizeSnapshot_DuplicateTableIdentityRestoresOnlyOnce`.
- `T11_SanitizeLegacySnapshot_DuplicateTableCellRestoresOnlyOnce`.

El caso UAT 6.1 colocó una única `table_wood` en `(13, 7)`, con ghost y objeto final de escala 1.000 y tamaño 2×2 coincidente.

## Evidencia ejecutada

- Compilación `Assembly-CSharp-Editor.csproj`: 0 errores, 0 advertencias.
- Suite Unity EditMode: 383/383 aprobadas, 0 fallos, 0 omitidas. Resultado: `Logs/codex_all_editmode_final.xml`.
- Protocolo 26 completo: 26/26 casos aprobados, 0 fallos, 0 errores de consola. Resultado runtime bajo `Library/Protocol26Uat/20261023_151442/Protocol26_1920x1080_characters/` para personajes y la ejecución completa registrada en `Logs/protocol26_codex_full_final.log`.
- Guardado y migración v16: 19/19 pruebas aprobadas en `Logs/codex_save_v16_tests.xml`.
- Duplicación de construcción: 11/11 pruebas aprobadas en `Logs/codex_build_duplicate_tests.xml`.

## Restricciones vigentes

- Esta certificación no equivale a declarar terminado todo el plan maestro ni la versión 1.0.
- Android permanece fuera de alcance.
- Ninguna aprobación automatizada sustituye la revisión estética humana de cambios artísticos.
- No realizar commit ni push de cambios visuales sin autorización expresa del propietario.
