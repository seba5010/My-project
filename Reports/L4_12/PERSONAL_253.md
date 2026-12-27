# Reporte PERSONAL_253

**Fecha:** 2026-12-27
**Estado:** ENTREGADA_PARA_REVISION

## 1. Resumen de lo realizado

1. **Personal propio de locales (`InteriorPersonal.cs`)**:
   - Creado en `Assets/_Projet/Scripts/Urban/Interiores/InteriorPersonal.cs`.
   - Recibe la hoja (`Texture2D` o `Sprite` único de 512x128 / 4 cuadros en fila) y corta los 4 cuadros con `Sprite.Create` (pivote `BottomCenter` `(0.5, 0)`, 100 PPU) una sola vez por hoja usando una caché estática (`CacheCuadros`) limpiada con `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
   - Anima los 4 cuadros (`0` normal, `1` pestañeo `0,12 s` cada `3..6 s`, `2` saludo `1,5 s` al acercarse el jugador a `< 2,5` casillas con rearme a `> 4` casillas, `3` trabajando `2..4 s` cada `8..14 s`) usando `Time.time`, sin asignar memoria por cuadro y buscando al jugador como máximo una vez por segundo.
   - Expone el método puro estático `InteriorPersonal.CuadroPara(...)` para pruebas unitarias.

2. **Constructor de interiores (`InteriorLocalConstructor.cs`)**:
   - `ConstruirPersonas` carga primero `Resources.Load<Texture2D>($"Interiores/Personal/{id}")`. Si existe, adjunta `InteriorPersonal`, mantiene la escala de `1,25` casillas de ancho para `128 px` y el mismo `sortingOrder = OrdenPorPie(root.position.y + pieMundoY)`.
   - Se eliminó `ResolverSpritePersona` y el uso de `CharacterCatalog` para dibujar al personal. Si falta la hoja, no se dibuja nadie (y si pertenece al catálogo jugable se omite explícitamente), registrando un único aviso en consola por ID (`HojasPersonalFaltantesAvisadas`).

3. **Banco Patito (`banco_patito.json`)**:
   - Reemplazados `andrea`, `dana`, `conny` y `millaray` por `banquera_nelda` (x=274), `banquero_ivan` (x=366), `banquero_osvaldo` (x=452) y `banquera_ruth` (x=140).
   - Agregado `guardia_banco` en `x=196`, `pieY=130`, `mirada="abajo"`.

4. **Acción `decir` (`InteriorLocalDatos.cs`, `InteriorLocalInteraccion.cs`)**:
   - `InteriorPuntoDatos` suma `public string dice;`.
   - Al accionar un punto con `accion == "decir"`, `InteriorLocalInteraccion` muestra un globo de diálogo reutilizando `InteriorInteraccion_Canvas`: panel crema con borde de madera, ancho máximo `520`, letra oscura de `>= 18` (`20 pt`), ubicado abajo al centro (`y = 186`) sin tapar controles táctiles, con `raycastTarget = false` en todos sus gráficos y textos.
   - Se cierra automáticamente a los `4 s`, al accionar de nuevo o al alejarse del punto.

5. **Puertas de otros locales (`PlazaCompositionBuilder.VicunaCity2026.cs`)**:
   - Verificado en `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` que los 7 identificadores corresponden exactamente a los locales pedidos:
     - `VIC-013` -> `Club Social Los Compadres` (`club_compadres`)
     - `VIC-007` -> `Teatro Municipal` (`teatro_municipal`)
     - `VIC-015` -> `Fuente de Soda El Chuchoca` (`fuente_chuchoca`)
     - `VIC-004` -> `Museo de Arte Sacro` (`museo_sacro`)
     - `VIC-011` -> `Restaurante La Olla Pelá` (`olla_pela`)
     - `VIC-035` -> `Óptica Ojo al Charqui` (`optica_charqui`)
     - `VIC-036` -> `Restaurante El Reloj Atrasado` (`reloj_atrasado`)
   - Agregados a `PoiInteriorDoorSpecs` con `doorLocalX = 0f` (al no haber dato específico de puerta dibujada en las listas del generador).
   - Llamado `EnsurePoiInteriorDoor` también en la rama de lugares normales usando el ancho, alto, `facing` y `colliderOffset` reales de la fachada, ubicando la puerta en el frente y el retorno en la vereda delantera en un punto libre (`AjustarRetornoLibre`).

6. **Protección ante local sin datos o sin fondo (`ShopTransitionManager.cs`, `InteriorLocalDatos.cs`)**:
   - Agregado `InteriorLocalCatalogo.TieneDatosYFondo(string id)`.
   - En `ShopTransitionManager.EnterShop`, si no es una tienda clásica (`shop_*`) y falta el `.json` o su sprite de fondo, muestra el aviso corto `"Todavía está cerrado, vuelve pronto"` y devuelve `false` sin cambiar de escena. Las tiendas clásicas no cambian.

7. **Muebles con `desdePieSprite > 0` y `colisionador.ancho == 0`**:
   - Verificado en `InteriorLocalDatos.Validar` y `InteriorLocalConstructor.ConstruirMuebles` que ambos casos funcionan correctamente (no genera `BoxCollider2D` cuando `ancho == 0` y posiciona/ordena con `pieY` y `desdePieSprite`). Agregada prueba en `InteriorLocalEditModeTests.cs`.

8. **Pruebas EditMode (`VDC_INTERIORES`)**:
   - Actualizadas en `InteriorLocalEditModeTests.cs` y `EntrarLocalesEditModeTests.cs` sin usar partida guardada real ni `LoadScene`.

## 2. Archivos tocados

- `Assets/_Projet/Scripts/Urban/Interiores/InteriorPersonal.cs` (NUEVO)
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalDatos.cs` (EDITADO)
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalConstructor.cs` (EDITADO)
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalInteraccion.cs` (EDITADO)
- `Assets/_Projet/Resources/Interiores/banco_patito.json` (EDITADO)
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs` (EDITADO)
- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs` (EDITADO)
- `Assets/_Projet/Scripts/Core/Editor/InteriorLocalEditModeTests.cs` (EDITADO)
- `Assets/_Projet/Scripts/Core/Editor/EntrarLocalesEditModeTests.cs` (EDITADO)
- `Reports/L4_12/PERSONAL_253.md` (NUEVO)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (EDITADO - solo append)

## 3. Pendientes

- Compilar en Unity y ejecutar las suites EditMode `[Category("VDC_INTERIORES")]` (`InteriorLocalEditModeTests`, `EntrarLocalesEditModeTests` y `CiudadVivaEditModeTests`), ya que en esta sesión estuvo prohibida la consola y abrir Unity.
- Re-hornear `05_Vicuna.unity` (`BuildVicunaCity2026Batch()`) y las secciones para que las 7 nuevas puertas queden guardadas en escena.
- Arte de hojas `Resources/Interiores/Personal/{id}.png` (512x128) y `.json`/fondos de los 7 locales nuevos a cargo de dirección/Codex.
