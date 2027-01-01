# QA_INTERIORES_277 — Recorrido automático de interiores para QA

## Archivos tocados
- `Assets/_Projet/Scripts/Core/QaInteriores.cs` (NUEVO): lógica del recorrido automático `-qaInteriores` y función pura `ResolverListaInteriores`.
- `Assets/_Projet/Scripts/Core/QaLaunchOptions.cs` (EDITADO): enganche de `-qaInteriores` en `Run(string dir)` llamando a `PrepararCiudadSecciones`, `QaInteriores.Ejecutar(...)` y `Application.Quit(exitCode)`.
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs` (EDITADO): método público `CargarInteriorPorIdParaQa(string id)` para cargar cualquier interior por ID dentro de `04_ShopInterior` sin alterar el flujo normal.
- `Assets/_Projet/Scripts/Core/Editor/QaInterioresEditModeTests.cs` (NUEVO): pruebas EditMode para `QaInteriores.ResolverListaInteriores` (`todos`, vacío/nulo, espacios y repetidos).
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (EDITADO - solo append): entrada de entrega `QA_INTERIORES_277`.

## Cómo se usa
Solo en builds de desarrollo (`DEVELOPMENT_BUILD && !UNITY_EDITOR`) con `-qaDir` obligatorio:

- Todos los interiores de `Resources/Interiores` ordenados por nombre:
  `-qaDir "C:\ruta\salida" -qaInteriores todos`
- Lista específica de IDs separados por coma:
  `-qaDir "C:\ruta\salida" -qaInteriores casino_peso_perdido,pool_taco,heladeria_escarcha`

Genera capturas `int_NN_id.png` (y `int_NN_id_arriba.png` si el cuarto supera la pantalla), `int_NN_id_accion.png` más capturas de minijuegos (`tragamonedas`, `pichanga`, `junta_gana`, `pool`, `tienda_tacos`, `abrir_banco`, `abrir_ejecutivos`), y escribe `interiores_resumen.txt` en `-qaDir` cerrando con código `0` si no hubo fallas o `1` si hubo fallas.
